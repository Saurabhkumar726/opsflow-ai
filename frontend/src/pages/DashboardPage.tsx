import { useState, type FormEvent } from 'react';
import { useMutation } from '@tanstack/react-query';
import { Bot, CheckCircle2, XCircle } from 'lucide-react';
import { StateView } from '../components/common/StateView';
import { aiService, type AgentRunDto } from '../services/aiService';
import { useAuthStore } from '../store/useAuthStore';
import { hasPermission } from '../utils/permissions';

export function DashboardPage() {
  const user = useAuthStore((s) => s.user);
  const canUseAi = hasPermission(user, 'AI.Use');
  const [goal, setGoal] = useState('');
  const [agentResult, setAgentResult] = useState<AgentRunDto | null>(null);

  const agentMutation = useMutation({
    mutationFn: (text: string) => aiService.runAgent(text),
    onSuccess: (data) => setAgentResult(data),
  });

  const handleRun = (e: FormEvent) => {
    e.preventDefault();
    if (!goal.trim()) return;
    agentMutation.mutate(goal.trim());
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
          Dashboard
        </h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Operations overview and AI Agent Copilot for multi-step service desk automation.
        </p>
      </div>

      {canUseAi ? (
        <section className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 space-y-4">
          <div className="flex items-center gap-2">
            <Bot className="h-5 w-5 text-[var(--color-primary)]" />
            <h2 className="text-base font-semibold text-[var(--color-text-primary)]">
              OpsFlow AI Agent Copilot
            </h2>
          </div>

          <form onSubmit={handleRun} className="flex flex-col gap-2 sm:flex-row">
            <input
              type="text"
              value={goal}
              onChange={(e) => setGoal(e.target.value)}
              placeholder="e.g., Check pending approvals and search VPN troubleshooting guide"
              className="flex-1 rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-2 text-sm text-[var(--color-text-primary)]"
            />
            <button
              type="submit"
              disabled={agentMutation.isPending}
              className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)] disabled:opacity-50"
            >
              {agentMutation.isPending ? 'Running...' : 'Run Agent'}
            </button>
          </form>

          {agentResult && (
            <div className="space-y-3 rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-4 text-xs">
              <p className="whitespace-pre-wrap text-[var(--color-text-primary)]">
                {agentResult.answer}
              </p>
              {agentResult.toolCalls.length > 0 && (
                <div className="space-y-1.5 border-t border-[var(--color-border)] pt-2">
                  <p className="font-semibold text-[var(--color-text-secondary)]">
                    Tool Calls ({agentResult.iterations})
                  </p>
                  {agentResult.toolCalls.map((tc, idx) => (
                    <div key={idx} className="flex items-start gap-2">
                      {tc.succeeded ? (
                        <CheckCircle2 className="mt-0.5 h-3.5 w-3.5 shrink-0 text-emerald-500" />
                      ) : (
                        <XCircle className="mt-0.5 h-3.5 w-3.5 shrink-0 text-rose-500" />
                      )}
                      <div>
                        <span className="font-mono font-semibold">{tc.toolName}</span>:{' '}
                        <span className="text-[var(--color-text-secondary)]">{tc.resultSummary}</span>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
        </section>
      ) : (
        <StateView
          status="empty"
          title="Welcome to OpsFlow AI"
          message="Use the sidebar to browse the Service Catalog, Tickets, and Knowledge Base."
        />
      )}
    </div>
  );
}
