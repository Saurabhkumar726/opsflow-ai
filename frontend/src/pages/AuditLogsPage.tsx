import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ShieldCheck } from 'lucide-react';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { auditService } from '../services/auditService';

function AuditLogsContent() {
  const [actionFilter, setActionFilter] = useState('');

  const summaryQuery = useQuery({
    queryKey: ['security-summary'],
    queryFn: auditService.getSecuritySummary,
  });

  const logsQuery = useQuery({
    queryKey: ['audit-logs', actionFilter],
    queryFn: () =>
      auditService.list({
        action: actionFilter || undefined,
        page: 1,
        pageSize: 50,
      }),
  });

  if (logsQuery.isLoading) return <StateView status="loading" />;
  if (logsQuery.isError) {
    return (
      <StateView
        status="error"
        title="Unable to load audit logs"
        onRetry={() => logsQuery.refetch()}
      />
    );
  }

  const summary = summaryQuery.data;
  const items = logsQuery.data?.items ?? [];

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-2.5">
        <ShieldCheck className="h-6 w-6 text-[var(--color-primary)]" />
        <div>
          <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
            Audit Logs &amp; Security Hardening
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Monitor immutable security events, OWASP header posture, and rate limiting status.
          </p>
        </div>
      </div>

      {summary && (
        <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
            <p className="text-xs text-[var(--color-text-secondary)]">Total Audit Events</p>
            <p className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">
              {summary.totalAuditEvents}
            </p>
          </div>
          <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
            <p className="text-xs text-[var(--color-text-secondary)]">Failed Logins</p>
            <p className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">
              {summary.failedLogins}
            </p>
          </div>
          <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
            <p className="text-xs text-[var(--color-text-secondary)]">AI Prompts Blocked</p>
            <p className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">
              {summary.aiBlockedCount}
            </p>
          </div>
          <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
            <p className="text-xs text-[var(--color-text-secondary)]">Security Controls</p>
            <p className="mt-1 text-xs font-semibold text-[var(--color-success)]">
              Headers: {summary.securityHeadersEnabled ? 'Enabled' : 'Off'} · Rate Limit:{' '}
              {summary.rateLimitingEnabled ? 'Enabled' : 'Off'}
            </p>
          </div>
        </section>
      )}

      <div className="flex items-center gap-3">
        <input
          type="text"
          value={actionFilter}
          onChange={(e) => setActionFilter(e.target.value)}
          placeholder="Filter by exact action (e.g. TicketCreated, WorkflowPublished)..."
          className="w-full max-w-md rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-sm text-[var(--color-text-primary)]"
        />
      </div>

      {items.length === 0 ? (
        <StateView status="empty" title="No audit events found" />
      ) : (
        <div className="overflow-x-auto rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)]">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-[var(--color-border)] bg-[var(--color-background-secondary)] text-[var(--color-text-secondary)]">
              <tr>
                <th className="px-4 py-3 font-semibold">Timestamp (UTC)</th>
                <th className="px-4 py-3 font-semibold">Action</th>
                <th className="px-4 py-3 font-semibold">Entity</th>
                <th className="px-4 py-3 font-semibold">Entity ID</th>
                <th className="px-4 py-3 font-semibold">Trace ID</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[var(--color-border)]">
              {items.map((item) => (
                <tr key={item.id} className="hover:bg-[var(--color-background-secondary)]/50">
                  <td className="whitespace-nowrap px-4 py-2.5 text-[var(--color-text-secondary)]">
                    {new Date(item.createdAt).toLocaleString()}
                  </td>
                  <td className="px-4 py-2.5 font-medium text-[var(--color-text-primary)]">
                    {item.action}
                  </td>
                  <td className="px-4 py-2.5 text-[var(--color-text-secondary)]">
                    {item.entityType}
                  </td>
                  <td className="px-4 py-2.5 font-mono text-[11px] text-[var(--color-text-secondary)]">
                    {item.entityId}
                  </td>
                  <td className="px-4 py-2.5 font-mono text-[11px] text-[var(--color-text-muted)]">
                    {item.traceId ?? '-'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

export function AuditLogsPage() {
  return (
    <RequirePermission permission="AuditLog.Read">
      <AuditLogsContent />
    </RequirePermission>
  );
}
