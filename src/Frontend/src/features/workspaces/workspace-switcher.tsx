import { useState } from 'react'
import { useCreateWorkspace } from './hooks'
import type { WorkspaceDto } from './types'

type WorkspaceSwitcherProps = {
  workspaces: WorkspaceDto[]
  selectedId: string
  onSelect: (workspaceId: string) => void
}

export function WorkspaceSwitcher({ workspaces, selectedId, onSelect }: WorkspaceSwitcherProps) {
  const createWorkspace = useCreateWorkspace()
  const [isCreating, setIsCreating] = useState(false)
  const [newName, setNewName] = useState('')

  const create = async (e: React.FormEvent) => {
    e.preventDefault()
    if (newName.trim() === '') {
      return
    }

    const workspace = await createWorkspace.mutateAsync(newName.trim())
    setNewName('')
    setIsCreating(false)
    onSelect(workspace.id)
  }

  return (
    <div className="workspace-switcher">
      <select
        aria-label="ワークスペースを選択"
        value={selectedId}
        onChange={(e) => onSelect(e.target.value)}
      >
        {workspaces.map((workspace) => (
          <option key={workspace.id} value={workspace.id}>
            {workspace.name}
          </option>
        ))}
      </select>

      {isCreating ? (
        <form className="workspace-create-form" onSubmit={create}>
          <input
            aria-label="新しいワークスペース名"
            type="text"
            value={newName}
            onChange={(e) => setNewName(e.target.value)}
            placeholder="ワークスペース名"
          />
          <button type="submit" disabled={createWorkspace.isPending}>
            作成
          </button>
          <button type="button" onClick={() => setIsCreating(false)}>
            キャンセル
          </button>
        </form>
      ) : (
        <button type="button" onClick={() => setIsCreating(true)}>
          + 新規
        </button>
      )}
    </div>
  )
}
