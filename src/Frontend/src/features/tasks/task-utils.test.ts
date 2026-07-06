import { describe, expect, it } from 'vitest'
import { filterTasks, isOverdue } from './task-utils'
import type { TaskDto } from './types'

function makeTask(overrides: Partial<TaskDto> = {}): TaskDto {
  return {
    id: '1',
    title: 'タスク',
    description: null,
    dueDate: null,
    isCompleted: false,
    createdAt: '2026-07-01T00:00:00Z',
    updatedAt: '2026-07-01T00:00:00Z',
    ...overrides,
  }
}

describe('isOverdue', () => {
  const now = new Date(2026, 6, 7, 12, 0, 0)

  it('期限が昨日で未完了なら期限切れになる', () => {
    const task = makeTask({ dueDate: new Date(2026, 6, 6).toISOString() })

    expect(isOverdue(task, now)).toBe(true)
  })

  it('期限が今日なら期限切れにならない', () => {
    const task = makeTask({ dueDate: new Date(2026, 6, 7).toISOString() })

    expect(isOverdue(task, now)).toBe(false)
  })

  it('期限が過ぎていても完了済みなら期限切れにならない', () => {
    const task = makeTask({ dueDate: new Date(2026, 6, 6).toISOString(), isCompleted: true })

    expect(isOverdue(task, now)).toBe(false)
  })

  it('期限がなければ期限切れにならない', () => {
    expect(isOverdue(makeTask(), now)).toBe(false)
  })
})

describe('filterTasks', () => {
  const tasks = [
    makeTask({ id: 'a', isCompleted: false }),
    makeTask({ id: 'b', isCompleted: true }),
    makeTask({ id: 'c', isCompleted: false }),
  ]

  it('allはすべてのタスクを返す', () => {
    expect(filterTasks(tasks, 'all')).toHaveLength(3)
  })

  it('activeは未完了のタスクのみ返す', () => {
    expect(filterTasks(tasks, 'active').map((t) => t.id)).toEqual(['a', 'c'])
  })

  it('completedは完了済みのタスクのみ返す', () => {
    expect(filterTasks(tasks, 'completed').map((t) => t.id)).toEqual(['b'])
  })
})
