import { apiClient } from './apiClient';
import type { AuthUser } from '../store/useAuthStore';

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: AuthUser;
}

export const authService = {
  async login(payload: { organizationSlug: string; email: string; password: string }) {
    const { data } = await apiClient.post<AuthResponse>('/auth/login', payload);
    return data;
  },
  async register(payload: { organizationSlug: string; fullName: string; email: string; password: string }) {
    const { data } = await apiClient.post<AuthResponse>('/auth/register', payload);
    return data;
  },
  async forgotPassword(payload: { organizationSlug: string; email: string }) {
    const { data } = await apiClient.post<{ message: string }>('/auth/forgot-password', payload);
    return data;
  },
  async resetPassword(payload: { organizationSlug: string; email: string; token: string; newPassword: string }) {
    const { data } = await apiClient.post<{ message: string }>('/auth/reset-password', payload);
    return data;
  },
  async logout(refreshToken: string) {
    const { data } = await apiClient.post<{ message: string }>('/auth/logout', { refreshToken });
    return data;
  },
};
