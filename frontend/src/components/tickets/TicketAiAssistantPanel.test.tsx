import '@testing-library/jest-dom/vitest';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { TicketAiAssistantPanel } from './TicketAiAssistantPanel';

vi.mock('../../services/aiService', () => ({
  aiService: {
    triageTicket: vi.fn().mockResolvedValue({
      suggestedCategory: 'Network',
      suggestedPriority: 'High',
      suggestedTeam: 'Platform Engineering',
      reasoning: 'VPN keyword match',
      confidence: 0.9,
      provider: 'Test',
    }),
    summarizeTicket: vi.fn().mockResolvedValue({
      summary: 'VPN outage affecting remote users.',
      keyPoints: ['Gateway timeout'],
      nextRecommendedAction: 'Restart VPN concentrator',
      provider: 'Test',
    }),
    suggestReply: vi.fn().mockResolvedValue({
      draftReply: 'We are investigating your VPN issue.',
      tone: 'Professional',
      provider: 'Test',
    }),
  },
}));

describe('TicketAiAssistantPanel', () => {
  it('runs triage, summarize, and inserts suggested reply', async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    const onInsertReply = vi.fn();

    render(
      <QueryClientProvider client={qc}>
        <TicketAiAssistantPanel ticketId="t-1" onInsertReply={onInsertReply} />
      </QueryClientProvider>,
    );

    fireEvent.click(screen.getByRole('button', { name: 'AI Triage' }));
    await waitFor(() => expect(screen.getByText(/Platform Engineering/)).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Summarize' }));
    await waitFor(() => expect(screen.getByText('VPN outage affecting remote users.')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Draft Reply' }));
    await waitFor(() => expect(screen.getByText('We are investigating your VPN issue.')).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: 'Insert into comment box' }));
    expect(onInsertReply).toHaveBeenCalledWith('We are investigating your VPN issue.');
  });
});
