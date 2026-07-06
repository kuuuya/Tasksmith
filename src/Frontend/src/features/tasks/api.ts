import { apiRequest } from '../../shared/api/api-client'
import type { CreateTaskDto, TaskDto, TaskStatus, UpdateTaskDto } from './types'

export function fetchTasks(): Promise<TaskDto[]> {
  return apiRequest<TaskDto[]>('/api/tasks')
}

export function fetchTask(id: string): Promise<TaskDto> {
  return apiRequest<TaskDto>(`/api/tasks/${id}`)
}

export function createTask(body: CreateTaskDto): Promise<TaskDto> {
  return apiRequest<TaskDto>('/api/tasks', { method: 'POST', body: JSON.stringify(body) })
}

export function updateTask(id: string, body: UpdateTaskDto): Promise<TaskDto> {
  return apiRequest<TaskDto>(`/api/tasks/${id}`, { method: 'PUT', body: JSON.stringify(body) })
}

export function deleteTask(id: string): Promise<void> {
  return apiRequest<void>(`/api/tasks/${id}`, { method: 'DELETE' })
}

export function changeTaskStatus(id: string, status: TaskStatus): Promise<TaskDto> {
  return apiRequest<TaskDto>(`/api/tasks/${id}/status`, {
    method: 'POST',
    body: JSON.stringify({ status }),
  })
}
