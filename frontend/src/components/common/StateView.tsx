import type { ReactNode } from 'react';
import { AlertTriangle, Inbox, ShieldAlert } from 'lucide-react';

export type ViewStatus = 'loading' | 'empty' | 'error' | 'forbidden' | 'ready';

interface StateViewProps {
  status: ViewStatus;
  title?: string;
  message?: string;
  onRetry?: () => void;
  children?: ReactNode;
}

export function StateView({
  status,
  title,
  message,
  onRetry,
  children,
}: StateViewProps) {
  if (status === 'ready') {
    return <>{children}</>;
  }

  if (status === 'loading') {
    return (
      <div
        role="status"
        aria-label="Loading content"
        className="space-y-3 rounded-xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900"
      >
        <div className="h-5 w-1/3 animate-pulse rounded bg-slate-200 dark:bg-slate-800" />
        <div className="h-4 w-2/3 animate-pulse rounded bg-slate-200 dark:bg-slate-800" />
        <div className="h-24 w-full animate-pulse rounded bg-slate-100 dark:bg-slate-800/70" />
      </div>
    );
  }

  const icon =
    status === 'error' ? (
      <AlertTriangle className="h-6 w-6 text-rose-500" />
    ) : status === 'forbidden' ? (
      <ShieldAlert className="h-6 w-6 text-amber-500" />
    ) : (
      <Inbox className="h-6 w-6 text-slate-400" />
    );

  const defaultTitle =
    status === 'error'
      ? 'Something went wrong'
      : status === 'forbidden'
        ? 'Access denied'
        : 'Nothing here yet';

  return (
    <div className="flex flex-col items-center justify-center rounded-xl border border-slate-200 bg-white p-8 text-center dark:border-slate-800 dark:bg-slate-900">
      <div className="mb-3 rounded-full bg-slate-100 p-3 dark:bg-slate-800">
        {icon}
      </div>
      <h2 className="text-base font-semibold text-slate-900 dark:text-slate-100">
        {title ?? defaultTitle}
      </h2>
      {message && (
        <p className="mt-1 max-w-md text-sm text-slate-600 dark:text-slate-400">
          {message}
        </p>
      )}
      {status === 'error' && onRetry && (
        <button
          type="button"
          onClick={onRetry}
          className="mt-4 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
        >
          Retry
        </button>
      )}
    </div>
  );
}
