import { useEffect } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { notificationService, type NotificationDto, type NotificationsResponse } from '../services/notificationService';
import { useAuthStore } from '../store/useAuthStore';

const apiBase = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5242/api/v1';
const hubUrl = apiBase.replace(/\/api\/v1\/?$/, '') + '/hubs/notifications';

export function useNotifications() {
  const queryClient = useQueryClient();
  const accessToken = useAuthStore((s) => s.accessToken);

  const query = useQuery({
    queryKey: ['notifications'],
    queryFn: notificationService.list,
    enabled: Boolean(accessToken),
  });

  useEffect(() => {
    if (!accessToken) return;

    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl, { accessTokenFactory: () => accessToken })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('ReceiveNotification', (incoming: NotificationDto) => {
      queryClient.setQueryData<NotificationsResponse>(['notifications'], (prev) => {
        const current = prev ?? { items: [], unreadCount: 0 };
        return {
          items: [incoming, ...current.items].slice(0, 50),
          unreadCount: current.unreadCount + 1,
        };
      });
    });

    void connection.start().catch(() => {
      // Fall back to React Query polling/refetch if SignalR hub is unavailable
    });

    return () => {
      void connection.stop();
    };
  }, [accessToken, queryClient]);

  const markReadMutation = useMutation({
    mutationFn: notificationService.markRead,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  const markAllReadMutation = useMutation({
    mutationFn: notificationService.markAllRead,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['notifications'] }),
  });

  return {
    items: query.data?.items ?? [],
    unreadCount: query.data?.unreadCount ?? 0,
    isLoading: query.isLoading,
    markRead: (id: string) => markReadMutation.mutate(id),
    markAllRead: () => markAllReadMutation.mutate(),
  };
}
