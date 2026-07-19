import { Outlet } from 'react-router-dom'
import { TitleBar } from '@/components/ui/TitleBar.tsx'
import { AppSidebar } from '@/components/layout/Sidebar/AppSidebar.tsx'
import { SidebarProvider } from '@/components/layout/Sidebar/SidebarContext.tsx'

// Shared shell wrapped around every route. TitleBar + sidebar live here so they can use router Links.
export function RootLayout() {
  return (
    <SidebarProvider>
      <div className="ml-app">
        <TitleBar />
        <div className="app-shell ml-app-body">
          <AppSidebar />
          <main className="ml-main-content">
            <Outlet />
          </main>
        </div>
      </div>
    </SidebarProvider>
  )
}
