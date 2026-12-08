import '@testing-library/jest-dom/vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi, beforeAll } from 'vitest';
import { WorkflowCanvasBuilder } from './WorkflowCanvasBuilder';

beforeAll(() => {
  globalThis.ResizeObserver = class ResizeObserver {
    observe() {}
    unobserve() {}
    disconnect() {}
  };
});

describe('WorkflowCanvasBuilder', () => {
  it('renders canvas, allows adding a node, and saves serialized graph', async () => {
    const onSave = vi.fn().mockResolvedValue(undefined);

    render(
      <WorkflowCanvasBuilder
        workflow={null}
        isSaving={false}
        onSave={onSave}
      />,
    );

    expect(screen.getByDisplayValue('New Automation Workflow')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Condition/i }));
    expect(screen.getByText('Condition Rule')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Create Workflow/i }));

    await waitFor(() => {
      expect(onSave).toHaveBeenCalledTimes(1);
    });

    const [payload] = onSave.mock.calls[0];
    expect(payload.steps.length).toBe(3);
    expect(payload.definitionJson).toContain('"nodes"');
  });
});
