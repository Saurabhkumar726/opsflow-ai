import { useState } from 'react';
import { Link, Outlet, useLocation } from 'react-router-dom';
import {
  BarChart3,
  BookOpen,
  Building2,
  CheckSquare,
  Clock,
  FolderKanban,
  LayoutDashboard,
  Menu,
  Moon,
  Settings,
  Shield,
  ShieldCheck,
  Sun,
  Ticket,
  UserCircle,
  Users,
  Workflow,
  X,
} from 'lucide-react';
import { NotificationBell } from '../components/notifications/NotificationBell';
import { useThemeStore } from '../store/useThemeStore';

const navItems = [
  { label: 'Dashboard', to: '/dashboard', icon: LayoutDashboard },
  { label: 'Service Catalog', to: '/service-catalog', icon: FolderKanban },
  { label: 'Tickets', to: '/tickets', icon: Ticket },
  { label: 'SLA Monitoring', to: '/support/sla', icon: Clock },
  { label: 'Workflows', to: '/admin/workflows', icon: Workflow },
  { label: 'Approvals', to: '/approvals', icon: CheckSquare },
  { label: 'Knowledge Base', to: '/knowledge', icon: BookOpen },
  { label: 'Analytics', to: '/analytics', icon: BarChart3 },
  { label: 'Audit & Security', to: '/admin/audit', icon: ShieldCheck },
  { label: 'Users', to: '/admin/users', icon: Users },
  { label: 'Departments & Teams', to: '/admin/departments', icon: Building2 },
  { label: 'Org Settings', to: '/admin/settings', icon: Settings },
  { label: 'Admin', to: '/admin', icon: Shield },
  { label: 'My Profile', to: '/profile', icon: UserCircle },
];

export function AppLayout() {
  const [mobileOpen, setMobileOpen] = useState(false);
  const { pathname } = useLocation();
  const { theme, toggleTheme } = useThemeStore();

  return (
    <div className="min-h-screen bg-[var(--color-background)] text-[var(--color-text-primary)]">
      <header className="sticky top-0 z-30 flex h-14 items-center justify-between border-b border-[var(--color-border)] bg-[var(--color-surface)] px-4">
        <div className="flex items-center gap-3">
          <button
            type="button"
            aria-label="Toggle navigation menu"
            onClick={() => setMobileOpen((open) => !open)}
            className="rounded-lg p-2 text-[var(--color-text-secondary)] hover:bg-[var(--color-background-secondary)] md:hidden"
          >
            {mobileOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
          </button>
          <Link
            to="/"
            className="text-base font-bold tracking-tight text-[var(--color-primary)]"
          >
            OpsFlow AI
          </Link>
        </div>

        <div className="flex items-center gap-2">
          <NotificationBell />
          <button
            type="button"
            aria-label="Toggle color theme"
            onClick={toggleTheme}
            className="inline-flex items-center gap-2 rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-1.5 text-xs font-medium text-[var(--color-text-primary)] hover:border-[var(--color-primary)]"
          >
            {theme === 'dark' ? <Sun className="h-4 w-4 text-[var(--color-accent)]" /> : <Moon className="h-4 w-4 text-[var(--color-primary)]" />}
            <span>{theme === 'dark' ? 'Light' : 'Dark'}</span>
          </button>
        </div>
      </header>

      <div className="mx-auto flex max-w-7xl">
        <aside
          className={`${
            mobileOpen ? 'block' : 'hidden'
          } w-60 shrink-0 border-r border-[var(--color-border)] bg-[var(--color-background-secondary)] p-4 md:block`}
        >
          <nav aria-label="Primary navigation" className="space-y-1">
            {navItems.map(({ label, to, icon: Icon }) => {
              const active = pathname === to;
              return (
                <Link
                  key={to}
                  to={to}
                  onClick={() => setMobileOpen(false)}
                  className={`flex items-center gap-2.5 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                    active
                      ? 'bg-[var(--color-surface-elevated)] text-[var(--color-primary)] border border-[var(--color-border)]'
                      : 'text-[var(--color-text-secondary)] hover:bg-[var(--color-surface)] hover:text-[var(--color-text-primary)]'
                  }`}
                >
                  <Icon className="h-4 w-4" />
                  <span>{label}</span>
                </Link>
              );
            })}
          </nav>
        </aside>

        <main className="min-w-0 flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
