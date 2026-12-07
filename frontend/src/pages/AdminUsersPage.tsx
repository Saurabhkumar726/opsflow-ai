import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { organizationService } from '../services/organizationService';

function AdminUsersContent() {
  const queryClient = useQueryClient();
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [roleId, setRoleId] = useState('');
  const [temporaryPassword, setTemporaryPassword] = useState('');

  const usersQuery = useQuery({
    queryKey: ['admin-users'],
    queryFn: organizationService.getUsers,
  });

  const rolesQuery = useQuery({
    queryKey: ['admin-roles'],
    queryFn: organizationService.getRoles,
  });

  const inviteMutation = useMutation({
    mutationFn: organizationService.inviteUser,
    onSuccess: () => {
      setFullName('');
      setEmail('');
      setTemporaryPassword('');
      queryClient.invalidateQueries({ queryKey: ['admin-users'] });
    },
  });

  const toggleMutation = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      organizationService.updateUserStatus(id, isActive),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['admin-users'] }),
  });

  function handleInvite(e: FormEvent) {
    e.preventDefault();
    if (!roleId) return;
    inviteMutation.mutate({ fullName, email, roleId, temporaryPassword });
  }

  if (usersQuery.isLoading) return <StateView status="loading" />;
  if (usersQuery.isError) {
    return (
      <StateView
        status="error"
        title="Failed to load users"
        onRetry={() => usersQuery.refetch()}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">Users &amp; Invitations</h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Invite organization members and manage account access.
        </p>
      </div>

      <form onSubmit={handleInvite} className="grid gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4 sm:grid-cols-2 lg:grid-cols-5">
        <input
          type="text"
          required
          placeholder="Full name"
          value={fullName}
          onChange={(e) => setFullName(e.target.value)}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
        />
        <input
          type="email"
          required
          placeholder="Email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
        />
        <select
          required
          value={roleId}
          onChange={(e) => setRoleId(e.target.value)}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
        >
          <option value="">Select role...</option>
          {(rolesQuery.data ?? [])
            .filter((r) => r.name !== 'Super Admin')
            .map((r) => (
              <option key={r.id} value={r.id}>
                {r.name}
              </option>
            ))}
        </select>
        <input
          type="password"
          required
          placeholder="Temporary password"
          value={temporaryPassword}
          onChange={(e) => setTemporaryPassword(e.target.value)}
          className="rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
        />
        <button
          type="submit"
          disabled={inviteMutation.isPending}
          className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]"
        >
          {inviteMutation.isPending ? 'Inviting...' : 'Invite User'}
        </button>
      </form>

      <div className="overflow-x-auto rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)]">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-[var(--color-border)] bg-[var(--color-background-secondary)] text-xs uppercase text-[var(--color-text-secondary)]">
            <tr>
              <th className="px-4 py-3">Name</th>
              <th className="px-4 py-3">Email</th>
              <th className="px-4 py-3">Roles</th>
              <th className="px-4 py-3">Status</th>
              <th className="px-4 py-3 text-right">Action</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-[var(--color-border)]">
            {(usersQuery.data ?? []).map((u) => (
              <tr key={u.id}>
                <td className="px-4 py-3 font-medium">{u.fullName}</td>
                <td className="px-4 py-3 text-[var(--color-text-secondary)]">{u.email}</td>
                <td className="px-4 py-3">{u.roles.join(', ') || '—'}</td>
                <td className="px-4 py-3">
                  <span className={u.isActive ? 'text-[var(--color-success)]' : 'text-[var(--color-danger)]'}>
                    {u.isActive ? 'Active' : 'Disabled'}
                  </span>
                </td>
                <td className="px-4 py-3 text-right">
                  <button
                    type="button"
                    onClick={() => toggleMutation.mutate({ id: u.id, isActive: !u.isActive })}
                    className="rounded border border-[var(--color-border)] px-2.5 py-1 text-xs hover:border-[var(--color-primary)]"
                  >
                    {u.isActive ? 'Disable' : 'Enable'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function AdminUsersPage() {
  return (
    <RequirePermission permission="User.Read">
      <AdminUsersContent />
    </RequirePermission>
  );
}
