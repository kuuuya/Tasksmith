import { apiRequest } from '../../shared/api/api-client'
import type { WorkspaceDto, WorkspaceMemberDto } from './types'

export function fetchWorkspaces(): Promise<WorkspaceDto[]> {
  return apiRequest<WorkspaceDto[]>('/api/workspaces')
}

export function createWorkspace(name: string): Promise<WorkspaceDto> {
  return apiRequest<WorkspaceDto>('/api/workspaces', {
    method: 'POST',
    body: JSON.stringify({ name }),
  })
}

export function fetchMembers(workspaceId: string): Promise<WorkspaceMemberDto[]> {
  return apiRequest<WorkspaceMemberDto[]>(`/api/workspaces/${workspaceId}/members`)
}

export function addMember(workspaceId: string, email: string): Promise<WorkspaceMemberDto> {
  return apiRequest<WorkspaceMemberDto>(`/api/workspaces/${workspaceId}/members`, {
    method: 'POST',
    body: JSON.stringify({ email }),
  })
}

export function removeMember(workspaceId: string, userId: string): Promise<void> {
  return apiRequest<void>(`/api/workspaces/${workspaceId}/members/${userId}`, { method: 'DELETE' })
}
