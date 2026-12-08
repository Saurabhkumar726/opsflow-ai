import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus } from 'lucide-react';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { WorkflowCanvasBuilder } from '../components/workflows/WorkflowCanvasBuilder';
import {
  workflowService,
  type SaveWorkflowPayload,
  type WorkflowDto,
} from '../services/workflowService';

function WorkflowsContent() {
  const queryClient = useQueryClient();
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<string | 'new' | null>(null);

  const workflowsQuery = useQuery({
    queryKey: ['workflows'],
    queryFn: workflowService.list,
  });

  const executionsQuery = useQuery({
    queryKey: ['workflow-executions'],
    queryFn: workflowService.getExecutions,
  });

  const saveMutation = useMutation({
    mutationFn: ({ payload, existingId }: { payload: SaveWorkflowPayload; existingId?: string }) =>
      existingId ? workflowService.update(existingId, payload) : workflowService.create(payload),
    onSuccess: (saved) => {
      queryClient.invalidateQueries({ queryKey: ['workflows'] });
      setSelectedWorkflowId(saved.id);
    },
  });

  const publishMutation = useMutation({
    mutationFn: workflowService.publish,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['workflows'] }),
  });

  if (workflowsQuery.isLoading) return <StateView status="loading" />;
  if (workflowsQuery.isError) {
    return <StateView status="error" title="Unable to load workflows" onRetry={() => workflowsQuery.refetch()} />;
  }

  const workflows = workflowsQuery.data ?? [];
  const activeWorkflow: WorkflowDto | null =
    selectedWorkflowId === 'new'
      ? null
      : workflows.find((w) => w.id === selectedWorkflowId) ?? workflows[0] ?? null;

  return (
    <div className="space-y-8">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
            Visual Workflow Builder
          </h1>
          <p className="text-sm text-[var(--color-text-secondary)]">
            Design triggers, conditional branches, automated actions, and inspect execution history.
          </p>
        </div>
        <button
          type="button"
          onClick={() => setSelectedWorkflowId('new')}
          className="inline-flex items-center gap-1.5 self-start rounded-lg bg-[var(--color-primary)] px-3.5 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)]"
        >
          <Plus className="h-3.5 w-3.5" />
          New Workflow
        </button>
      </div>

      <section className="grid gap-4 lg:grid-cols-2">
        {workflows.map((wf) => {
          const isSelected = activeWorkflow?.id === wf.id;
          return (
            <div
              key={wf.id}
              onClick={() => setSelectedWorkflowId(wf.id)}
              className={`cursor-pointer rounded-xl border bg-[var(--color-surface)] p-5 space-y-3 transition-colors ${
                isSelected
                  ? 'border-[var(--color-primary)] ring-1 ring-[var(--color-primary)]/40'
                  : 'border-[var(--color-border)] hover:border-[var(--color-primary)]/60'
              }`}
            >
              <div className="flex items-start justify-between gap-2">
                <div>
                  <h2 className="font-semibold text-[var(--color-text-primary)]">{wf.name}</h2>
                  <p className="text-xs text-[var(--color-text-secondary)]">
                    Trigger: {wf.triggerType} · v{wf.version}
                  </p>
                </div>
                {wf.isPublished ? (
                  <span className="rounded-full bg-[var(--color-success)]/15 px-2.5 py-0.5 text-xs font-medium text-[var(--color-success)]">
                    Published
                  </span>
                ) : (
                  <button
                    type="button"
                    onClick={(e) => {
                      e.stopPropagation();
                      publishMutation.mutate(wf.id);
                    }}
                    className="rounded-lg bg-[var(--color-primary)] px-3 py-1 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)]"
                  >
                    Publish
                  </button>
                )}
              </div>
              {wf.description && (
                <p className="text-xs text-[var(--color-text-secondary)]">{wf.description}</p>
              )}
              <div className="flex flex-wrap gap-1.5">
                {wf.steps.map((s) => (
                  <span
                    key={s.id ?? s.stepOrder}
                    className="rounded border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-2 py-0.5 text-[11px]"
                  >
                    {s.stepOrder}. {s.name} ({s.nodeType})
                  </span>
                ))}
              </div>
            </div>
          );
        })}
      </section>

      <WorkflowCanvasBuilder
        workflow={activeWorkflow}
        isSaving={saveMutation.isPending}
        onSave={async (payload, existingId) => {
          await saveMutation.mutateAsync({ payload, existingId });
        }}
        onPublish={async (id) => {
          await publishMutation.mutateAsync(id);
        }}
      />

      <section className="space-y-3">
        <h2 className="text-lg font-semibold">Recent Executions</h2>
        {(executionsQuery.data?.length ?? 0) === 0 ? (
          <StateView status="empty" title="No workflow executions recorded yet" />
        ) : (
          <div className="space-y-3">
            {executionsQuery.data!.map((ex) => (
              <div key={ex.id} className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4 text-xs space-y-2">
                <div className="flex items-center justify-between">
                  <span className="font-semibold text-[var(--color-text-primary)]">{ex.workflowName}</span>
                  <span className="text-[var(--color-primary)] font-medium">{ex.status}</span>
                </div>
                <div className="flex flex-wrap gap-2 text-[var(--color-text-secondary)]">
                  {ex.logs.map((l, idx) => (
                    <span key={idx} className="rounded bg-[var(--color-background-secondary)] px-2 py-0.5">
                      {l.stepName}: {l.outcome}
                    </span>
                  ))}
                </div>
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}

export function WorkflowsPage() {
  return (
    <RequirePermission permission="Workflow.Read">
      <WorkflowsContent />
    </RequirePermission>
  );
}
