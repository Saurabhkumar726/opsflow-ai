import '@testing-library/jest-dom/vitest';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { AnalyticsPage } from './AnalyticsPage';

vi.mock('../store/useAuthStore', () => ({
  useAuthStore: (selector: (s: { user: { permissions: string[]; roles: string[] } }) => unknown) =>
    selector({ user: { permissions: ['Report.Read'], roles: ['Organization Admin'] } }),
}));

vi.mock('../services/analyticsService', () => ({
  analyticsService: {
    getOverview: vi.fn().mockResolvedValue({
      tickets: {
        total: 12,
        open: 4,
        resolved: 8,
        byStatus: [{ key: 'Resolved', count: 8 }, { key: 'New', count: 4 }],
        byPriority: [{ key: 'High', count: 5 }],
        byCategory: [{ key: 'Network', count: 6 }],
      },
      sla: { totalTracked: 10, breached: 1, complianceRatePercent: 90.0 },
      operations: {
        totalWorkflowExecutions: 15,
        pendingApprovals: 2,
        totalAiExecutions: 9,
        blockedAiExecutions: 1,
      },
    }),
    exportTicketsCsv: vi.fn(),
  },
}));

describe('AnalyticsPage', () => {
  it('renders KPI cards, SLA compliance, and CSV export button', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });

    render(
      <QueryClientProvider client={qc}>
        <AnalyticsPage />
      </QueryClientProvider>,
    );

    await waitFor(() => expect(screen.getByText('90%')).toBeInTheDocument());
    expect(screen.getByText('Analytics & Reporting')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Export CSV/i })).toBeInTheDocument();
  });
});
