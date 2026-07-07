import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addMember, createWorkspace, fetchMembers, fetchWorkspaces, removeMember } from './api'

const workspacesQueryKey = ['workspaces'] as const
const membersQueryKey = (workspaceId: string) => ['workspace-members', workspaceId] as const

export function useWorkspaces() {
  return useQuery({ queryKey: workspacesQueryKey, queryFn: fetchWorkspaces })
}

export function useCreateWorkspace() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (name: string) => createWorkspace(name),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: workspacesQueryKey }),
  })
}

export function useMembers(workspaceId: string) {
  return useQuery({
    queryKey: membersQueryKey(workspaceId),
    queryFn: () => fetchMembers(workspaceId),
  })
}

export function useAddMember(workspaceId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (email: string) => addMember(workspaceId, email),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: membersQueryKey(workspaceId) }),
  })
}

export function useRemoveMember(workspaceId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (userId: string) => removeMember(workspaceId, userId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: membersQueryKey(workspaceId) }),
  })
}
