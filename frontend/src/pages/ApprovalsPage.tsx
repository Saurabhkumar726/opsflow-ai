import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Check, X } from 'lucide-react';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { approvalService } from '../services/approvalService';

function ApprovalsContent() {
  const queryClient = useQueryClient();
  const [filter, setFilter] = useState<'All' | 'Pending' | 'Approved' | 'Rejected'>('Pending');
  const [comments, setComments] = useState<Record<string, string>>({});

  const approvalsQuery = useQuery({
    queryKey: ['approvals', filter],
    queryFn: () => approvalService.list(filter === 'All' ? undefined : filter),
  });

  const decideMutation = useMutation({
    mutationFn: ({
      id,
      decision,
      comment,
    }: {
      id: string;
      decision: 'Approved' | 'Rejected';
      comment?: string;
    }) => approvalService.decide(id, decision, comment),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['approvals'] });
      queryClient.invalidateQueries({ queryKey: ['workflow-executions'] });
    },
  });

  if (approvalsQuery.isLoading) return <StateView status="loading" />;
  if (approvalsQuery.isError) {
    return (
      <StateView
        status="error"
        title="Unable to load approvals"
        onRetry={() => approvalsQuery.refetch()}
      />
    );
  }

  const approvals = approvalsQuery.data ?? [];

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
            Approval Queue
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Review pending workflow gates and service request approvals.
          </p>
        </div>

        <div className="flex flex-wrap gap-1.5">
          {(['Pending', 'Approved', 'Rejected', 'All'] as const).map((tab) => (
            <button
              key={tab}
              type="button"
              onClick={() => setFilter(tab)}
              className={`rounded-lg px-3 py-1.5 text-xs font-medium transition-colors ${
                filter === tab
                  ? 'bg-[var(--color-primary)] text-white'
                  : 'border border-[var(--color-border)] bg-[var(--color-surface)] text-[var(--color-text-secondary)] hover:text-[var(--color-text-primary)]'
              }`}
            >
              {tab}
            </button>
          ))}
        </div>
      </div>

      {approvals.length === 0 ? (
        <StateView status="empty" title={`No ${filter.toLowerCase()} approvals`} />
      ) : (
        <div className="space-y-4">
          {approvals.map((item) => (
            <article
              key={item.id}
              className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-3"
            >
              <div className="flex flex-wrap items-start justify-between gap-2">
                <div>
                  <h2 className="font-semibold text-[var(--color-text-primary)]">{item.title}</h2>
                  <p className="text-xs text-[var(--color-text-secondary)]">
                    Ticket {item.ticketNumber}: {item.ticketTitle} · {item.approvalType}
                  </p>
                </div>
                <span className="rounded-full border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-2.5 py-0.5 text-xs font-medium text-[var(--color-text-primary)]">
                  {item.status}
                </span>
              </div>

              {item.description && (
                <p className="text-xs text-[var(--color-text-secondary)]">{item.description}</p>
              )}

              {item.status === 'Pending' && (
                <div className="flex flex-col gap-2 pt-2 sm:flex-row sm:items-center">
                  <input
                    type="text"
                    placeholder="Decision comment (optional)"
                    value={comments[item.id] ?? ''}
                    onChange={(e) =>
                      setComments((prev) => ({ ...prev, [item.id]: e.target.value }))
                    }
                    className="flex-1 rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-1.5 text-xs text-[var(--color-text-primary)]"
                  />
                  <div className="flex items-center gap-2">
                    <button
                      type="button"
                      disabled={decideMutation.isPending}
                      onClick={() =>
                        decideMutation.mutate({
                          id: item.id,
                          decision: 'Approved',
                          comment: comments[item.id],
                        })
                      }
                      className="inline-flex items-center gap-1 rounded-lg bg-emerald-600 px-3 py-1.5 text-xs font-medium text-white hover:bg-emerald-700 disabled:opacity-50"
                    >
                      <Check className="h-3.5 w-3.5" />
                      Approve
                    </button>
                    <button
                      type="button"
                      disabled={decideMutation.isPending}
                      onClick={() =>
                        decideMutation.mutate({
                          id: item.id,
                          decision: 'Rejected',
                          comment: comments[item.id],
                        })
                      }
                      className="inline-flex items-center gap-1 rounded-lg bg-rose-600 px-3 py-1.5 text-xs font-medium text-white hover:bg-rose-700 disabled:opacity-50"
                    >
                      <X className="h-3.5 w-3.5" />
                      Reject
                    </button>
                  </div>
                </div>
              )}
            </article>
          ))}
        </div>
      )}
    </div>
  );
}

export function ApprovalsPage() {
  return (
    <RequirePermission permission="Workflow.Read">
      <ApprovalsContent />
    </RequirePermission>
  );
}
