import { useMutation, useQuery } from '@tanstack/react-query';
import { StateView } from '../components/common/StateView';
import { slaService } from '../services/slaService';
import { useAuthStore } from '../store/useAuthStore';
import { hasPermission } from '../utils/permissions';

export function SlaMonitoringPage() {
  const user = useAuthStore((s) => s.user);
  const canEvaluate = hasPermission(user, 'Ticket.Update');

  const policiesQuery = useQuery({
    queryKey: ['sla-policies'],
    queryFn: slaService.getPolicies,
  });

  const evalMutation = useMutation({
    mutationFn: slaService.evaluate,
  });

  if (policiesQuery.isLoading) return <StateView status="loading" />;
  if (policiesQuery.isError) {
    return (
      <StateView
        status="error"
        title="Unable to load SLA policies"
        onRetry={() => policiesQuery.refetch()}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
            SLA &amp; Escalation Policies
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Response/resolution targets and automated 70% / 85% / 95% / 100% escalation thresholds.
          </p>
        </div>
        {canEvaluate && (
          <button
            type="button"
            disabled={evalMutation.isPending}
            onClick={() => evalMutation.mutate()}
            className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]"
          >
            {evalMutation.isPending ? 'Evaluating...' : 'Run SLA Evaluation'}
          </button>
        )}
      </div>

      {evalMutation.data && (
        <div className="rounded-xl border border-[var(--color-primary)]/40 bg-[var(--color-surface)] p-4 text-sm">
          Evaluated <strong>{evalMutation.data.evaluatedCount}</strong> active SLAs · Warnings:{' '}
          <strong>{evalMutation.data.warningsTriggered}</strong> · Escalated:{' '}
          <strong>{evalMutation.data.escalatedCount}</strong> · Breached:{' '}
          <strong>{evalMutation.data.breachedCount}</strong>
        </div>
      )}

      <div className="grid gap-4 sm:grid-cols-2">
        {(policiesQuery.data ?? []).map((p) => (
          <div key={p.id} className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-3">
            <div className="flex items-center justify-between">
              <h2 className="font-semibold text-[var(--color-text-primary)]">{p.name}</h2>
              <span className="rounded bg-[var(--color-background-secondary)] px-2 py-0.5 text-xs font-semibold text-[var(--color-accent)]">
                {p.priority}
              </span>
            </div>
            <p className="text-xs text-[var(--color-text-secondary)]">
              First response: {p.responseTargetMinutes}m · Resolution target: {p.resolutionTargetMinutes}m
            </p>
            <div className="flex flex-wrap gap-1.5">
              {p.escalationRules.map((r) => (
                <span key={r.thresholdPercent} className="rounded border border-[var(--color-border)] px-2 py-0.5 text-[11px] text-[var(--color-text-secondary)]">
                  {r.thresholdPercent}% → {r.actionType}
                </span>
              ))}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
