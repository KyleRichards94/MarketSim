import { Outlet } from 'react-router-dom'
import { TitleBar } from '@/components/ui/TitleBar.tsx'

// Shared shell wrapped around every route. TitleBar lives here so it can use router Links.
export function RootLayout() {
  return (
    <div className="ml-app">
      <TitleBar />
      <div className="app-shell">
        <Outlet />
      </div>
    </div>
  )
}
