import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'
import { clearAuth, loadAuth, saveAuth, type AuthState } from './auth-storage'

type AuthContextValue = {
  auth: AuthState | null
  signIn: (auth: AuthState) => void
  signOut: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [auth, setAuth] = useState<AuthState | null>(() => loadAuth())

  const signIn = useCallback((next: AuthState) => {
    saveAuth(next)
    setAuth(next)
  }, [])

  const signOut = useCallback(() => {
    clearAuth()
    setAuth(null)
  }, [])

  const value = useMemo(() => ({ auth, signIn, signOut }), [auth, signIn, signOut])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (context === null) {
    throw new Error('useAuth must be used within AuthProvider')
  }
  return context
}
