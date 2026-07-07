import type { TaskStatus } from '../tasks/types'

export type ActivityAction = 'taskCreated' | 'taskStatusChanged' | 'taskUpdated' | 'taskDeleted'

export type ActivityDto = {
  id: string
  taskId: string
  actorDisplayName: string
  action: ActivityAction
  taskTitle: string
  oldStatus: TaskStatus | null
  newStatus: TaskStatus | null
  occurredAt: string
}
