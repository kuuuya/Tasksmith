import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  changeTaskStatus,
  createTask,
  deleteTask,
  fetchTaskHistory,
  fetchTasks,
  undoTask,
  updateTask,
} from './api'
import type { CreateTaskDto, TaskStatus, UpdateTaskDto } from './types'

const tasksQueryKey = (workspaceId: string) => ['tasks', workspaceId] as const
const taskHistoryQueryKey = (taskId: string) => ['task-history', taskId] as const

export function useTasks(workspaceId: string) {
  return useQuery({
    queryKey: tasksQueryKey(workspaceId),
    queryFn: () => fetchTasks(workspaceId),
  })
}

function useInvalidateTasks(workspaceId: string) {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: tasksQueryKey(workspaceId) })
}

export function useCreateTask(workspaceId: string) {
  const invalidate = useInvalidateTasks(workspaceId)
  return useMutation({
    mutationFn: (body: CreateTaskDto) => createTask(workspaceId, body),
    onSuccess: invalidate,
  })
}

export function useUpdateTask(workspaceId: string) {
  const invalidate = useInvalidateTasks(workspaceId)
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateTaskDto }) =>
      updateTask(workspaceId, id, body),
    onSuccess: invalidate,
  })
}

export function useChangeTaskStatus(workspaceId: string) {
  const invalidate = useInvalidateTasks(workspaceId)
  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: TaskStatus }) =>
      changeTaskStatus(workspaceId, id, status),
    onSuccess: invalidate,
  })
}

export function useUndoTask(workspaceId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => undoTask(workspaceId, id),
    onSuccess: (_result, id) => {
      queryClient.invalidateQueries({ queryKey: tasksQueryKey(workspaceId) })
      queryClient.invalidateQueries({ queryKey: taskHistoryQueryKey(id) })
    },
  })
}

export function useTaskHistory(workspaceId: string, taskId: string, enabled: boolean) {
  return useQuery({
    queryKey: taskHistoryQueryKey(taskId),
    queryFn: () => fetchTaskHistory(workspaceId, taskId),
    enabled,
  })
}

export function useDeleteTask(workspaceId: string) {
  const invalidate = useInvalidateTasks(workspaceId)
  return useMutation({
    mutationFn: (id: string) => deleteTask(workspaceId, id),
    onSuccess: invalidate,
  })
}
