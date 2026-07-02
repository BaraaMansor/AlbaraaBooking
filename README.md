# Booking Management Service

An internal service for booking shared resources (meeting rooms, equipment) over
time windows, without ever double-booking a resource. A .NET 10 Web API backed by
SQLite, plus a small React frontend that exercises it end to end.

- **Backend:** .NET 10 Web API, EF Core 10 + SQLite
- **Frontend:** React + Vite + TypeScript + Tailwind CSS + shadcn/ui
- **Tests:** xUnit
- **Extension task implemented:** Concurrency (see [below](#extension-task-concurrency))

---

## Solution layout

The backend is split into small projects so the core booking rules stay free of
framework and database concerns.

```
AlbaraaBooking.slnx
├── AlbaraaBooking.Domain/          entities, the overlap rule, repository interface
├── AlbaraaBooking.Infrastructure/  EF Core DbContext, SQLite, repository implementation
├── AlbaraaBooking.API/             controllers, DTOs, validation, DI
├── AlbaraaBooking.Tests/           xUnit tests for the core logic
└── frontend/                       React + Vite + Tailwind + shadcn/ui app
```

- **Domain** has no EF/ASP.NET dependencies. `BookingOverlap` is the single source of
  truth for what "overlap" means.
- **Infrastructure** implements the repository over SQLite and owns the transaction.
- **API** is thin: it validates input, calls a `BookingService`, and maps results to
  HTTP status codes.

---

## Running it

Prerequisites: **.NET 10 SDK** and **Node 20+**.

### API

```bash
dotnet run --project AlbaraaBooking.API
```

The SQLite database (`albaraabooking.db`) is created automatically on first run.
OpenAPI is served in Development at `/openapi/v1.json`. By default the API listens on
`http://localhost:5208` (and `https://localhost:7290`).

### Tests

```bash
dotnet test
```

### Frontend

```bash
cd frontend
npm install
npm run dev
```

The dev server runs on `http://localhost:5173` and proxies `/api` to the API on
`http://localhost:5208`, so no CORS setup is needed for local development. Start the
API first.

---

## API documentation

Times are **UTC**. A value sent without an explicit offset is treated as UTC.

### Create a booking

`POST /api/bookings`

```json
{
  "resourceId": "room-1",
  "userId": "alice",
  "startDateTime": "2026-07-05T09:00:00Z",
  "endDateTime": "2026-07-05T10:00:00Z"
}
```

| Status            | Meaning                                                          |
| ----------------- | ---------------------------------------------------------------- |
| `201 Created`     | Booking created; `Location` header points to the new booking.    |
| `400 Bad Request` | Validation failed (missing fields, or `End <= Start`).           |
| `409 Conflict`    | The window overlaps an existing active booking on that resource. |

### Get a booking

`GET /api/bookings/{id}` → `200 OK` with the booking, or `404 Not Found`.

### List a resource's bookings

`GET /api/resources/{resourceId}/bookings`

Query parameters (all optional):

| Param              | Default | Description                                         |
| ------------------ | ------- | --------------------------------------------------- |
| `from`             | –       | Only bookings that overlap on/after this UTC time.  |
| `to`               | –       | Only bookings that overlap before this UTC time.    |
| `includeCancelled` | `false` | Include cancelled bookings.                         |
| `sortDescending`   | `false` | Sort by start time descending instead of ascending. |
| `page`             | `1`     | 1-based page number.                                |
| `pageSize`         | `50`    | Page size (clamped to 1–200).                       |

Response:

```json
{
  "items": [
    {
      "id": "…",
      "resourceId": "room-1",
      "userId": "alice",
      "startDateTime": "2026-07-05T09:00:00Z",
      "endDateTime": "2026-07-05T10:00:00Z",
      "status": "Active",
      "createdAt": "…",
      "cancelledAt": null
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 50
}
```

### Cancel a booking

`POST /api/bookings/{id}/cancel` → `204 No Content`, or `404 Not Found`.
Cancellation is a soft delete and is idempotent.

---

## Design write-up

### A. How overlap is defined and enforced, and why

A booking window is treated as the **half-open interval `[Start, End)`**. Two active
bookings on the same resource overlap exactly when:

```
existing.Start < new.End  AND  new.Start < existing.End
```

The important boundary case, one booking ending exactly when another begins
(`A.End == B.Start`), is therefore **not** an overlap, so back-to-back bookings like
09:00–10:00 and 10:00–11:00 are both allowed. This matches how calendars behave and
avoids off-by-one ambiguity at the boundaries.

The rule lives in one place (`BookingOverlap.Overlaps`) and is exercised directly by
unit tests. Enforcement happens in the database: a create runs the overlap check and
the insert inside a single serializable transaction (see the extension section).

Cancelled bookings are ignored by the overlap check, so cancelling frees the slot.

### B. What I assumed about concurrency

The service is assumed to run as one or more instances against a shared database, with
many teams creating bookings at once. The dangerous interleaving is two requests
booking the same slot at the same moment. I did **not** assume a single-threaded server
or an external lock manager, the correctness guarantee is pushed into the database
transaction so it holds even with concurrent requests. See the extension section for
the exact mechanism.

### C. What breaks at scale, and the first bottleneck

The first bottleneck is **write serialization on a single SQLite file**. SQLite allows
one writer at a time, so under heavy concurrent booking creation, the `BEGIN IMMEDIATE`
transactions queue up and throughput is capped by the single writer. Reads scale fine;
writes do not.

Secondary limits: everything runs in one process against one file, so there is no
horizontal scaling of the data tier, and the overlap check relies on an index on
`(ResourceId, StartDateTime)`, fine for thousands of bookings per resource, but a
resource with a very large history would want range-partitioning or archival of old
bookings.

### D. How I would evolve this into a distributed system

- **Swap SQLite for PostgreSQL** and enforce non-overlap declaratively with an
  exclusion constraint, which removes the need to serialize writes application-side

- **Run the API stateless behind a load balancer.** With the constraint above, N
  instances can create bookings concurrently; the database rejects overlaps and the API
  translates the violation into `409`.
- **Partition/shard by `ResourceId`** so contention is per-resource, not global.
- **Emit domain events** (BookingCreated/Cancelled) to a broker for downstream consumers
  (notifications, analytics), which also opens the door to an event-sourced audit log.

### E. Which tradeoff I prioritized, and why

**Correctness first**, then simplicity, then performance. For a booking system the
biggest issue is a double booking, so the overlap rule is defined precisely, isolated,
and tested, and the create path is transactional. I kept the design simple (SQLite, no
extra infrastructure) so it builds and runs from a clean checkout, and I explicitly
called out where that simplicity trades away raw write throughput, rather than
over-engineering for a scale this exercise doesn't need.

---

## Extension task: Concurrency

**The race.** Two users try to book the same slot at the same moment. a double booking is inevitable.

**The guard.** Creating a booking performs the overlap check and the insert inside a
single **serializable transaction opened with `BEGIN IMMEDIATE`**
(`EfBookingRepository.TryAddWithoutOverlapAsync`). `BEGIN IMMEDIATE` takes the write
lock up front, so a second racing transaction blocks at the start, and by the time it
runs its overlap check the first booking is already committed and visible, it sees the
conflict and returns `409`. `PRAGMA busy_timeout` makes the loser wait for the lock
rather than failing outright.

A second guard covers the update path: bookings carry an integer **optimistic
concurrency token** (`Version`, an EF concurrency token) that is bumped on cancel, so two
concurrent modifications of the same booking cannot silently overwrite each other, the
losing one gets a `DbUpdateConcurrencyException`.

**Tradeoffs.** Serializing writes on one SQLite file is correct but caps write
throughput. I chose the transaction approach here because it keeps
the project to a single, zero-setup dependency while still being correct under
concurrency, and I proved it with a test that fires two overlapping creates in parallel
and asserts exactly one succeeds.

---

## Assumptions

- `ResourceId` and `UserId` are opaque strings; there is no separate resource/user
  registry in scope.
- Times are UTC; the frontend converts local input to UTC before sending and formats
  back to local for display.
- Cancellation is a **soft delete**: the row is kept (`status = Cancelled`,
  `cancelledAt` set), excluded from overlap checks and hidden from listings unless
  `includeCancelled=true`.
- No authentication/authorization, out of scope for this exercise.
- The SQLite database is created on startup via `EnsureCreated()` (no migrations), which
  is appropriate for a clean-checkout demo.
