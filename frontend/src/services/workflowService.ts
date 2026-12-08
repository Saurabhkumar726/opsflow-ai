import { apiClient } from './apiClient';

export interface WorkflowConditionDto {
  field: string;
  operator: string;
  value: string;
  targetStepOrder?: number | null;
}

export interface WorkflowActionDto {
  actionType: string;
  parametersJson: string;
}

export interface WorkflowStepDto {
  id?: string;
  stepOrder: number;
  name: string;
  nodeType: string;
  configJson?: string | null;
  nextStepOrder?: number | null;
  conditions?: WorkflowConditionDto[];
  actions?: WorkflowActionDto[];
}

export interface WorkflowDto {
  id: string;
  name: string;
  description?: string | null;
  triggerType: string;
  version: number;
  isPublished: boolean;
  isActive: boolean;
  definitionJson?: string | null;
  steps: WorkflowStepDto[];
}

export interface SaveWorkflowPayload {
  name: string;
  description?: string | null;
  triggerType: string;
  definitionJson?: string | null;
  steps: WorkflowStepDto[];
}

export interface WorkflowExecutionDto {
  id: string;
  workflowName: string;
  ticketId?: string | null;
  triggerType: string;
  status: string;
  startedAtUtc: string;
  logs: {
    stepName: string;
    nodeType: string;
    outcome: string;
    details?: string | null;
  }[];
}

export const workflowService = {
  async list() {
    const { data } = await apiClient.get<WorkflowDto[]>('/workflows');
    return data;
  },
  async create(payload: SaveWorkflowPayload) {
    const { data } = await apiClient.post<{ id: string; name: string }>('/workflows', payload);
    return data;
  },
  async update(id: string, payload: SaveWorkflowPayload) {
    const { data } = await apiClient.put<{ id: string; name: string }>(`/workflows/${id}`, payload);
    return data;
  },
  async publish(id: string) {
    const { data } = await apiClient.post(`/workflows/${id}/publish`);
    return data;
  },
  async getExecutions() {
    const { data } = await apiClient.get<WorkflowExecutionDto[]>('/workflows/executions');
    return data;
  },
};
