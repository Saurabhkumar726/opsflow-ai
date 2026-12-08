import '@testing-library/jest-dom/vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { NotificationBell } from './NotificationBell';

const markReadMock = vi.fn();
const markAllReadMock = vi.fn();

vi.mock('../../store/useAuthStore', () => ({
  useAuthStore: (selector: (s: { accessToken: string | null }) => unknown) =>
    selector({ accessToken: 'test-token' }),
}));

vi.mock('../../hooks/useNotifications', () => ({
  useNotifications: () => ({
    items: [
      {
        id: 'n-1',
        title: 'Ticket TKT-101 created',
        message: 'Your ticket is now New.',
        type: 'TicketCreated',
        isRead: false,
        createdAt: new Date().toISOString(),
      },
    ],
    unreadCount: 1,
    isLoading: false,
    markRead: markReadMock,
    markAllRead: markAllReadMock,
  }),
}));

describe('NotificationBell', () => {
  it('renders unread badge and triggers markRead / markAllRead', () => {
    render(<NotificationBell />);

    expect(screen.getByLabelText('1 unread notifications')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Notifications' }));

    expect(screen.getByText('Ticket TKT-101 created')).toBeInTheDocument();
    fireEvent.click(screen.getByText('Ticket TKT-101 created'));
    expect(markReadMock).toHaveBeenCalledWith('n-1');

    fireEvent.click(screen.getByRole('button', { name: /Mark all read/i }));
    expect(markAllReadMock).toHaveBeenCalledTimes(1);
  });
});
