export type TaskStatus = 'todo' | 'inProgress' | 'inReview' | 'done'

export type TaskDto = {
  id: string
  title: string
  description: string | null
  dueDate: string | null
  status: TaskStatus
  createdAt: string
  updatedAt: string
}

export type CreateTaskDto = {
  title: string
  description: string | null
  dueDate: string | null
}

export type UpdateTaskDto = CreateTaskDto
