import { useEffect, useState } from 'react'
import { ActivityPanel } from '../features/activities/activity-panel'
import { NotificationsMenu } from '../features/notifications/notifications-menu'
import { useCreateTask } from '../features/tasks/hooks'
import { TaskForm } from '../features/tasks/task-form'
import { toTaskDto, type TaskFormValues } from '../features/tasks/task-form-schema'
import { TaskList } from '../features/tasks/task-list'
import type { TaskFilter } from '../features/tasks/task-utils'
import { useWorkspaces } from '../features/workspaces/hooks'
import { MembersPanel } from '../features/workspaces/members-panel'
import { WorkspaceSwitcher } from '../features/workspaces/workspace-switcher'
import type { WorkspaceDto } from '../features/workspaces/types'
import { useAuth } from '../shared/auth/auth-context'

const filterLabels: Record<TaskFilter, string> = {
  all: 'すべて',
  active: '未完了',
  completed: '完了',
}

const selectedWorkspaceKey = 'fabletodo.selected-workspace'

export function TasksPage() {
  const { auth, signOut } = useAuth()
  const { data: workspaces, isPending, isError } = useWorkspaces()
  const [selectedId, setSelectedId] = useState<string | null>(
    () => localStorage.getItem(selectedWorkspaceKey),
  )
  const [showMembers, setShowMembers] = useState(false)
  const [showActivities, setShowActivities] = useState(false)

  // 選択中のワークスペースが一覧に存在しなければ先頭を選ぶ
  const workspace: WorkspaceDto | undefined =
    workspaces?.find((w) => w.id === selectedId) ?? workspaces?.[0]

  useEffect(() => {
    if (workspace !== undefined) {
      localStorage.setItem(selectedWorkspaceKey, workspace.id)
    }
  }, [workspace])

  if (isPending) {
    return <main className="tasks-page">読み込み中...</main>
  }

  if (isError || workspace === undefined) {
    return (
      <main className="tasks-page">
        <p role="alert">ワークスペースの取得に失敗しました。再読み込みしてください。</p>
      </main>
    )
  }

  return (
    <main className="tasks-page">
      <header className="app-header">
        <h1>FableTodo</h1>
        <div className="app-header-user">
          <NotificationsMenu />
          <span>{auth?.user.displayName}</span>
          <button type="button" onClick={signOut}>
            ログアウト
          </button>
        </div>
      </header>

      <div className="workspace-bar">
        <WorkspaceSwitcher
          workspaces={workspaces}
          selectedId={workspace.id}
          onSelect={setSelectedId}
        />
        <div className="workspace-bar-actions">
          <button type="button" onClick={() => setShowActivities((v) => !v)}>
            {showActivities ? '履歴を隠す' : '履歴'}
          </button>
          <button type="button" onClick={() => setShowMembers((v) => !v)}>
            {showMembers ? 'メンバーを隠す' : 'メンバー'}
          </button>
        </div>
      </div>

      {showActivities && <ActivityPanel workspaceId={workspace.id} />}
      {showMembers && (
        <MembersPanel workspaceId={workspace.id} isOwner={workspace.myRole === 'owner'} />
      )}

      <TasksSection key={workspace.id} workspaceId={workspace.id} />
    </main>
  )
}

function TasksSection({ workspaceId }: { workspaceId: string }) {
  const [filter, setFilter] = useState<TaskFilter>('all')
  const createTask = useCreateTask(workspaceId)

  const handleSubmit = async (values: TaskFormValues) => {
    await createTask.mutateAsync(toTaskDto(values))
  }

  return (
    <>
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

      <TaskList workspaceId={workspaceId} filter={filter} />
    </>
  )
}
