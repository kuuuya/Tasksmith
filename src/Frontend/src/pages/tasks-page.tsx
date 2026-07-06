import { useCreateTask } from '../features/tasks/hooks'
import { TaskForm } from '../features/tasks/task-form'
import { toCreateTaskDto, type TaskFormValues } from '../features/tasks/task-form-schema'
import { TaskList } from '../features/tasks/task-list'

export function TasksPage() {
  const createTask = useCreateTask()

  const handleSubmit = async (values: TaskFormValues) => {
    await createTask.mutateAsync(toCreateTaskDto(values))
  }

  return (
    <main className="tasks-page">
      <h1>FableTodo</h1>
      <TaskForm onSubmit={handleSubmit} />
      <TaskList />
    </main>
  )
}
