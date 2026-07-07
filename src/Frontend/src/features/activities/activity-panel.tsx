import { taskStatusLabels } from '../tasks/task-utils'
import { useActivities } from './hooks'
import type { ActivityDto } from './types'

function describe(activity: ActivityDto): string {
  switch (activity.action) {
    case 'taskCreated':
      return `${activity.actorDisplayName}が「${activity.taskTitle}」を作成しました`
    case 'taskStatusChanged':
      return (
        `${activity.actorDisplayName}が「${activity.taskTitle}」を` +
        `${taskStatusLabels[activity.oldStatus!]} → ${taskStatusLabels[activity.newStatus!]} に変更しました`
      )
    case 'taskUpdated':
      return `${activity.actorDisplayName}が「${activity.taskTitle}」を更新しました`
    case 'taskDeleted':
      return `${activity.actorDisplayName}が「${activity.taskTitle}」を削除しました`
  }
}

export function ActivityPanel({ workspaceId }: { workspaceId: string }) {
  const { data: activities, isPending, isError } = useActivities(workspaceId)

  if (isPending) {
    return <p>履歴を読み込み中...</p>
  }

  if (isError) {
    return <p role="alert">履歴の取得に失敗しました。</p>
  }

  return (
    <section className="activity-panel" aria-label="アクティビティ">
      <h2>アクティビティ</h2>
      {activities.length === 0 ? (
        <p>まだ履歴はありません。</p>
      ) : (
        <ul className="activity-list">
          {activities.map((activity) => (
            <li key={activity.id} className="activity-item">
              <span className="activity-text">{describe(activity)}</span>
              <span className="activity-time">
                {new Date(activity.occurredAt).toLocaleString()}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
