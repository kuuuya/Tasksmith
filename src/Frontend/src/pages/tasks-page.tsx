import { useState } from 'react'
import { useCreateTask } from '../features/tasks/hooks'
import { TaskForm } from '../features/tasks/task-form'
import { toTaskDto, type TaskFormValues } from '../features/tasks/task-form-schema'
import { TaskList } from '../features/tasks/task-list'
import type { TaskFilter } from '../features/tasks/task-utils'

const filterLabels: Record<TaskFilter, string> = {
  all: 'すべて',
  active: '未完了',
  completed: '完了',
}

export function TasksPage() {
  const [filter, setFilter] = useState<TaskFilter>('all')
  const createTask = useCreateTask()

  const handleSubmit = async (values: TaskFormValues) => {
    await createTask.mutateAsync(toTaskDto(values))
  }

  return (
    <main className="tasks-page">
      <h1>FableTodo</h1>
      <TaskForm onSubmit={handleSubmit} />
      {createTask.isError && <p role="alert">タスクの作成に失敗しました。</p>}

      <div className="task-filter" role="group" aria-label="タスクの絞り込み">
        {(Object.keys(filterLabels) as TaskFilter[]).map((key) => (
          <button
            key={key}
            type="button"
            className={filter === key ? 'is-active' : undefined}
            onClick={() => setFilter(key)}
          >
            {filterLabels[key]}
          </button>
        ))}
      </div>

      <TaskList filter={filter} />
    </main>
  )
}
