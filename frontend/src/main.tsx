import React from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { AuthProvider } from './lib/auth'
import { ROUTER_BASENAME } from './lib/basePath'
import { ToastProvider } from './lib/toast'
import { App } from './App'
import './styles.css'
import './styles/tokens.css'
import './styles/forms.css'
import './styles/dark.css'

createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <ToastProvider>
      <AuthProvider>
        <BrowserRouter basename={ROUTER_BASENAME}>
          <App />
        </BrowserRouter>
      </AuthProvider>
    </ToastProvider>
  </React.StrictMode>
)
