import type { ReactNode } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { LoginPage } from '../pages/login-page'
import { RegisterPage } from '../pages/register-page'
import { TasksPage } from '../pages/tasks-page'
import { AuthProvider, useAuth } from '../shared/auth/auth-context'
import { AppProviders } from './providers'

function RequireAuth({ children }: { children: ReactNode }) {
  const { auth } = useAuth()
  return auth === null ? <Navigate to="/login" replace /> : children
}

export function App() {
  return (
    <AppProviders>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route
              path="/"
              element={
                <RequireAuth>
                  <TasksPage />
                </RequireAuth>
              }
            />
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </AppProviders>
  )
}
