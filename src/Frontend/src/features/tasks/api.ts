import { apiRequest } from '../../shared/api/api-client'
import type {
  CreateTaskDto,
  TaskDto,
  TaskHistoryEntryDto,
  TaskStatus,
  UndoResultDto,
  UpdateTaskDto,
} from './types'

function tasksPath(workspaceId: string): string {
  return `/api/workspaces/${workspaceId}/tasks`
}

export function fetchTasks(workspaceId: string): Promise<TaskDto[]> {
  return apiRequest<TaskDto[]>(tasksPath(workspaceId))
}

export function fetchTask(workspaceId: string, id: string): Promise<TaskDto> {
  return apiRequest<TaskDto>(`${tasksPath(workspaceId)}/${id}`)
}

export function createTask(workspaceId: string, body: CreateTaskDto): Promise<TaskDto> {
  return apiRequest<TaskDto>(tasksPath(workspaceId), {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

export function updateTask(workspaceId: string, id: string, body: UpdateTaskDto): Promise<TaskDto> {
  return apiRequest<TaskDto>(`${tasksPath(workspaceId)}/${id}`, {
    method: 'PUT',
    body: JSON.stringify(body),
  })
}

export function deleteTask(workspaceId: string, id: string): Promise<void> {
  return apiRequest<void>(`${tasksPath(workspaceId)}/${id}`, { method: 'DELETE' })
}

export function undoTask(workspaceId: string, id: string): Promise<UndoResultDto> {
  return apiRequest<UndoResultDto>(`${tasksPath(workspaceId)}/${id}/undo`, { method: 'POST' })
}

export function fetchTaskHistory(workspaceId: string, id: string): Promise<TaskHistoryEntryDto[]> {
  return apiRequest<TaskHistoryEntryDto[]>(`${tasksPath(workspaceId)}/${id}/history`)
}

export function changeTaskStatus(
  workspaceId: string,
  id: string,
  status: TaskStatus,
): Promise<TaskDto> {
  return apiRequest<TaskDto>(`${tasksPath(workspaceId)}/${id}/status`, {
    method: 'POST',
    body: JSON.stringify({ status }),
  })
}
