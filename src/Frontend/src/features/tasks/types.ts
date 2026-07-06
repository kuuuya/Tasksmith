export type TaskDto = {
  id: string
  title: string
  description: string | null
  dueDate: string | null
  isCompleted: boolean
  createdAt: string
  updatedAt: string
}

export type CreateTaskDto = {
  title: string
  description: string | null
  dueDate: string | null
}

export type UpdateTaskDto = CreateTaskDto
