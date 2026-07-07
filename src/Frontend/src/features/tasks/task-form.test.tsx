import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { TaskForm } from './task-form'

describe('TaskForm', () => {
  it('タイトルが空のまま送信するとエラーが表示され、onSubmitは呼ばれない', async () => {
    const onSubmit = vi.fn()
    render(<TaskForm onSubmit={onSubmit} />)

    await userEvent.click(screen.getByRole('button', { name: 'タスクを追加' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('タイトルは必須です')
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('有効な入力で送信するとonSubmitが呼ばれフォームがリセットされる', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined)
    render(<TaskForm onSubmit={onSubmit} />)

    await userEvent.type(screen.getByLabelText('タイトル'), '最初のタスク')
    await userEvent.click(screen.getByRole('button', { name: 'タスクを追加' }))

    expect(onSubmit).toHaveBeenCalledWith(
      expect.objectContaining({ title: '最初のタスク' }),
    )
    expect(screen.getByLabelText('タイトル')).toHaveValue('')
  })

  it('initialValuesを渡すと初期値が表示される', () => {
    render(
      <TaskForm
        onSubmit={vi.fn()}
        initialValues={{
          title: '既存タスク',
          description: '説明',
          dueDate: '2026-07-31',
          recurrence: 'weekly',
        }}
        submitLabel="保存"
        onCancel={vi.fn()}
      />,
    )

    expect(screen.getByLabelText('タイトル')).toHaveValue('既存タスク')
    expect(screen.getByLabelText('説明')).toHaveValue('説明')
    expect(screen.getByLabelText('期限')).toHaveValue('2026-07-31')
    expect(screen.getByLabelText('繰り返し')).toHaveValue('weekly')
    expect(screen.getByRole('button', { name: '保存' })).toBeInTheDocument()
  })

  it('キャンセルボタンを押すとonCancelが呼ばれ、onSubmitは呼ばれない', async () => {
    const onSubmit = vi.fn()
    const onCancel = vi.fn()
    render(
      <TaskForm
        onSubmit={onSubmit}
        initialValues={{ title: '既存タスク', description: '', dueDate: '', recurrence: 'none' }}
        submitLabel="保存"
        onCancel={onCancel}
      />,
    )

    await userEvent.click(screen.getByRole('button', { name: 'キャンセル' }))

    expect(onCancel).toHaveBeenCalled()
    expect(onSubmit).not.toHaveBeenCalled()
  })
})
