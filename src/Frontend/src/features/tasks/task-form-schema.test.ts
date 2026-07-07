import { describe, expect, it } from 'vitest'
import { taskFormSchema, toFormValues, toTaskDto } from './task-form-schema'
import type { TaskDto } from './types'

describe('taskFormSchema', () => {
  it('有効な入力はバリデーションを通過する', () => {
    const result = taskFormSchema.safeParse({
      title: '設計を学ぶ',
      description: '説明',
      dueDate: '2026-07-31',
      recurrence: 'none',
    })

    expect(result.success).toBe(true)
  })

  it('タイトルが空の場合はエラーになる', () => {
    const result = taskFormSchema.safeParse({
      title: '',
      description: '',
      dueDate: '',
      recurrence: 'none',
    })

    expect(result.success).toBe(false)
  })

  it('タイトルが空白のみの場合はエラーになる', () => {
    const result = taskFormSchema.safeParse({
      title: '   ',
      description: '',
      dueDate: '',
      recurrence: 'none',
    })

    expect(result.success).toBe(false)
  })

  it('タイトルが200文字を超える場合はエラーになる', () => {
    const result = taskFormSchema.safeParse({
      title: 'あ'.repeat(201),
      description: '',
      dueDate: '',
      recurrence: 'none',
    })

    expect(result.success).toBe(false)
  })

  it('繰り返しありで期限なしはエラーになる', () => {
    const result = taskFormSchema.safeParse({
      title: 'タイトル',
      description: '',
      dueDate: '',
      recurrence: 'weekly',
    })

    expect(result.success).toBe(false)
    expect(result.error!.issues[0].path).toEqual(['dueDate'])
  })

  it('繰り返しありで期限ありは通過する', () => {
    const result = taskFormSchema.safeParse({
      title: 'タイトル',
      description: '',
      dueDate: '2026-07-31',
      recurrence: 'weekly',
    })

    expect(result.success).toBe(true)
  })
})

describe('toTaskDto', () => {
  it('空文字の説明と期限はnullに変換される', () => {
    const dto = toTaskDto({ title: 'タイトル', description: '', dueDate: '', recurrence: 'none' })

    expect(dto).toEqual({ title: 'タイトル', description: null, dueDate: null, recurrence: 'none' })
  })

  it('期限はISO形式に変換される', () => {
    const dto = toTaskDto({
      title: 'タイトル',
      description: '',
      dueDate: '2026-07-31',
      recurrence: 'daily',
    })

    expect(dto.dueDate).toBe(new Date('2026-07-31').toISOString())
    expect(dto.recurrence).toBe('daily')
  })
})

describe('toFormValues', () => {
  it('タスクをフォーム初期値に変換し、nullは空文字になる', () => {
    const task: TaskDto = {
      id: '1',
      title: 'タイトル',
      description: null,
      dueDate: null,
      status: 'todo',
      recurrence: 'none',
      createdAt: '2026-07-01T00:00:00Z',
      updatedAt: '2026-07-01T00:00:00Z',
    }

    expect(toFormValues(task)).toEqual({
      title: 'タイトル',
      description: '',
      dueDate: '',
      recurrence: 'none',
    })
  })

  it('期限はdate入力用のyyyy-MM-ddに変換される', () => {
    const task: TaskDto = {
      id: '1',
      title: 'タイトル',
      description: '説明',
      dueDate: new Date(2026, 6, 31).toISOString(),
      status: 'todo',
      recurrence: 'weekly',
      createdAt: '2026-07-01T00:00:00Z',
      updatedAt: '2026-07-01T00:00:00Z',
    }

    expect(toFormValues(task).dueDate).toBe('2026-07-31')
    expect(toFormValues(task).recurrence).toBe('weekly')
  })
})
