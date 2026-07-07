import { useState } from 'react'
import { ApiError } from '../../shared/api/api-client'
import { useAuth } from '../../shared/auth/auth-context'
import { useAddMember, useMembers, useRemoveMember } from './hooks'

const roleLabels = { owner: 'オーナー', member: 'メンバー' } as const

export function MembersPanel({ workspaceId, isOwner }: { workspaceId: string; isOwner: boolean }) {
  const { auth } = useAuth()
  const { data: members, isPending, isError } = useMembers(workspaceId)
  const addMember = useAddMember(workspaceId)
  const removeMember = useRemoveMember(workspaceId)
  const [inviteEmail, setInviteEmail] = useState('')
  const [inviteError, setInviteError] = useState<string | null>(null)

  const invite = async (e: React.FormEvent) => {
    e.preventDefault()
    if (inviteEmail.trim() === '') {
      return
    }

    setInviteError(null)
    try {
      await addMember.mutateAsync(inviteEmail.trim())
      setInviteEmail('')
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        setInviteError('そのメールアドレスのユーザーが見つかりません')
      } else if (error instanceof ApiError && error.status === 409) {
        setInviteError('このユーザーは既にメンバーです')
      } else {
        setInviteError('メンバーの追加に失敗しました')
      }
    }
  }

  if (isPending) {
    return <p>メンバーを読み込み中...</p>
  }

  if (isError) {
    return <p role="alert">メンバーの取得に失敗しました。</p>
  }

  return (
    <section className="members-panel" aria-label="メンバー">
      <h2>メンバー</h2>
      <ul className="members-list">
        {members.map((member) => (
          <li key={member.userId} className="member-item">
            <span className="member-name">
              {member.displayName}
              {member.userId === auth?.user.userId && ' (自分)'}
            </span>
            <span className="member-email">{member.email}</span>
            <span className={`member-role member-role-${member.role}`}>
              {roleLabels[member.role]}
            </span>
            {isOwner && member.role !== 'owner' && (
              <button
                type="button"
                className="task-item-delete"
                onClick={() => removeMember.mutate(member.userId)}
              >
                削除
              </button>
            )}
          </li>
        ))}
      </ul>

      {isOwner && (
        <form className="invite-form" onSubmit={invite}>
          <label htmlFor="invite-email">メールアドレスで招待</label>
          <div className="invite-form-row">
            <input
              id="invite-email"
              type="email"
              value={inviteEmail}
              onChange={(e) => setInviteEmail(e.target.value)}
              placeholder="member@example.com"
            />
            <button type="submit" disabled={addMember.isPending}>
              招待
            </button>
          </div>
          {inviteError && <p role="alert">{inviteError}</p>}
        </form>
      )}
    </section>
  )
}
