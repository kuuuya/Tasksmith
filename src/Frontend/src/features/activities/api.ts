import { apiRequest } from '../../shared/api/api-client'
import type { ActivityDto } from './types'

export function fetchActivities(workspaceId: string): Promise<ActivityDto[]> {
  return apiRequest<ActivityDto[]>(`/api/workspaces/${workspaceId}/activities`)
}
