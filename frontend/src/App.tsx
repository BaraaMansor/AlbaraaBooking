import { CalendarClock } from "lucide-react"

import { Toaster } from "@/components/ui/sonner"

function App() {
  return (
    <div className="min-h-screen bg-muted/30">
      <header className="border-b bg-background">
        <div className="mx-auto flex max-w-5xl items-center gap-2 px-4 py-4">
          <CalendarClock className="size-5" />
          <h1 className="text-lg font-semibold">Booking Management</h1>
        </div>
      </header>

      <main className="mx-auto max-w-5xl px-4 py-8">
        <p className="text-muted-foreground text-sm">
          Reserve shared resources without double-booking.
        </p>
      </main>

      <Toaster />
    </div>
  )
}

export default App
