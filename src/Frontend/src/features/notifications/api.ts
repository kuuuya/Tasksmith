import { apiRequest } from '../../shared/api/api-client'
import type { NotificationDto } from './types'

export function fetchNotifications(): Promise<NotificationDto[]> {
  return apiRequest<NotificationDto[]>('/api/notifications')
}

export function markNotificationRead(id: string): Promise<void> {
  return apiRequest<void>(`/api/notifications/${id}/read`, { method: 'POST' })
}
