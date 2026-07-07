import { z } from 'zod'
import { toDateInputValue } from './task-utils'
import type { TaskDto } from './types'

export const taskFormSchema = z
  .object({
    title: z
      .string()
      .trim()
      .min(1, 'タイトルは必須です')
      .max(200, 'タイトルは200文字以内で入力してください'),
    description: z.string().max(2000, '説明は2000文字以内で入力してください'),
    dueDate: z.string(),
    recurrence: z.enum(['none', 'daily', 'weekly', 'monthly']),
  })
  .superRefine((values, ctx) => {
    if (values.recurrence !== 'none' && values.dueDate === '') {
      ctx.addIssue({
        code: 'custom',
        path: ['dueDate'],
        message: '繰り返しタスクには期限が必要です',
      })
    }
  })

export type TaskFormValues = z.infer<typeof taskFormSchema>

export function toTaskDto(values: TaskFormValues) {
  return {
    title: values.title,
    description: values.description === '' ? null : values.description,
    dueDate: values.dueDate === '' ? null : new Date(values.dueDate).toISOString(),
    recurrence: values.recurrence,
  }
}

export function toFormValues(task: TaskDto): TaskFormValues {
  return {
    title: task.title,
    description: task.description ?? '',
    dueDate: task.dueDate === null ? '' : toDateInputValue(task.dueDate),
    recurrence: task.recurrence,
  }
}
