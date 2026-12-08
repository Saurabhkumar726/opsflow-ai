import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { Sparkles } from 'lucide-react';
import { aiService, type SuggestedReplyDto, type TicketSummaryDto, type TicketTriageDto } from '../../services/aiService';

interface TicketAiAssistantPanelProps {
  ticketId: string;
  onInsertReply: (draft: string) => void;
}

export function TicketAiAssistantPanel({ ticketId, onInsertReply }: TicketAiAssistantPanelProps) {
  const [triage, setTriage] = useState<TicketTriageDto | null>(null);
  const [summary, setSummary] = useState<TicketSummaryDto | null>(null);
  const [reply, setReply] = useState<SuggestedReplyDto | null>(null);

  const triageMutation = useMutation({
    mutationFn: () => aiService.triageTicket(ticketId),
    onSuccess: (data) => setTriage(data),
  });

  const summaryMutation = useMutation({
    mutationFn: () => aiService.summarizeTicket(ticketId),
    onSuccess: (data) => setSummary(data),
  });

  const replyMutation = useMutation({
    mutationFn: () => aiService.suggestReply(ticketId, 'Professional'),
    onSuccess: (data) => setReply(data),
  });

  return (
    <section className="space-y-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5">
      <div className="flex items-center gap-2">
        <Sparkles className="h-4 w-4 text-[var(--color-primary)]" />
        <h2 className="text-base font-semibold text-[var(--color-text-primary)]">
          AI Ticket Intelligence
        </h2>
      </div>

      <div className="flex flex-wrap gap-2">
        <button
          type="button"
          disabled={triageMutation.isPending}
          onClick={() => triageMutation.mutate()}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-1.5 text-xs font-medium hover:border-[var(--color-primary)]"
        >
          {triageMutation.isPending ? 'Triaging...' : 'AI Triage'}
        </button>
        <button
          type="button"
          disabled={summaryMutation.isPending}
          onClick={() => summaryMutation.mutate()}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-1.5 text-xs font-medium hover:border-[var(--color-primary)]"
        >
          {summaryMutation.isPending ? 'Summarizing...' : 'Summarize'}
        </button>
        <button
          type="button"
          disabled={replyMutation.isPending}
          onClick={() => replyMutation.mutate()}
          className="rounded-lg bg-[var(--color-primary)] px-3 py-1.5 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)]"
        >
          {replyMutation.isPending ? 'Drafting...' : 'Draft Reply'}
        </button>
      </div>

      {triage && (
        <div className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-3 text-xs space-y-1">
          <p className="font-semibold text-[var(--color-text-primary)]">
            {triage.suggestedCategory} · {triage.suggestedPriority} → {triage.suggestedTeam}
          </p>
          <p className="text-[var(--color-text-secondary)]">{triage.reasoning}</p>
        </div>
      )}

      {summary && (
        <div className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-3 text-xs space-y-1.5">
          <p className="font-semibold text-[var(--color-text-primary)]">Summary</p>
          <p className="text-[var(--color-text-secondary)]">{summary.summary}</p>
          <p className="text-[11px] font-medium text-[var(--color-primary)]">
            Next: {summary.nextRecommendedAction}
          </p>
        </div>
      )}

      {reply && (
        <div className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-3 text-xs space-y-2">
          <p className="text-[var(--color-text-primary)]">{reply.draftReply}</p>
          <button
            type="button"
            onClick={() => onInsertReply(reply.draftReply)}
            className="text-[11px] font-semibold text-[var(--color-primary)] hover:underline"
          >
            Insert into comment box
          </button>
        </div>
      )}
    </section>
  );
}
