import { apiClient } from './apiClient';

export interface ApprovalDecisionDto {
  id: string;
  approverUserId?: string | null;
  stepOrder: number;
  decision: string;
  comment?: string | null;
  decidedAtUtc?: string | null;
}

export interface ApprovalRequestDto {
  id: string;
  ticketId: string;
  ticketNumber: string;
  ticketTitle: string;
  workflowExecutionId?: string | null;
  title: string;
  description?: string | null;
  approvalType: string;
  status: string;
  requiredApprovals: number;
  createdAt: string;
  completedAtUtc?: string | null;
  decisions: ApprovalDecisionDto[];
}

export const approvalService = {
  async list(status?: string) {
    const { data } = await apiClient.get<ApprovalRequestDto[]>('/approvals', {
      params: status ? { status } : undefined,
    });
    return data;
  },
  async decide(id: string, decision: 'Approved' | 'Rejected', comment?: string) {
    const { data } = await apiClient.post(`/approvals/${id}/decide`, { decision, comment });
    return data;
  },
};
