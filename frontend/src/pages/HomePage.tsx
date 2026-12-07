import { Link } from 'react-router-dom';

export function HomePage() {
  return (
    <div className="mx-auto max-w-3xl py-8">
      <div className="bg-brand-hero rounded-2xl border border-[var(--color-border)] p-8 text-[#F5F7F2]">
        <span className="inline-block rounded-full border border-[#D6B878]/40 bg-[#D6B878]/10 px-3 py-1 text-xs font-medium text-[#D6B878]">
          Obsidian Emerald Edition
        </span>
        <h1 className="mt-4 text-3xl font-bold tracking-tight">
          OpsFlow AI
        </h1>
        <p className="mt-2 text-sm text-[#B4C4B8]">
          AI-Powered Enterprise Service Management &amp; Workflow Automation Platform.
        </p>
        <div className="mt-6 flex flex-wrap gap-3">
          <Link
            to="/dashboard"
            className="rounded-lg bg-[#20B486] px-4 py-2 text-sm font-medium text-[#101815] hover:bg-[#168C69] hover:text-white"
          >
            Open Workspace
          </Link>
          <Link
            to="/login"
            className="rounded-lg border border-[#30473B] bg-[#1A2B23] px-4 py-2 text-sm font-medium text-[#F5F7F2] hover:border-[#20B486]"
          >
            Sign In
          </Link>
        </div>
      </div>
    </div>
  );
}
