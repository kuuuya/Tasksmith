import { useState } from 'react'
import { useCompleteTask, useDeleteTask, useReopenTask, useTasks, useUpdateTask } from './hooks'
import { TaskForm } from './task-form'
import { toFormValues, toTaskDto, type TaskFormValues } from './task-form-schema'
import { filterTasks, isOverdue, type TaskFilter } from './task-utils'
import type { TaskDto } from './types'

export function TaskList({ filter }: { filter: TaskFilter }) {
  const { data: tasks, isPending, isError } = useTasks()

  if (isPending) {
    return <p>読み込み中...</p>
  }

  if (isError) {
    return <p role="alert">タスクの取得に失敗しました。APIが起動しているか確認してください。</p>
  }

  if (tasks.length === 0) {
    return <p>タスクはまだありません。最初のタスクを追加してください。</p>
  }

  const visibleTasks = filterTasks(tasks, filter)
  if (visibleTasks.length === 0) {
    return <p>この条件に一致するタスクはありません。</p>
  }

  return (
    <ul className="task-list">
      {visibleTasks.map((task) => (
        <TaskListItem key={task.id} task={task} />
      ))}
    </ul>
  )
}

function TaskListItem({ task }: { task: TaskDto }) {
  const [isEditing, setIsEditing] = useState(false)
  const completeTask = useCompleteTask()
  const reopenTask = useReopenTask()
  const deleteTask = useDeleteTask()
  const updateTask = useUpdateTask()

  const toggleCompletion = () => {
    if (task.isCompleted) {
      reopenTask.mutate(task.id)
    } else {
      completeTask.mutate(task.id)
    }
  }

  const handleUpdate = async (values: TaskFormValues) => {
    await updateTask.mutateAsync({ id: task.id, body: toTaskDto(values) })
    setIsEditing(false)
  }

  if (isEditing) {
    return (
      <li className="task-item task-item-editing">
        <TaskForm
          initialValues={toFormValues(task)}
          submitLabel="保存"
          onSubmit={handleUpdate}
          onCancel={() => setIsEditing(false)}
        />
        {updateTask.isError && <p role="alert">タスクの更新に失敗しました。</p>}
      </li>
    )
  }

  const overdue = isOverdue(task)

  return (
    <li className={task.isCompleted ? 'task-item task-item-completed' : 'task-item'}>
      <label className="task-item-main">
        <input type="checkbox" checked={task.isCompleted} onChange={toggleCompletion} />
        <span className="task-item-body">
          <span className="task-item-title">{task.title}</span>
          {task.description && <span className="task-item-description">{task.description}</span>}
        </span>
      </label>
      {overdue && <span className="task-item-overdue-badge">期限切れ</span>}
      {task.dueDate && (
        <span className={overdue ? 'task-item-due task-item-due-overdue' : 'task-item-due'}>
          期限: {new Date(task.dueDate).toLocaleDateString()}
        </span>
      )}
      <button type="button" onClick={() => setIsEditing(true)}>
        編集
      </button>
      <button type="button" className="task-item-delete" onClick={() => deleteTask.mutate(task.id)}>
        削除
      </button>
    </li>
  )
}
