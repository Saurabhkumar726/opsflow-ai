import { useState, type FormEvent } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { StateView } from '../components/common/StateView';
import { organizationService } from '../services/organizationService';

export function ProfilePage() {
  const queryClient = useQueryClient();
  const [fullName, setFullName] = useState('');
  const [saved, setSaved] = useState(false);

  const profileQuery = useQuery({
    queryKey: ['profile'],
    queryFn: async () => {
      const data = await organizationService.getProfile();
      setFullName(data.fullName);
      return data;
    },
  });

  const updateMutation = useMutation({
    mutationFn: (name: string) => organizationService.updateProfile(name),
    onSuccess: () => {
      setSaved(true);
      queryClient.invalidateQueries({ queryKey: ['profile'] });
    },
  });

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSaved(false);
    updateMutation.mutate(fullName);
  }

  if (profileQuery.isLoading) {
    return <StateView status="loading" />;
  }

  if (profileQuery.isError || !profileQuery.data) {
    return (
      <StateView
        status="error"
        title="Unable to load profile"
        message="Sign in to view and update your workspace profile."
        onRetry={() => profileQuery.refetch()}
      />
    );
  }

  return (
    <div className="max-w-xl space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">My Profile</h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Manage your account display name and inspect assigned roles.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="space-y-4 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-6">
        <div>
          <label className="block text-xs font-medium text-[var(--color-text-secondary)]">Email</label>
          <input
            type="text"
            disabled
            value={profileQuery.data.email}
            className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm opacity-75"
          />
        </div>
        <div>
          <label htmlFor="profile-name" className="block text-xs font-medium text-[var(--color-text-secondary)]">Full Name</label>
          <input
            id="profile-name"
            type="text"
            required
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
          />
        </div>
        <div className="flex flex-wrap gap-2">
          {profileQuery.data.roles.map((r) => (
            <span key={r} className="rounded-full border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-2.5 py-0.5 text-xs font-medium text-[var(--color-primary)]">
              {r}
            </span>
          ))}
        </div>

        {saved && (
          <p className="text-xs font-medium text-[var(--color-success)]">Profile updated.</p>
        )}

        <button
          type="submit"
          disabled={updateMutation.isPending}
          className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]"
        >
          {updateMutation.isPending ? 'Saving...' : 'Save Changes'}
        </button>
      </form>
    </div>
  );
}
