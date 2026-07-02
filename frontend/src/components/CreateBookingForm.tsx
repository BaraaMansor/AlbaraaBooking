import { useState } from "react"
import { toast } from "sonner"

import { ApiError, createBooking } from "@/lib/api"
import { Button } from "@/components/ui/button"
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"

interface CreateBookingFormProps {
  // Prefills the resource field and lets the parent refresh the list.
  resourceId: string
  onResourceIdChange: (value: string) => void
  onCreated: () => void
}

// A datetime-local value ("2026-07-05T09:00") is local time; convert to a UTC ISO string.
function toUtcIso(localValue: string): string {
  return new Date(localValue).toISOString()
}

export function CreateBookingForm({
  resourceId,
  onResourceIdChange,
  onCreated,
}: CreateBookingFormProps) {
  const [userId, setUserId] = useState("")
  const [start, setStart] = useState("")
  const [end, setEnd] = useState("")
  const [submitting, setSubmitting] = useState(false)

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault()

    if (new Date(end) <= new Date(start)) {
      toast.error("End time must be after start time.")
      return
    }

    setSubmitting(true)
    try {
      await createBooking({
        resourceId: resourceId.trim(),
        userId: userId.trim(),
        startDateTime: toUtcIso(start),
        endDateTime: toUtcIso(end),
      })
      toast.success("Booking created.")
      setUserId("")
      setStart("")
      setEnd("")
      onCreated()
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) {
        toast.error("That slot overlaps an existing booking.")
      } else {
        toast.error(
          error instanceof Error ? error.message : "Could not create booking."
        )
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>New booking</CardTitle>
        <CardDescription>Reserve a resource for a time window.</CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit} className="grid gap-4 sm:grid-cols-2">
          <div className="grid gap-2">
            <Label htmlFor="resourceId">Resource</Label>
            <Input
              id="resourceId"
              placeholder="room-1"
              value={resourceId}
              onChange={(e) => onResourceIdChange(e.target.value)}
              required
            />
          </div>
          <div className="grid gap-2">
            <Label htmlFor="userId">User</Label>
            <Input
              id="userId"
              placeholder="alice"
              value={userId}
              onChange={(e) => setUserId(e.target.value)}
              required
            />
          </div>
          <div className="grid gap-2">
            <Label htmlFor="start">Start</Label>
            <Input
              id="start"
              type="datetime-local"
              value={start}
              onChange={(e) => setStart(e.target.value)}
              required
            />
          </div>
          <div className="grid gap-2">
            <Label htmlFor="end">End</Label>
            <Input
              id="end"
              type="datetime-local"
              value={end}
              onChange={(e) => setEnd(e.target.value)}
              required
            />
          </div>
          <div className="sm:col-span-2">
            <Button type="submit" disabled={submitting}>
              {submitting ? "Creating..." : "Create booking"}
            </Button>
          </div>
        </form>
      </CardContent>
    </Card>
  )
}
