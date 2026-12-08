import { useState, type ChangeEvent, type FormEvent } from 'react';
import { useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { StateView } from '../components/common/StateView';
import { TicketAiAssistantPanel } from '../components/tickets/TicketAiAssistantPanel';
import { ticketService } from '../services/ticketService';
import { useAuthStore } from '../store/useAuthStore';
import { hasPermission } from '../utils/permissions';

const nextStatuses = ['In Progress', 'Pending', 'Resolved', 'Closed', 'Reopened'];

export function TicketDetailPage() {
  const { id = '' } = useParams();
  const queryClient = useQueryClient();
  const user = useAuthStore((s) => s.user);
  const canInternal = hasPermission(user, 'Ticket.Update');
  const canUseAi = hasPermission(user, 'AI.Use');

  const [commentBody, setCommentBody] = useState('');
  const [isInternal, setIsInternal] = useState(false);

  const detailQuery = useQuery({
    queryKey: ['ticket', id],
    queryFn: () => ticketService.getById(id),
    enabled: Boolean(id),
  });

  const commentsQuery = useQuery({
    queryKey: ['ticket-comments', id],
    queryFn: () => ticketService.getComments(id),
    enabled: Boolean(id),
  });

  const attachmentsQuery = useQuery({
    queryKey: ['ticket-attachments', id],
    queryFn: () => ticketService.getAttachments(id),
    enabled: Boolean(id),
  });

  const historyQuery = useQuery({
    queryKey: ['ticket-history', id],
    queryFn: () => ticketService.getHistory(id),
    enabled: Boolean(id),
  });

  const statusMutation = useMutation({
    mutationFn: (status: string) => ticketService.updateStatus(id, status),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['ticket', id] });
      queryClient.invalidateQueries({ queryKey: ['ticket-history', id] });
      queryClient.invalidateQueries({ queryKey: ['tickets'] });
    },
  });

  const commentMutation = useMutation({
    mutationFn: () => ticketService.addComment(id, commentBody, isInternal),
    onSuccess: () => {
      setCommentBody('');
      setIsInternal(false);
      queryClient.invalidateQueries({ queryKey: ['ticket-comments', id] });
      queryClient.invalidateQueries({ queryKey: ['ticket-history', id] });
    },
  });

  const uploadMutation = useMutation({
    mutationFn: (file: File) => ticketService.uploadAttachment(id, file),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['ticket-attachments', id] });
      queryClient.invalidateQueries({ queryKey: ['ticket-history', id] });
    },
  });

  function handleCommentSubmit(e: FormEvent) {
    e.preventDefault();
    if (!commentBody.trim()) return;
    commentMutation.mutate();
  }

  function handleFileChange(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (file) {
      uploadMutation.mutate(file);
      e.target.value = '';
    }
  }

  if (detailQuery.isLoading) return <StateView status="loading" />;
  if (detailQuery.isError || !detailQuery.data) {
    return <StateView status="error" title="Ticket not found" onRetry={() => detailQuery.refetch()} />;
  }

  const t = detailQuery.data;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <span className="font-mono text-xs font-semibold text-[var(--color-primary)]">
            {t.ticketNumber} · {t.type}
          </span>
          <h1 className="mt-1 text-2xl font-bold text-[var(--color-text-primary)]">
            {t.title}
          </h1>
        </div>
        <div className="flex flex-wrap gap-2">
          {nextStatuses.map((s) => (
            <button
              key={s}
              type="button"
              disabled={statusMutation.isPending || t.status === s}
              onClick={() => statusMutation.mutate(s)}
              className="rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-1.5 text-xs font-medium hover:border-[var(--color-primary)] disabled:opacity-50"
            >
              Mark {s}
            </button>
          ))}
        </div>
      </div>

      <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-6 space-y-4">
        <div className="flex flex-wrap gap-4 text-xs text-[var(--color-text-secondary)]">
          <span>Status: <strong className="text-[var(--color-text-primary)]">{t.status}</strong></span>
          <span>Priority: <strong className="text-[var(--color-accent)]">{t.priority}</strong></span>
          <span>Category: <strong className="text-[var(--color-text-primary)]">{t.category}</strong></span>
          <span>Requester: <strong className="text-[var(--color-text-primary)]">{t.requesterName}</strong></span>
        </div>
        <p className="whitespace-pre-wrap text-sm text-[var(--color-text-primary)]">
          {t.description}
        </p>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <section className="space-y-4 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5 lg:col-span-2">
          <h2 className="text-base font-semibold">Comments</h2>
          <div className="space-y-3">
            {(commentsQuery.data ?? []).map((c) => (
              <div key={c.id} className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-3 text-sm">
                <div className="flex items-center justify-between text-xs text-[var(--color-text-secondary)]">
                  <span className="font-medium text-[var(--color-text-primary)]">{c.authorName}</span>
                  <span>{c.isInternal ? 'Internal Note' : 'Public'}</span>
                </div>
                <p className="mt-1 whitespace-pre-wrap">{c.body}</p>
              </div>
            ))}
          </div>

          <form onSubmit={handleCommentSubmit} className="space-y-3">
            <textarea
              rows={3}
              required
              placeholder="Write a comment..."
              value={commentBody}
              onChange={(e) => setCommentBody(e.target.value)}
              className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
            />
            <div className="flex items-center justify-between">
              {canInternal ? (
                <label className="flex items-center gap-2 text-xs text-[var(--color-text-secondary)]">
                  <input
                    type="checkbox"
                    checked={isInternal}
                    onChange={(e) => setIsInternal(e.target.checked)}
                    className="accent-[var(--color-primary)]"
                  />
                  Internal note
                </label>
              ) : <span />}
              <button
                type="submit"
                disabled={commentMutation.isPending}
                className="rounded-lg bg-[var(--color-primary)] px-4 py-1.5 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]"
              >
                {commentMutation.isPending ? 'Posting...' : 'Post Comment'}
              </button>
            </div>
          </form>
        </section>

        <div className="space-y-6">
          {canUseAi && (
            <TicketAiAssistantPanel
              ticketId={id}
              onInsertReply={(draft) => setCommentBody(draft)}
            />
          )}
          <section className="space-y-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5">
            <h2 className="text-base font-semibold">Attachments</h2>
            <input
              type="file"
              onChange={handleFileChange}
              className="block w-full text-xs text-[var(--color-text-secondary)]"
            />
            <ul className="space-y-2 text-xs">
              {(attachmentsQuery.data ?? []).map((a) => (
                <li key={a.id} className="flex items-center justify-between rounded border border-[var(--color-border)] px-2.5 py-1.5">
                  <span className="truncate font-medium">{a.fileName}</span>
                  <span className="text-[var(--color-text-muted)]">{Math.ceil(a.sizeBytes / 1024)} KB</span>
                </li>
              ))}
            </ul>
          </section>

          <section className="space-y-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5">
            <h2 className="text-base font-semibold">Activity Timeline</h2>
            <ul className="space-y-2 text-xs">
              {(historyQuery.data ?? []).map((h) => (
                <li key={h.id} className="border-l-2 border-[var(--color-primary)] pl-3">
                  <div className="font-medium text-[var(--color-text-primary)]">{h.eventType}</div>
                  <div className="text-[var(--color-text-secondary)]">
                    {h.actorName} {h.newValue ? `→ ${h.newValue}` : ''}
                  </div>
                </li>
              ))}
            </ul>
          </section>
        </div>
      </div>
    </div>
  );
}
