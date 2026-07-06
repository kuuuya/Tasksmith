import type { TaskDto } from './types'

export type TaskFilter = 'all' | 'active' | 'completed'

export function filterTasks(tasks: TaskDto[], filter: TaskFilter): TaskDto[] {
  switch (filter) {
    case 'active':
      return tasks.filter((task) => !task.isCompleted)
    case 'completed':
      return tasks.filter((task) => task.isCompleted)
    default:
      return tasks
  }
}

/** 期限日(ローカル日付)が今日より前、かつ未完了なら期限切れ */
export function isOverdue(task: TaskDto, now: Date = new Date()): boolean {
  if (task.isCompleted || task.dueDate === null) {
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
