import { Link } from 'react-router-dom';

export function NotFoundPage() {
  return (
    <div className="py-12 text-center">
      <h1 className="text-2xl font-bold text-slate-900 dark:text-slate-100">
        Page not found
      </h1>
      <Link
        to="/dashboard"
        className="mt-4 inline-block text-sm font-medium text-indigo-600 hover:underline dark:text-indigo-400"
      >
        Return to Dashboard
      </Link>
    </div>
  );
}
