import { useCallback, useEffect, useState } from "react"
import { RefreshCw } from "lucide-react"
import { toast } from "sonner"

import { cancelBooking, getBookings, type Booking } from "@/lib/api"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from "@/components/ui/alert-dialog"

interface BookingsListProps {
  resourceId: string
  refreshKey: number
  onChanged: () => void
}

function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  })
}

export function BookingsList({
  resourceId,
  refreshKey,
  onChanged,
}: BookingsListProps) {
  const [bookings, setBookings] = useState<Booking[]>([])
  const [loading, setLoading] = useState(false)
  const [includeCancelled, setIncludeCancelled] = useState(false)

  const load = useCallback(async () => {
    if (!resourceId.trim()) {
      setBookings([])
      return
    }

    setLoading(true)
    try {
      const page = await getBookings(resourceId.trim(), { includeCancelled })
      setBookings(page.items)
    } catch (error) {
      toast.error(
        error instanceof Error ? error.message : "Could not load bookings."
      )
    } finally {
      setLoading(false)
    }
  }, [resourceId, includeCancelled])

  useEffect(() => {
    void load()
  }, [load, refreshKey])

  async function handleCancel(id: string) {
    try {
      await cancelBooking(id)
      toast.success("Booking cancelled.")
      onChanged()
    } catch (error) {
      toast.error(
        error instanceof Error ? error.message : "Could not cancel booking."
      )
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="flex items-center justify-between">
          <span>Bookings</span>
          <Button
            variant="outline"
            size="sm"
            onClick={() => void load()}
            disabled={loading}
          >
            <RefreshCw className="size-4" />
            Refresh
          </Button>
        </CardTitle>
        <CardDescription>
          {resourceId.trim()
            ? `Showing bookings for "${resourceId.trim()}".`
            : "Enter a resource to see its bookings."}
        </CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        <label className="flex w-fit cursor-pointer items-center gap-2 text-sm">
          <input
            type="checkbox"
            checked={includeCancelled}
            onChange={(e) => setIncludeCancelled(e.target.checked)}
            className="size-4 cursor-pointer accent-primary"
          />
          Show cancelled
        </label>

        <div className="overflow-x-auto rounded-md border">
          <table className="w-full text-sm">
            <thead className="bg-muted/50 text-muted-foreground">
              <tr>
                <th className="px-3 py-2 text-left font-medium">User</th>
                <th className="px-3 py-2 text-left font-medium">Start</th>
                <th className="px-3 py-2 text-left font-medium">End</th>
                <th className="px-3 py-2 text-left font-medium">Status</th>
                <th className="px-3 py-2 text-right font-medium">Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.length === 0 && (
                <tr>
                  <td
                    colSpan={5}
                    className="text-muted-foreground px-3 py-6 text-center"
                  >
                    {loading ? "Loading..." : "No bookings."}
                  </td>
                </tr>
              )}
              {bookings.map((booking) => (
                <tr key={booking.id} className="border-t">
                  <td className="px-3 py-2">{booking.userId}</td>
                  <td className="px-3 py-2">
                    {formatDateTime(booking.startDateTime)}
                  </td>
                  <td className="px-3 py-2">
                    {formatDateTime(booking.endDateTime)}
                  </td>
                  <td className="px-3 py-2">
                    <Badge
                      variant={
                        booking.status === "Active" ? "secondary" : "outline"
                      }
                    >
                      {booking.status}
                    </Badge>
                  </td>
                  <td className="px-3 py-2 text-right">
                    {booking.status === "Active" && (
                      <AlertDialog>
                        <AlertDialogTrigger asChild>
                          <Button variant="ghost" size="sm">
                            Cancel
                          </Button>
                        </AlertDialogTrigger>
                        <AlertDialogContent>
                          <AlertDialogHeader>
                            <AlertDialogTitle>
                              Cancel this booking?
                            </AlertDialogTitle>
                            <AlertDialogDescription>
                              {booking.userId}'s booking on {resourceId.trim()}{" "}
                              from {formatDateTime(booking.startDateTime)} will be
                              cancelled. The slot becomes free again.
                            </AlertDialogDescription>
                          </AlertDialogHeader>
                          <AlertDialogFooter>
                            <AlertDialogCancel>Keep it</AlertDialogCancel>
                            <AlertDialogAction
                              onClick={() => void handleCancel(booking.id)}
                            >
                              Cancel booking
                            </AlertDialogAction>
                          </AlertDialogFooter>
                        </AlertDialogContent>
                      </AlertDialog>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </CardContent>
    </Card>
  )
}
