import { Outlet } from 'react-router-dom'

// Shared shell wrapped around every route. Put app-wide chrome here later
// (nav bar, footer, auth guard). <Outlet/> is where the matched page renders.
export function RootLayout() {
  return (
    <div className="app-shell">
      <Outlet />
    </div>
  )
}
