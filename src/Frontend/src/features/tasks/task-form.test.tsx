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
})
