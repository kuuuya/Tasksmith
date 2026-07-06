import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { completeTask, createTask, deleteTask, fetchTasks, reopenTask, updateTask } from './api'
import type { CreateTaskDto, UpdateTaskDto } from './types'

const tasksQueryKey = ['tasks'] as const

export function useTasks() {
  return useQuery({ queryKey: tasksQueryKey, queryFn: fetchTasks })
}

function useInvalidateTasks() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: tasksQueryKey })
}

export function useCreateTask() {
  const invalidate = useInvalidateTasks()
  return useMutation({
    mutationFn: (body: CreateTaskDto) => createTask(body),
    onSuccess: invalidate,
  })
}

export function useUpdateTask() {
  const invalidate = useInvalidateTasks()
  return useMutation({
    mutationFn: ({ id, body }: { id: string; body: UpdateTaskDto }) => updateTask(id, body),
    onSuccess: invalidate,
  })
}

export function useDeleteTask() {
  const invalidate = useInvalidateTasks()
  return useMutation({
    mutationFn: (id: string) => deleteTask(id),
    onSuccess: invalidate,
  })
}

export function useCompleteTask() {
  const invalidate = useInvalidateTasks()
  return useMutation({
    mutationFn: (id: string) => completeTask(id),
    onSuccess: invalidate,
  })
}

export function useReopenTask() {
  const invalidate = useInvalidateTasks()
  return useMutation({
    mutationFn: (id: string) => reopenTask(id),
    onSuccess: invalidate,
  })
}
