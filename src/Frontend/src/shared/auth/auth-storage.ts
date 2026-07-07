export type AuthUser = {
  userId: string
  email: string
  displayName: string
}

export type AuthState = {
  token: string
  user: AuthUser
}

const storageKey = 'fabletodo.auth'

export function loadAuth(): AuthState | null {
  const raw = localStorage.getItem(storageKey)
  if (raw === null) {
    return null
  }

  try {
    return JSON.parse(raw) as AuthState
  } catch {
    localStorage.removeItem(storageKey)
    return null
  }
}

export function saveAuth(auth: AuthState): void {
  localStorage.setItem(storageKey, JSON.stringify(auth))
}

export function clearAuth(): void {
  localStorage.removeItem(storageKey)
}
