import { useQuery } from '@tanstack/react-query';
import { BarChart3, Download } from 'lucide-react';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { analyticsService, type MetricBucketDto } from '../services/analyticsService';

function BucketList({ title, items, total }: { title: string; items: MetricBucketDto[]; total: number }) {
  return (
    <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-3">
      <h2 className="text-sm font-semibold text-[var(--color-text-primary)]">{title}</h2>
      {items.length === 0 ? (
        <p className="text-xs text-[var(--color-text-secondary)]">No data recorded yet.</p>
      ) : (
        <div className="space-y-2.5">
          {items.map((item) => {
            const pct = total > 0 ? Math.round((item.count / total) * 100) : 0;
            return (
              <div key={item.key} className="space-y-1 text-xs">
                <div className="flex justify-between">
                  <span className="font-medium text-[var(--color-text-primary)]">{item.key}</span>
                  <span className="text-[var(--color-text-secondary)]">
                    {item.count} ({pct}%)
                  </span>
                </div>
                <div className="h-2 overflow-hidden rounded-full bg-[var(--color-background-secondary)]">
                  <div
                    className="h-full rounded-full bg-[var(--color-primary)]"
                    style={{ width: `${pct}%` }}
                  />
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}

function AnalyticsContent() {
  const overviewQuery = useQuery({
    queryKey: ['analytics-overview'],
    queryFn: analyticsService.getOverview,
  });

  if (overviewQuery.isLoading) return <StateView status="loading" />;
  if (overviewQuery.isError || !overviewQuery.data) {
    return (
      <StateView
        status="error"
        title="Unable to load analytics"
        onRetry={() => overviewQuery.refetch()}
      />
    );
  }

  const { tickets, sla, operations } = overviewQuery.data;

  return (
    <div className="space-y-8">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-2.5">
          <BarChart3 className="h-6 w-6 text-[var(--color-primary)]" />
          <div>
            <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
              Analytics &amp; Reporting
            </h1>
            <p className="text-sm text-[var(--color-text-secondary)]">
              Live ticket volume, SLA compliance, workflow automation, and AI governance metrics.
            </p>
          </div>
        </div>
        <button
          type="button"
          onClick={() => void analyticsService.exportTicketsCsv()}
          className="inline-flex items-center gap-1.5 self-start rounded-lg bg-[var(--color-primary)] px-3.5 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)]"
        >
          <Download className="h-3.5 w-3.5" />
          Export CSV
        </button>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
          <p className="text-xs text-[var(--color-text-secondary)]">Total Tickets</p>
          <p className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">{tickets.total}</p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            {tickets.open} open · {tickets.resolved} resolved
          </p>
        </div>
        <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
          <p className="text-xs text-[var(--color-text-secondary)]">SLA Compliance</p>
          <p className="mt-1 text-2xl font-bold text-[var(--color-success)]">
            {sla.complianceRatePercent}%
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            {sla.breached} breached of {sla.totalTracked} tracked
          </p>
        </div>
        <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
          <p className="text-xs text-[var(--color-text-secondary)]">Workflows &amp; Approvals</p>
          <p className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">
            {operations.totalWorkflowExecutions}
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            {operations.pendingApprovals} pending approvals
          </p>
        </div>
        <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
          <p className="text-xs text-[var(--color-text-secondary)]">AI Executions</p>
          <p className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">
            {operations.totalAiExecutions}
          </p>
          <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
            {operations.blockedAiExecutions} blocked by guardrails
          </p>
        </div>
      </section>

      <section className="grid gap-4 lg:grid-cols-3">
        <BucketList title="Tickets by Status" items={tickets.byStatus} total={tickets.total} />
        <BucketList title="Tickets by Priority" items={tickets.byPriority} total={tickets.total} />
        <BucketList title="Tickets by Category" items={tickets.byCategory} total={tickets.total} />
      </section>
    </div>
  );
}

export function AnalyticsPage() {
  return (
    <RequirePermission permission="Report.Read">
      <AnalyticsContent />
    </RequirePermission>
  );
}
