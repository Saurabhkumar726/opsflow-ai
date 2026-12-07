import { create } from 'zustand';

export interface AuthUser {
  id: string;
  organizationId: string;
  email: string;
  fullName: string;
  isEmailVerified: boolean;
  roles: string[];
  permissions: string[];
}

interface AuthState {
  accessToken: string | null;
  refreshToken: string | null;
  user: AuthUser | null;
  setSession: (accessToken: string, refreshToken: string, user: AuthUser) => void;
  clearSession: () => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  accessToken: null,
  refreshToken: null,
  user: null,
  setSession: (accessToken, refreshToken, user) =>
    set({ accessToken, refreshToken, user }),
  clearSession: () =>
    set({ accessToken: null, refreshToken: null, user: null }),
}));
