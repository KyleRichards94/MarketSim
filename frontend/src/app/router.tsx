import { createBrowserRouter } from 'react-router-dom'
import { RootLayout } from '@/app/RootLayout'
import { HeroPage } from '@/pages/HeroPage'
import { LoginPage } from '@/pages/LoginPage'
import {CreateAccountPage} from "@/pages/CreateAccountPage";
import {Experimental} from "@/pages/Experimental";
import {AdminGameTypesPage} from "@/pages/AdminGameTypesPage";
import {GameTypeBuilderPage} from "@/pages/GameTypeBuilderPage";
import {RequireAdmin} from "@/components/layout/Auth/RequireAdmin.tsx";

// The single source of truth for routes. Add a new page = add an entry here.
export const router = createBrowserRouter([
  {
    element: <RootLayout />,
    children: [
      { path: '/', element: <HeroPage /> },
      { path: '/login', element: <LoginPage /> },
      { path: '/create-account', element: <CreateAccountPage /> },
      { path: '/main', element: <Experimental /> },
      // Admin-only game-type builder (server re-checks the Admin role on every write).
      { path: '/admin/game-types', element: <RequireAdmin><AdminGameTypesPage /></RequireAdmin> },
      { path: '/admin/game-types/new', element: <RequireAdmin><GameTypeBuilderPage /></RequireAdmin> },
      { path: '/admin/game-types/:id', element: <RequireAdmin><GameTypeBuilderPage /></RequireAdmin> },
    ],
  },
])
