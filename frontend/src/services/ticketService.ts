import { apiClient } from './apiClient';

export interface TicketListItemDto {
  id: string;
  ticketNumber: string;
  title: string;
  type: 'Ticket' | 'Incident' | 'ServiceRequest';
  category: string;
  priority: 'Low' | 'Medium' | 'High' | 'Critical';
  status: string;
  requesterName: string;
  assignedAgentName?: string | null;
  teamName?: string | null;
  createdAt: string;
}

export interface TicketDetailDto extends TicketListItemDto {
  description: string;
  subcategory?: string | null;
  resolvedAtUtc?: string | null;
  closedAtUtc?: string | null;
  incident?: {
    impact: string;
    urgency: string;
    affectedService?: string | null;
    resolutionSummary?: string | null;
  } | null;
  serviceRequest?: {
    approvalStatus: string;
    fulfillmentNotes?: string | null;
  } | null;
}

export interface PagedTicketsResponse {
  page: number;
  pageSize: number;
  totalCount: number;
  items: TicketListItemDto[];
}

export const ticketService = {
  async list(params?: { status?: string; priority?: string; type?: string; search?: string; page?: number; pageSize?: number }) {
    const { data } = await apiClient.get<PagedTicketsResponse>('/tickets', { params });
    return data;
  },
  async getById(id: string) {
    const { data } = await apiClient.get<TicketDetailDto>(`/tickets/${id}`);
    return data;
  },
  async create(payload: {
    title: string;
    description: string;
    type: 'Ticket' | 'Incident' | 'ServiceRequest';
    category: string;
    priority: string;
  }) {
    const { data } = await apiClient.post('/tickets', payload);
    return data;
  },
  async updateStatus(id: string, status: string, resolutionSummary?: string) {
    const { data } = await apiClient.patch(`/tickets/${id}/status`, { status, resolutionSummary });
    return data;
  },
  async getComments(ticketId: string) {
    const { data } = await apiClient.get<{ id: string; authorName: string; body: string; isInternal: boolean; createdAt: string }[]>(`/tickets/${ticketId}/comments`);
    return data;
  },
  async addComment(ticketId: string, body: string, isInternal = false) {
    const { data } = await apiClient.post(`/tickets/${ticketId}/comments`, { body, isInternal });
    return data;
  },
  async getAttachments(ticketId: string) {
    const { data } = await apiClient.get<{ id: string; fileName: string; sizeBytes: number; uploadedByName: string; createdAt: string }[]>(`/tickets/${ticketId}/attachments`);
    return data;
  },
  async uploadAttachment(ticketId: string, file: File) {
    const formData = new FormData();
    formData.append('file', file);
    const { data } = await apiClient.post(`/tickets/${ticketId}/attachments`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return data;
  },
  async getHistory(ticketId: string) {
    const { data } = await apiClient.get<{ id: string; eventType: string; oldValue?: string; newValue?: string; notes?: string; actorName: string; createdAt: string }[]>(`/tickets/${ticketId}/history`);
    return data;
  },
};
