import { StateView } from '../components/common/StateView';

export function DashboardPage() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100">
          Dashboard
        </h1>
        <p className="text-sm text-slate-600 dark:text-slate-400">
          Phase 02 foundation shell ready for service desk and workflow modules.
        </p>
      </div>

      <StateView
        status="empty"
        title="No active tickets yet"
        message="Database and domain modules will be connected starting in Phase 03."
      />
    </div>
  );
}
