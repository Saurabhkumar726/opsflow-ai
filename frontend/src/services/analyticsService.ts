import { apiClient } from './apiClient';

export interface MetricBucketDto {
  key: string;
  count: number;
}

export interface AnalyticsOverviewDto {
  tickets: {
    total: number;
    open: number;
    resolved: number;
    byStatus: MetricBucketDto[];
    byPriority: MetricBucketDto[];
    byCategory: MetricBucketDto[];
  };
  sla: {
    totalTracked: number;
    breached: number;
    complianceRatePercent: number;
  };
  operations: {
    totalWorkflowExecutions: number;
    pendingApprovals: number;
    totalAiExecutions: number;
    blockedAiExecutions: number;
  };
}

export const analyticsService = {
  async getOverview() {
    const { data } = await apiClient.get<AnalyticsOverviewDto>('/analytics/overview');
    return data;
  },
  async exportTicketsCsv() {
    const response = await apiClient.get<Blob>('/analytics/tickets/export', {
      responseType: 'blob',
    });
    const url = URL.createObjectURL(response.data);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'opsflow-tickets-report.csv';
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  },
};
