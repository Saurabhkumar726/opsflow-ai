import { apiClient } from './apiClient';

export interface NotificationDto {
  id: string;
  title: string;
  message: string;
  type: string;
  entityType?: string | null;
  entityId?: string | null;
  isRead: boolean;
  readAtUtc?: string | null;
  createdAt: string;
}

export interface NotificationsResponse {
  items: NotificationDto[];
  unreadCount: number;
}

export const notificationService = {
  async list() {
    const { data } = await apiClient.get<NotificationsResponse>('/notifications');
    return data;
  },
  async markRead(id: string) {
    const { data } = await apiClient.post(`/notifications/${id}/read`);
    return data;
  },
  async markAllRead() {
    const { data } = await apiClient.post('/notifications/read-all');
    return data;
  },
};
