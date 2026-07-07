import type { RecurrenceType, TaskDto, TaskStatus } from './types'

export type TaskFilter = 'all' | 'active' | 'completed'

export const taskStatusLabels: Record<TaskStatus, string> = {
  todo: '未着手',
  inProgress: '進行中',
  inReview: 'レビュー中',
  done: '完了',
}

export const recurrenceLabels: Record<RecurrenceType, string> = {
  none: 'なし',
  daily: '毎日',
  weekly: '毎週',
  monthly: '毎月',
}

/**
 * 状態遷移ルール。正はバックエンド (Domain/Tasks/TaskWorkflow.cs)。
 * 変更する場合は両方を更新すること (ADR 0002)。
 */
export const allowedTransitions: Record<TaskStatus, TaskStatus[]> = {
  todo: ['inProgress'],
  inProgress: ['inReview', 'todo'],
  inReview: ['done', 'inProgress'],
  done: ['inProgress'],
}

export function filterTasks(tasks: TaskDto[], filter: TaskFilter): TaskDto[] {
  switch (filter) {
    case 'active':
      return tasks.filter((task) => task.status !== 'done')
    case 'completed':
      return tasks.filter((task) => task.status === 'done')
    default:
      return tasks
  }
}

/** 期限日(ローカル日付)が今日より前、かつ完了(done)でなければ期限切れ */
export function isOverdue(task: TaskDto, now: Date = new Date()): boolean {
  if (task.status === 'done' || task.dueDate === null) {
    return false
  }

  const due = new Date(task.dueDate)
  const dueDay = new Date(due.getFullYear(), due.getMonth(), due.getDate())
  const today = new Date(now.getFullYear(), now.getMonth(), now.getDate())
  return dueDay.getTime() < today.getTime()
}

/** ISO日時を <input type="date"> 用の yyyy-MM-dd (ローカル日付) に変換する */
export function toDateInputValue(isoDate: string): string {
  const date = new Date(isoDate)
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}
