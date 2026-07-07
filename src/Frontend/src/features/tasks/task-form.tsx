import { zodResolver } from '@hookform/resolvers/zod'
import { useId } from 'react'
import { useForm } from 'react-hook-form'
import { taskFormSchema, type TaskFormValues } from './task-form-schema'

type TaskFormProps = {
  onSubmit: (values: TaskFormValues) => Promise<void>
  initialValues?: TaskFormValues
  submitLabel?: string
  onCancel?: () => void
}

const emptyValues: TaskFormValues = { title: '', description: '', dueDate: '', recurrence: 'none' }

export function TaskForm({
  onSubmit,
  initialValues,
  submitLabel = 'タスクを追加',
  onCancel,
}: TaskFormProps) {
  // 作成フォームと編集フォームが同時に表示されても id が衝突しないようにする
  const fieldId = useId()
  const defaultValues = initialValues ?? emptyValues
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<TaskFormValues>({
    resolver: zodResolver(taskFormSchema),
    defaultValues,
  })

  const submit = handleSubmit(async (values) => {
    await onSubmit(values)
    reset(defaultValues)
  })

  return (
    <form className="task-form" onSubmit={submit} noValidate>
      <div className="task-form-field">
        <label htmlFor={`${fieldId}-title`}>タイトル</label>
        <input id={`${fieldId}-title`} type="text" {...register('title')} />
        {errors.title && <p role="alert">{errors.title.message}</p>}
      </div>

      <div className="task-form-field">
        <label htmlFor={`${fieldId}-description`}>説明</label>
        <textarea id={`${fieldId}-description`} rows={3} {...register('description')} />
        {errors.description && <p role="alert">{errors.description.message}</p>}
      </div>

      <div className="task-form-field">
        <label htmlFor={`${fieldId}-due-date`}>期限</label>
        <input id={`${fieldId}-due-date`} type="date" {...register('dueDate')} />
        {errors.dueDate && <p role="alert">{errors.dueDate.message}</p>}
      </div>

      <div className="task-form-field">
        <label htmlFor={`${fieldId}-recurrence`}>繰り返し</label>
        <select id={`${fieldId}-recurrence`} {...register('recurrence')}>
          <option value="none">なし</option>
          <option value="daily">毎日</option>
          <option value="weekly">毎週</option>
          <option value="monthly">毎月</option>
        </select>
      </div>

      <div className="task-form-actions">
        <button type="submit" disabled={isSubmitting}>
          {submitLabel}
        </button>
        {onCancel && (
          <button type="button" className="task-form-cancel" onClick={onCancel}>
            キャンセル
          </button>
        )}
      </div>
    </form>
  )
}
