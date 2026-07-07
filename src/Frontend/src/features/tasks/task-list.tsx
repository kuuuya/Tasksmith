import { useState } from 'react'
import {
  useChangeTaskStatus,
  useDeleteTask,
  useTaskHistory,
  useTasks,
  useUndoTask,
  useUpdateTask,
} from './hooks'
import { TaskForm } from './task-form'
import { toFormValues, toTaskDto, type TaskFormValues } from './task-form-schema'
import {
  allowedTransitions,
  filterTasks,
  isOverdue,
  recurrenceLabels,
  taskStatusLabels,
  type TaskFilter,
} from './task-utils'
import type { TaskDto, TaskStatus } from './types'

export function TaskList({ workspaceId, filter }: { workspaceId: string; filter: TaskFilter }) {
  const { data: tasks, isPending, isError } = useTasks(workspaceId)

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
        <TaskListItem key={task.id} workspaceId={workspaceId} task={task} />
      ))}
    </ul>
  )
}

function TaskListItem({ workspaceId, task }: { workspaceId: string; task: TaskDto }) {
  const [isEditing, setIsEditing] = useState(false)
  const [showHistory, setShowHistory] = useState(false)
  const changeStatus = useChangeTaskStatus(workspaceId)
  const deleteTask = useDeleteTask(workspaceId)
  const updateTask = useUpdateTask(workspaceId)
  const undoTask = useUndoTask(workspaceId)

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
  const isDone = task.status === 'done'

  return (
    <li className={isDone ? 'task-item task-item-completed' : 'task-item'}>
      <span className={`task-status-badge task-status-${task.status}`}>
        {taskStatusLabels[task.status]}
      </span>
      <span className="task-item-body">
        <span className="task-item-title">{task.title}</span>
        {task.description && <span className="task-item-description">{task.description}</span>}
        {changeStatus.isError && <span role="alert">状態を変更できませんでした。</span>}
      </span>
      {task.recurrence !== 'none' && (
        <span className="task-item-recurrence">🔁 {recurrenceLabels[task.recurrence]}</span>
      )}
      {overdue && <span className="task-item-overdue-badge">期限切れ</span>}
      {task.dueDate && (
        <span className={overdue ? 'task-item-due task-item-due-overdue' : 'task-item-due'}>
          期限: {new Date(task.dueDate).toLocaleDateString()}
        </span>
      )}
      <select
        className="task-status-select"
        aria-label={`${task.title} の状態を変更`}
        value={task.status}
        onChange={(e) => changeStatus.mutate({ id: task.id, status: e.target.value as TaskStatus })}
      >
        <option value={task.status} disabled>
          {taskStatusLabels[task.status]}
        </option>
        {allowedTransitions[task.status].map((next) => (
          <option key={next} value={next}>
            → {taskStatusLabels[next]}
          </option>
        ))}
      </select>
      <button type="button" onClick={() => setIsEditing(true)}>
        編集
      </button>
      <button
        type="button"
        title="直前の操作を取り消す"
        onClick={() => undoTask.mutate(task.id)}
        disabled={undoTask.isPending}
      >
        ↩ 元に戻す
      </button>
      <button type="button" onClick={() => setShowHistory((v) => !v)}>
        履歴
      </button>
      <button type="button" className="task-item-delete" onClick={() => deleteTask.mutate(task.id)}>
        削除
      </button>
      {undoTask.isError && <span role="alert">元に戻せませんでした。</span>}
      {showHistory && <TaskHistoryPanel workspaceId={workspaceId} taskId={task.id} />}
    </li>
  )
}

function TaskHistoryPanel({ workspaceId, taskId }: { workspaceId: string; taskId: string }) {
  const { data: history, isPending, isError } = useTaskHistory(workspaceId, taskId, true)

  if (isPending) {
    return <div className="task-history">読み込み中...</div>
  }

  if (isError) {
    return (
      <div className="task-history" role="alert">
        履歴の取得に失敗しました。
      </div>
    )
  }

  return (
    <div className="task-history">
      <ul>
        {history.map((entry) => (
          <li key={entry.id}>
            <span className="task-history-summary">
              {entry.actorDisplayName}: {entry.summary}
            </span>
            <span className="task-history-time">
              {new Date(entry.occurredAt).toLocaleString()}
            </span>
          </li>
        ))}
      </ul>
    </div>
  )
}
