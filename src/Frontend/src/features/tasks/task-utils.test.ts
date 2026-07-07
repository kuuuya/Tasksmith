import { describe, expect, it } from 'vitest'
import { allowedTransitions, filterTasks, isOverdue } from './task-utils'
import type { TaskDto, TaskStatus } from './types'

function makeTask(overrides: Partial<TaskDto> = {}): TaskDto {
  return {
    id: '1',
    title: 'タスク',
    description: null,
    dueDate: null,
    status: 'todo',
    recurrence: 'none',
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

  it('期限が過ぎていても完了(done)なら期限切れにならない', () => {
    const task = makeTask({ dueDate: new Date(2026, 6, 6).toISOString(), status: 'done' })

    expect(isOverdue(task, now)).toBe(false)
  })

  it('レビュー中でも期限が過ぎていれば期限切れになる', () => {
    const task = makeTask({ dueDate: new Date(2026, 6, 6).toISOString(), status: 'inReview' })

    expect(isOverdue(task, now)).toBe(true)
  })

  it('期限がなければ期限切れにならない', () => {
    expect(isOverdue(makeTask(), now)).toBe(false)
  })
})

describe('filterTasks', () => {
  const tasks = [
    makeTask({ id: 'a', status: 'todo' }),
    makeTask({ id: 'b', status: 'done' }),
    makeTask({ id: 'c', status: 'inProgress' }),
    makeTask({ id: 'd', status: 'inReview' }),
  ]

  it('allはすべてのタスクを返す', () => {
    expect(filterTasks(tasks, 'all')).toHaveLength(4)
  })

  it('activeはdone以外のタスクのみ返す', () => {
    expect(filterTasks(tasks, 'active').map((t) => t.id)).toEqual(['a', 'c', 'd'])
  })

  it('completedはdoneのタスクのみ返す', () => {
    expect(filterTasks(tasks, 'completed').map((t) => t.id)).toEqual(['b'])
  })
})

describe('allowedTransitions', () => {
  // 正はバックエンドの TaskWorkflow.cs。このテストはフロント側マップの構造を守る
  it('バックエンドと同じ遷移ルールが定義されている', () => {
    expect(allowedTransitions).toEqual({
      todo: ['inProgress'],
      inProgress: ['inReview', 'todo'],
      inReview: ['done', 'inProgress'],
      done: ['inProgress'],
    })
  })

  it('すべての状態に遷移先があり行き止まりがない', () => {
    for (const status of Object.keys(allowedTransitions) as TaskStatus[]) {
      expect(allowedTransitions[status].length).toBeGreaterThan(0)
    }
  })
})
