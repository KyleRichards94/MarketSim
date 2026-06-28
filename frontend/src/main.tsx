import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router-dom'
import { router } from '@/app/router'
import 'bootstrap/dist/css/bootstrap.min.css'
import './index.css'
import {TitleBar} from "@/components/ui/TitleBar.tsx";

createRoot(document.getElementById('root')!).render(
  <StrictMode>
      <div className="bg-dark vh-100">
          <TitleBar />
          <RouterProvider router={router} />
      </div>
  </StrictMode>,
)
