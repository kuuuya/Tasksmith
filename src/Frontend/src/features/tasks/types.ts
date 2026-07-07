export type TaskStatus = 'todo' | 'inProgress' | 'inReview' | 'done'

export type RecurrenceType = 'none' | 'daily' | 'weekly' | 'monthly'

export type TaskDto = {
  id: string
  title: string
  description: string | null
  dueDate: string | null
  status: TaskStatus
  recurrence: RecurrenceType
  createdAt: string
  updatedAt: string
}

export type CreateTaskDto = {
  title: string
  description: string | null
  dueDate: string | null
  recurrence: RecurrenceType
}

export type UpdateTaskDto = CreateTaskDto
