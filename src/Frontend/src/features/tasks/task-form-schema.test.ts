import { describe, expect, it } from 'vitest'
import { taskFormSchema, toFormValues, toTaskDto } from './task-form-schema'
import type { TaskDto } from './types'

describe('taskFormSchema', () => {
  it('有効な入力はバリデーションを通過する', () => {
    const result = taskFormSchema.safeParse({
      title: '設計を学ぶ',
      description: '説明',
      dueDate: '2026-07-31',
    })

    expect(result.success).toBe(true)
  })

  it('タイトルが空の場合はエラーになる', () => {
    const result = taskFormSchema.safeParse({ title: '', description: '', dueDate: '' })

    expect(result.success).toBe(false)
  })

  it('タイトルが空白のみの場合はエラーになる', () => {
    const result = taskFormSchema.safeParse({ title: '   ', description: '', dueDate: '' })

    expect(result.success).toBe(false)
  })

  it('タイトルが200文字を超える場合はエラーになる', () => {
    const result = taskFormSchema.safeParse({
      title: 'あ'.repeat(201),
      description: '',
      dueDate: '',
    })

    expect(result.success).toBe(false)
  })
})

describe('toTaskDto', () => {
  it('空文字の説明と期限はnullに変換される', () => {
    const dto = toTaskDto({ title: 'タイトル', description: '', dueDate: '' })

    expect(dto).toEqual({ title: 'タイトル', description: null, dueDate: null })
  })

  it('期限はISO形式に変換される', () => {
    const dto = toTaskDto({ title: 'タイトル', description: '', dueDate: '2026-07-31' })

    expect(dto.dueDate).toBe(new Date('2026-07-31').toISOString())
  })
})

describe('toFormValues', () => {
  it('タスクをフォーム初期値に変換し、nullは空文字になる', () => {
    const task: TaskDto = {
      id: '1',
      title: 'タイトル',
      description: null,
      dueDate: null,
      isCompleted: false,
      createdAt: '2026-07-01T00:00:00Z',
      updatedAt: '2026-07-01T00:00:00Z',
    }

    expect(toFormValues(task)).toEqual({ title: 'タイトル', description: '', dueDate: '' })
  })

  it('期限はdate入力用のyyyy-MM-ddに変換される', () => {
    const task: TaskDto = {
      id: '1',
      title: 'タイトル',
      description: '説明',
      dueDate: new Date(2026, 6, 31).toISOString(),
      isCompleted: false,
      createdAt: '2026-07-01T00:00:00Z',
      updatedAt: '2026-07-01T00:00:00Z',
    }

    expect(toFormValues(task).dueDate).toBe('2026-07-31')
  })
})
