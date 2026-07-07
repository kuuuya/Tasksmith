import { apiRequest } from '../../shared/api/api-client'

export type AuthResponseDto = {
  token: string
  userId: string
  email: string
  displayName: string
}

export function register(body: {
  email: string
  displayName: string
  password: string
}): Promise<AuthResponseDto> {
  return apiRequest<AuthResponseDto>('/api/auth/register', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

export function login(body: { email: string; password: string }): Promise<AuthResponseDto> {
  return apiRequest<AuthResponseDto>('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}
