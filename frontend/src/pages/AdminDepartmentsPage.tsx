import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { RequirePermission } from '../components/common/RequirePermission';
import { StateView } from '../components/common/StateView';
import { organizationService } from '../services/organizationService';

function AdminDepartmentsContent() {
  const queryClient = useQueryClient();
  const [deptName, setDeptName] = useState('');
  const [deptCode, setDeptCode] = useState('');
  const [teamName, setTeamName] = useState('');
  const [teamDeptId, setTeamDeptId] = useState('');

  const deptsQuery = useQuery({ queryKey: ['departments'], queryFn: organizationService.getDepartments });
  const teamsQuery = useQuery({ queryKey: ['teams'], queryFn: organizationService.getTeams });

  const createDept = useMutation({
    mutationFn: organizationService.createDepartment,
    onSuccess: () => {
      setDeptName('');
      setDeptCode('');
      queryClient.invalidateQueries({ queryKey: ['departments'] });
    },
  });

  const createTeam = useMutation({
    mutationFn: organizationService.createTeam,
    onSuccess: () => {
      setTeamName('');
      queryClient.invalidateQueries({ queryKey: ['teams'] });
      queryClient.invalidateQueries({ queryKey: ['departments'] });
    },
  });

  function handleDeptSubmit(e: FormEvent) {
    e.preventDefault();
    createDept.mutate({ name: deptName, code: deptCode });
  }

  function handleTeamSubmit(e: FormEvent) {
    e.preventDefault();
    createTeam.mutate({ name: teamName, departmentId: teamDeptId || null });
  }

  if (deptsQuery.isLoading || teamsQuery.isLoading) return <StateView status="loading" />;
  if (deptsQuery.isError || teamsQuery.isError) {
    return <StateView status="error" title="Failed to load departments and teams" />;
  }

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">Departments &amp; Teams</h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Organize service desk queues and engineering teams by department.
        </p>
      </div>

      <section className="space-y-4">
        <h2 className="text-lg font-semibold">Departments</h2>
        <form onSubmit={handleDeptSubmit} className="flex flex-wrap gap-3">
          <input
            type="text"
            required
            placeholder="Department name"
            value={deptName}
            onChange={(e) => setDeptName(e.target.value)}
            className="rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-sm"
          />
          <input
            type="text"
            required
            placeholder="Code (e.g. FIN)"
            value={deptCode}
            onChange={(e) => setDeptCode(e.target.value)}
            className="rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-sm"
          />
          <button type="submit" className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]">
            Add Department
          </button>
        </form>
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {(deptsQuery.data ?? []).map((d) => (
            <div key={d.id} className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
              <div className="text-xs font-semibold text-[var(--color-primary)]">{d.code}</div>
              <div className="mt-1 font-medium">{d.name}</div>
              <div className="mt-1 text-xs text-[var(--color-text-muted)]">{d.teamCount} team(s)</div>
            </div>
          ))}
        </div>
      </section>

      <section className="space-y-4">
        <h2 className="text-lg font-semibold">Teams</h2>
        <form onSubmit={handleTeamSubmit} className="flex flex-wrap gap-3">
          <input
            type="text"
            required
            placeholder="Team name"
            value={teamName}
            onChange={(e) => setTeamName(e.target.value)}
            className="rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-sm"
          />
          <select
            value={teamDeptId}
            onChange={(e) => setTeamDeptId(e.target.value)}
            className="rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-3 py-2 text-sm"
          >
            <option value="">No department</option>
            {(deptsQuery.data ?? []).map((d) => (
              <option key={d.id} value={d.id}>
                {d.name}
              </option>
            ))}
          </select>
          <button type="submit" className="rounded-lg bg-[var(--color-primary)] px-4 py-2 text-sm font-medium text-white hover:bg-[var(--color-primary-hover)]">
            Add Team
          </button>
        </form>
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {(teamsQuery.data ?? []).map((t) => (
            <div key={t.id} className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4">
              <div className="font-medium">{t.name}</div>
              <div className="mt-1 text-xs text-[var(--color-text-secondary)]">
                {t.departmentName ?? 'Unassigned'} · {t.memberCount} member(s)
              </div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}

export function AdminDepartmentsPage() {
  return (
    <RequirePermission permission="User.Read">
      <AdminDepartmentsContent />
    </RequirePermission>
  );
}
