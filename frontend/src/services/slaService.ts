import { apiClient } from './apiClient';

export interface SlaPolicyDto {
  id: string;
  name: string;
  priority: string;
  responseTargetMinutes: number;
  resolutionTargetMinutes: number;
  businessHoursOnly: boolean;
  escalationRules: {
    thresholdPercent: number;
    actionType: string;
    notifyRoleName: string;
  }[];
}

export const slaService = {
  async getPolicies() {
    const { data } = await apiClient.get<SlaPolicyDto[]>('/sla/policies');
    return data;
  },
  async evaluate() {
    const { data } = await apiClient.post<{
      evaluatedCount: number;
      warningsTriggered: number;
      escalatedCount: number;
      breachedCount: number;
    }>('/sla/evaluate');
    return data;
  },
};
