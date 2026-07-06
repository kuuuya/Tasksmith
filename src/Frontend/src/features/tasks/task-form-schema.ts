import { z } from 'zod'

export const taskFormSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, 'タイトルは必須です')
    .max(200, 'タイトルは200文字以内で入力してください'),
  description: z.string().max(2000, '説明は2000文字以内で入力してください'),
  dueDate: z.string(),
})

export type TaskFormValues = z.infer<typeof taskFormSchema>

export function toCreateTaskDto(values: TaskFormValues) {
  return {
    title: values.title,
    description: values.description === '' ? null : values.description,
    dueDate: values.dueDate === '' ? null : new Date(values.dueDate).toISOString(),
  }
}
