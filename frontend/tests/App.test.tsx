import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { App } from '../src/app/App';

describe('App foundation', () => {
  it('renders OpsFlow AI landing heading', () => {
    render(<App />);
    expect(
      screen.getByRole('heading', { name: /OpsFlow AI/i })
    ).toBeInTheDocument();
  });
});
