import { useQuery } from '@tanstack/react-query'
import { fetchActivities } from './api'

export function useActivities(workspaceId: string) {
  return useQuery({
    queryKey: ['activities', workspaceId],
    queryFn: () => fetchActivities(workspaceId),
    refetchInterval: 15_000,
  })
}
