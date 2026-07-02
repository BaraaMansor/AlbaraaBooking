// Thin typed wrapper over the Booking API. In dev, requests hit the Vite proxy
// (/api -> http://localhost:5208); set VITE_API_URL to point elsewhere.

const baseUrl = import.meta.env.VITE_API_URL ?? ""

export type BookingStatus = "Active" | "Cancelled"

export interface Booking {
  id: string
  resourceId: string
  userId: string
  startDateTime: string
  endDateTime: string
  status: BookingStatus
  createdAt: string
  cancelledAt: string | null
}

export interface CreateBookingRequest {
  resourceId: string
  userId: string
  startDateTime: string
  endDateTime: string
}

export interface PagedResponse<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
}

export interface GetBookingsParams {
  from?: string
  to?: string
  includeCancelled?: boolean
  sortDescending?: boolean
  page?: number
  pageSize?: number
}

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = "ApiError"
    this.status = status
  }
}

async function parseError(response: Response): Promise<never> {
  let message = response.statusText
  try {
    const problem = await response.json()
    message = problem.detail ?? problem.title ?? message
  } catch {
    // no JSON body; keep the status text
  }
  throw new ApiError(response.status, message)
}

export async function createBooking(
  request: CreateBookingRequest
): Promise<Booking> {
  const response = await fetch(`${baseUrl}/api/bookings`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(request),
  })

  if (!response.ok) return parseError(response)
  return response.json()
}

export async function getBookings(
  resourceId: string,
  params: GetBookingsParams = {}
): Promise<PagedResponse<Booking>> {
  const query = new URLSearchParams()
  if (params.from) query.set("from", params.from)
  if (params.to) query.set("to", params.to)
  if (params.includeCancelled) query.set("includeCancelled", "true")
  if (params.sortDescending) query.set("sortDescending", "true")
  if (params.page) query.set("page", String(params.page))
  if (params.pageSize) query.set("pageSize", String(params.pageSize))

  const suffix = query.toString() ? `?${query}` : ""
  const response = await fetch(
    `${baseUrl}/api/resources/${encodeURIComponent(resourceId)}/bookings${suffix}`
  )

  if (!response.ok) return parseError(response)
  return response.json()
}

export async function cancelBooking(id: string): Promise<void> {
  const response = await fetch(`${baseUrl}/api/bookings/${id}/cancel`, {
    method: "POST",
  })

  if (!response.ok) return parseError(response)
}
