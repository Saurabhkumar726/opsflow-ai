import type { AuthUser } from '../store/useAuthStore';

export function hasPermission(user: AuthUser | null, permission: string): boolean {
  if (!user) return false;
  if (user.roles.includes('Super Admin')) return true;
  return user.permissions.includes(permission);
}

export function hasRole(user: AuthUser | null, role: string): boolean {
  if (!user) return false;
  return user.roles.includes(role);
}
