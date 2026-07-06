import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { taskFormSchema, type TaskFormValues } from './task-form-schema'

type TaskFormProps = {
  onSubmit: (values: TaskFormValues) => Promise<void>
  initialValues?: TaskFormValues
  submitLabel?: string
  onCancel?: () => void
}

const emptyValues: TaskFormValues = { title: '', description: '', dueDate: '' }

export function TaskForm({
  onSubmit,
  initialValues,
  submitLabel = 'タスクを追加',
  onCancel,
}: TaskFormProps) {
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
        <label htmlFor="task-title">タイトル</label>
        <input id="task-title" type="text" {...register('title')} />
        {errors.title && <p role="alert">{errors.title.message}</p>}
      </div>

      <div className="task-form-field">
        <label htmlFor="task-description">説明</label>
        <textarea id="task-description" rows={3} {...register('description')} />
        {errors.description && <p role="alert">{errors.description.message}</p>}
      </div>

      <div className="task-form-field">
        <label htmlFor="task-due-date">期限</label>
        <input id="task-due-date" type="date" {...register('dueDate')} />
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
