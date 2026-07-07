export type WorkspaceRole = 'owner' | 'member'

export type WorkspaceDto = {
  id: string
  name: string
  myRole: WorkspaceRole
}

export type WorkspaceMemberDto = {
  userId: string
  email: string
  displayName: string
  role: WorkspaceRole
}
