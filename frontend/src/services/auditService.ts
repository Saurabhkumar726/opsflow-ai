import { apiClient } from './apiClient';

export interface AuditLogItemDto {
  id: string;
  actorUserId?: string | null;
  action: string;
  entityType: string;
  entityId: string;
  traceId?: string | null;
  createdAt: string;
}

export interface AuditLogsPageDto {
  totalCount: number;
  page: number;
  pageSize: number;
  items: AuditLogItemDto[];
}

export interface SecuritySummaryDto {
  totalAuditEvents: number;
  failedLogins: number;
  aiBlockedCount: number;
  activeUsersCount: number;
  securityHeadersEnabled: boolean;
  rateLimitingEnabled: boolean;
}

export const auditService = {
  async list(params?: { action?: string; entityType?: string; page?: number; pageSize?: number }) {
    const { data } = await apiClient.get<AuditLogsPageDto>('/audit-logs', { params });
    return data;
  },
  async getSecuritySummary() {
    const { data } = await apiClient.get<SecuritySummaryDto>('/audit-logs/security-summary');
    return data;
  },
};
