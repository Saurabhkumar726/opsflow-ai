import { apiClient } from './apiClient';

export interface OrganizationDto {
  id: string;
  name: string;
  slug: string;
  timeZone: string;
  currency: string;
  language: string;
  isActive: boolean;
}

export interface DepartmentDto {
  id: string;
  name: string;
  code: string;
  description?: string | null;
  teamCount: number;
}

export interface TeamDto {
  id: string;
  name: string;
  description?: string | null;
  departmentId?: string | null;
  departmentName?: string | null;
  memberCount: number;
}

export interface UserSummaryDto {
  id: string;
  organizationId: string;
  email: string;
  fullName: string;
  isActive: boolean;
  isEmailVerified: boolean;
  roles: string[];
}

export interface RoleDto {
  id: string;
  name: string;
  description?: string | null;
  isSystemRole: boolean;
  permissions: string[];
}

export const organizationService = {
  async getOrganization() {
    const { data } = await apiClient.get<OrganizationDto>('/organization');
    return data;
  },
  async updateOrganization(payload: { name: string; timeZone: string; currency: string; language: string }) {
    const { data } = await apiClient.put<OrganizationDto>('/organization', payload);
    return data;
  },
  async getDepartments() {
    const { data } = await apiClient.get<DepartmentDto[]>('/departments');
    return data;
  },
  async createDepartment(payload: { name: string; code: string; description?: string }) {
    const { data } = await apiClient.post('/departments', payload);
    return data;
  },
  async getTeams() {
    const { data } = await apiClient.get<TeamDto[]>('/teams');
    return data;
  },
  async createTeam(payload: { departmentId?: string | null; name: string; description?: string }) {
    const { data } = await apiClient.post('/teams', payload);
    return data;
  },
  async getUsers() {
    const { data } = await apiClient.get<UserSummaryDto[]>('/users');
    return data;
  },
  async getRoles() {
    const { data } = await apiClient.get<RoleDto[]>('/roles');
    return data;
  },
  async inviteUser(payload: { fullName: string; email: string; roleId: string; temporaryPassword: string }) {
    const { data } = await apiClient.post('/users/invite', payload);
    return data;
  },
  async updateUserStatus(userId: string, isActive: boolean) {
    const { data } = await apiClient.patch(`/users/${userId}/status`, { isActive });
    return data;
  },
  async getProfile() {
    const { data } = await apiClient.get<{ id: string; email: string; fullName: string; roles: string[] }>('/profile');
    return data;
  },
  async updateProfile(fullName: string) {
    const { data } = await apiClient.put<{ id: string; email: string; fullName: string }>('/profile', { fullName });
    return data;
  },
};
