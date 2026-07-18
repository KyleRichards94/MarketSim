import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { RouterProvider } from 'react-router-dom'
import { router } from '@/app/router'
import 'bootstrap/dist/css/bootstrap.min.css'
import './index.css'
import "./forms.css"
import "./styles/theme.css"
import "./pages/GameTypeBuilderPage/builder.css"
import {TitleBar} from "@/components/ui/TitleBar.tsx";
import {AuthProvider} from "@/components/layout/Auth/AuthProvider.tsx";

createRoot(document.getElementById('root')!).render(

  <StrictMode>

      <div className="ml-app">
          <AuthProvider>
              <TitleBar />
              <RouterProvider router={router} />
          </AuthProvider>
      </div>
  </StrictMode>,
)
