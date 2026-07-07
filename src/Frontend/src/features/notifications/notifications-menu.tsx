import { useState } from 'react'
import { useMarkNotificationRead, useNotifications } from './hooks'

export function NotificationsMenu() {
  const { data: notifications } = useNotifications()
  const markRead = useMarkNotificationRead()
  const [isOpen, setIsOpen] = useState(false)

  const unreadCount = notifications?.filter((n) => !n.isRead).length ?? 0

  return (
    <div className="notifications-menu">
      <button
        type="button"
        aria-label={`通知 (未読${unreadCount}件)`}
        onClick={() => setIsOpen((v) => !v)}
      >
        🔔
        {unreadCount > 0 && <span className="notifications-badge">{unreadCount}</span>}
      </button>

      {isOpen && (
        <div className="notifications-dropdown" role="region" aria-label="通知一覧">
          {notifications === undefined || notifications.length === 0 ? (
            <p className="notifications-empty">通知はありません</p>
          ) : (
            <ul>
              {notifications.map((notification) => (
                <li
                  key={notification.id}
                  className={notification.isRead ? 'notification-read' : 'notification-unread'}
                >
                  <button
                    type="button"
                    onClick={() => {
                      if (!notification.isRead) {
                        markRead.mutate(notification.id)
                      }
                    }}
                  >
                    <span className="notification-message">{notification.message}</span>
                    <span className="notification-time">
                      {new Date(notification.createdAt).toLocaleString()}
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}
