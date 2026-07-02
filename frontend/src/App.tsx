import { useState } from "react"
import { CalendarClock } from "lucide-react"

import { BookingsList } from "@/components/BookingsList"
import { CreateBookingForm } from "@/components/CreateBookingForm"
import { Toaster } from "@/components/ui/sonner"

function App() {
  const [resourceId, setResourceId] = useState("room-1")
  const [refreshKey, setRefreshKey] = useState(0)

  function refresh() {
    setRefreshKey((k) => k + 1)
  }

  return (
    <div className="min-h-screen bg-muted/30">
      <header className="border-b bg-background">
        <div className="mx-auto flex max-w-5xl items-center gap-2 px-4 py-4">
          <CalendarClock className="size-5" />
          <h1 className="text-lg font-semibold">Booking Management</h1>
        </div>
      </header>

      <main className="mx-auto grid max-w-5xl gap-6 px-4 py-8">
        <CreateBookingForm
          resourceId={resourceId}
          onResourceIdChange={setResourceId}
          onCreated={refresh}
        />
        <BookingsList
          resourceId={resourceId}
          refreshKey={refreshKey}
          onChanged={refresh}
        />
      </main>

      <Toaster />
    </div>
  )
}

export default App
