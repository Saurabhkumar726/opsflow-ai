import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { organizationService } from '../services/organizationService';

function AdminSettingsContent() {
  const queryClient = useQueryClient();
  const [name, setName] = useState('');
  const [timeZone, setTimeZone] = useState('UTC');
  const [currency, setCurrency] = useState('USD');
  const [language, setLanguage] = useState('en-US');
  const [saved, setSaved] = useState(false);

  const orgQuery = useQuery({
    queryKey: ['organization-settings'],
    queryFn: async () => {
      const data = await organizationService.getOrganization();
      setName(data.name);
      setTimeZone(data.timeZone);
      setCurrency(data.currency);
      setLanguage(data.language);
      return data;
    },
  });

  const updateMutation = useMutation({
    mutationFn: organizationService.updateOrganization,
    onSuccess: () => {
      setSaved(true);
      queryClient.invalidateQueries({ queryKey: ['organization-settings'] });
    },
  });

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSaved(false);
    updateMutation.mutate({ name, timeZone, currency, language });
  }

  if (orgQuery.isLoading) return <StateView status="loading" />;
  if (orgQuery.isError) return <StateView status="error" title="Failed to load organization settings" />;

  return (
    <div className="max-w-xl space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">Organization Settings</h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Configure tenant localization, currency, and display name.
        </p>
      </div>

      <form onSubmit={handleSubmit} className="space-y-4 rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-6">
        <div>
          <label className="block text-xs font-medium text-[var(--color-text-secondary)]">Organization Name</label>
          <input
            type="text"
            required
            value={name}
            onChange={(e) => setName(e.target.value)}
            className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
          />
        </div>
        <div className="grid gap-4 sm:grid-cols-3">
          <div>
            <label className="block text-xs font-medium text-[var(--color-text-secondary)]">Time Zone</label>
            <input
              type="text"
              required
              value={timeZone}
              onChange={(e) => setTimeZone(e.target.value)}
              className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--color-text-secondary)]">Currency</label>
            <input
              type="text"
              required
              value={currency}
              onChange={(e) => setCurrency(e.target.value)}
              className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--color-text-secondary)]">Language</label>
            <input
              type="text"
              required
              value={language}
              onChange={(e) => setLanguage(e.target.value)}
              className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm"
            />
          </div>
        </div>
        {saved && <p className="text-xs font-medium text-[var(--color-success)]">Settings saved.</p>}
        <button type="submit" className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]">
          Save Settings
        </button>
      </form>
    </div>
  );
}

export function AdminSettingsPage() {
  return (
    <RequirePermission permission="User.Update">
      <AdminSettingsContent />
    </RequirePermission>
  );
}
