import type { ReactNode } from 'react';
import { useAuthStore } from '../../store/useAuthStore';
import { hasPermission } from '../../utils/permissions';
import { StateView } from './StateView';

interface RequirePermissionProps {
  permission: string;
  children: ReactNode;
}

export function RequirePermission({ permission, children }: RequirePermissionProps) {
  const user = useAuthStore((s) => s.user);

  if (!hasPermission(user, permission)) {
    return (
      <StateView
        status="forbidden"
        title="Permission required"
        message={`You need the "${permission}" permission to view this section.`}
      />
    );
  }

  return <>{children}</>;
}
