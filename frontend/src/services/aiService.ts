import { apiClient } from './apiClient';

export interface TicketTriageDto {
  suggestedCategory: string;
  suggestedPriority: string;
  suggestedTeam: string;
  reasoning: string;
  confidence: number;
  provider: string;
}

export interface TicketSummaryDto {
  summary: string;
  keyPoints: string[];
  nextRecommendedAction: string;
  provider: string;
}

export interface SuggestedReplyDto {
  draftReply: string;
  tone: string;
  provider: string;
}

export interface RagCitationDto {
  sourceId: string;
  sourceType: string;
  sourceTitle: string;
  snippet: string;
  score: number;
}

export interface RagAnswerDto {
  answer: string;
  citations: RagCitationDto[];
  provider: string;
}

export interface AgentToolCallDto {
  toolName: string;
  argumentsJson: string;
  resultSummary: string;
  succeeded: boolean;
}

export interface AgentRunDto {
  answer: string;
  toolCalls: AgentToolCallDto[];
  iterations: number;
  provider: string;
}

export const aiService = {
  async triageTicket(ticketId: string) {
    const { data } = await apiClient.post<TicketTriageDto>(`/ai/tickets/${ticketId}/triage`);
    return data;
  },
  async summarizeTicket(ticketId: string) {
    const { data } = await apiClient.post<TicketSummaryDto>(`/ai/tickets/${ticketId}/summarize`);
    return data;
  },
  async suggestReply(ticketId: string, tone = 'Professional') {
    const { data } = await apiClient.post<SuggestedReplyDto>(
      `/ai/tickets/${ticketId}/suggest-reply`,
      { tone },
    );
    return data;
  },
  async askKnowledge(question: string, topK = 4) {
    const { data } = await apiClient.post<RagAnswerDto>('/ai/rag/ask', { question, topK });
    return data;
  },
  async reindexKnowledge() {
    const { data } = await apiClient.post('/ai/rag/reindex');
    return data;
  },
  async runAgent(goal: string, ticketId?: string) {
    const { data } = await apiClient.post<AgentRunDto>('/ai/agent/run', { goal, ticketId });
    return data;
  },
};
