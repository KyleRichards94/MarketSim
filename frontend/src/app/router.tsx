import { createBrowserRouter } from 'react-router-dom'
import { RootLayout } from '@/app/RootLayout'
import { HeroPage } from '@/pages/HeroPage'
import { LoginPage } from '@/pages/LoginPage'
import {CreateAccountPage} from "@/pages/CreateAccountPage";
import {Experimental} from "@/pages/Experimental";

// The single source of truth for routes. Add a new page = add an entry here.
export const router = createBrowserRouter([
  {
    element: <RootLayout />,
    children: [
      { path: '/', element: <HeroPage /> },
      { path: '/login', element: <LoginPage /> },
      { path: '/create-account', element: <CreateAccountPage /> },
      { path: '/main', element: <Experimental /> },
    ],
  },
])
