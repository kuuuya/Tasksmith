import { clearAuth, loadAuth } from '../auth/auth-storage'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export async function apiRequest<T>(path: string, init?: RequestInit): Promise<T> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' }
  const auth = loadAuth()
  if (auth !== null) {
    headers.Authorization = `Bearer ${auth.token}`
  }

  const response = await fetch(path, { headers, ...init })

  if (response.status === 401 && auth !== null) {
    // トークン失効。認証情報を破棄してログインへ
    clearAuth()
    window.location.assign('/login')
  }

  if (!response.ok) {
    throw new ApiError(response.status, `API request failed: ${response.status} ${path}`)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}
