import { describe, expect, it } from 'vitest'
import { taskFormSchema, toCreateTaskDto } from './task-form-schema'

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

describe('toCreateTaskDto', () => {
  it('空文字の説明と期限はnullに変換される', () => {
    const dto = toCreateTaskDto({ title: 'タイトル', description: '', dueDate: '' })

    expect(dto).toEqual({ title: 'タイトル', description: null, dueDate: null })
  })

  it('期限はISO形式に変換される', () => {
    const dto = toCreateTaskDto({ title: 'タイトル', description: '', dueDate: '2026-07-31' })

    expect(dto.dueDate).toBe(new Date('2026-07-31').toISOString())
  })
})
