import { useCompleteTask, useDeleteTask, useReopenTask, useTasks } from './hooks'
import type { TaskDto } from './types'

export function TaskList() {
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

  return (
    <ul className="task-list">
      {tasks.map((task) => (
        <TaskListItem key={task.id} task={task} />
      ))}
    </ul>
  )
}

function TaskListItem({ task }: { task: TaskDto }) {
  const completeTask = useCompleteTask()
  const reopenTask = useReopenTask()
  const deleteTask = useDeleteTask()

  const toggleCompletion = () => {
    if (task.isCompleted) {
      reopenTask.mutate(task.id)
    } else {
      completeTask.mutate(task.id)
    }
  }

  return (
    <li className={task.isCompleted ? 'task-item task-item-completed' : 'task-item'}>
      <label className="task-item-main">
        <input type="checkbox" checked={task.isCompleted} onChange={toggleCompletion} />
        <span className="task-item-title">{task.title}</span>
      </label>
      {task.dueDate && (
        <span className="task-item-due">期限: {new Date(task.dueDate).toLocaleDateString()}</span>
      )}
      <button type="button" onClick={() => deleteTask.mutate(task.id)}>
        削除
      </button>
    </li>
  )
}
