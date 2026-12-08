import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  MiniMap,
  Handle,
  Position,
  addEdge,
  useNodesState,
  useEdgesState,
  type Connection,
  type Edge,
  type Node,
  type NodeProps,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import { Play, Plus, Save, Trash2, CheckCircle2 } from 'lucide-react';
import type {
  SaveWorkflowPayload,
  WorkflowActionDto,
  WorkflowConditionDto,
  WorkflowDto,
  WorkflowStepDto,
} from '../../services/workflowService';

export type WorkflowNodeType = 'Trigger' | 'Condition' | 'Action' | 'Approval' | 'End';

export interface WorkflowNodeData extends Record<string, unknown> {
  label: string;
  nodeType: WorkflowNodeType;
  stepOrder: number;
  condition?: WorkflowConditionDto;
  action?: WorkflowActionDto;
}

type BuilderNode = Node<WorkflowNodeData, 'workflowNode'>;

const NODE_BADGE_CLASSES: Record<WorkflowNodeType, string> = {
  Trigger: 'border-emerald-500/60 bg-emerald-500/10 text-emerald-700 dark:text-emerald-300',
  Condition: 'border-amber-500/60 bg-amber-500/10 text-amber-700 dark:text-amber-300',
  Action: 'border-indigo-500/60 bg-indigo-500/10 text-indigo-700 dark:text-indigo-300',
  Approval: 'border-purple-500/60 bg-purple-500/10 text-purple-700 dark:text-purple-300',
  End: 'border-slate-400/60 bg-slate-500/10 text-slate-700 dark:text-slate-300',
};

function WorkflowNodeCard({ data, selected }: NodeProps<BuilderNode>) {
  const badgeClass = NODE_BADGE_CLASSES[data.nodeType] ?? NODE_BADGE_CLASSES.Action;

  return (
    <div
      className={`min-w-[180px] rounded-xl border bg-[var(--color-surface)] px-3.5 py-2.5 shadow-sm transition-shadow ${
        selected
          ? 'border-[var(--color-primary)] ring-2 ring-[var(--color-primary)]/30'
          : 'border-[var(--color-border)]'
      }`}
    >
      {data.nodeType !== 'Trigger' && (
        <Handle
          type="target"
          position={Position.Top}
          className="!h-2.5 !w-2.5 !bg-[var(--color-primary)]"
        />
      )}

      <div className="flex items-center justify-between gap-2">
        <span className={`rounded-full border px-2 py-0.5 text-[10px] font-semibold ${badgeClass}`}>
          {data.nodeType}
        </span>
        <span className="text-[10px] text-[var(--color-text-secondary)]">#{data.stepOrder}</span>
      </div>

      <p className="mt-1.5 text-xs font-semibold text-[var(--color-text-primary)]">{data.label}</p>

      {data.nodeType === 'Condition' && data.condition && (
        <p className="mt-1 text-[10px] text-[var(--color-text-secondary)]">
          {data.condition.field} {data.condition.operator} {data.condition.value}
        </p>
      )}
      {data.nodeType === 'Action' && data.action && (
        <p className="mt-1 text-[10px] text-[var(--color-text-secondary)]">{data.action.actionType}</p>
      )}

      {data.nodeType !== 'End' && (
        <Handle
          type="source"
          position={Position.Bottom}
          className="!h-2.5 !w-2.5 !bg-[var(--color-primary)]"
        />
      )}
    </div>
  );
}

const nodeTypes = { workflowNode: WorkflowNodeCard };

function workflowToGraph(workflow?: WorkflowDto | null): { nodes: BuilderNode[]; edges: Edge[] } {
  if (workflow?.definitionJson) {
    try {
      const parsed = JSON.parse(workflow.definitionJson) as { nodes?: BuilderNode[]; edges?: Edge[] };
      if (Array.isArray(parsed.nodes) && parsed.nodes.length > 0) {
        return { nodes: parsed.nodes, edges: Array.isArray(parsed.edges) ? parsed.edges : [] };
      }
    } catch {
      // Fall back to generating nodes from persisted steps
    }
  }

  const steps = workflow?.steps?.length
    ? [...workflow.steps].sort((a, b) => a.stepOrder - b.stepOrder)
    : [
        { stepOrder: 1, name: 'Ticket Created', nodeType: 'Trigger', nextStepOrder: 2 },
        { stepOrder: 2, name: 'End', nodeType: 'End', nextStepOrder: null },
      ];

  const nodes: BuilderNode[] = steps.map((step, index) => ({
    id: `step-${step.stepOrder}`,
    type: 'workflowNode',
    position: { x: 240, y: 40 + index * 120 },
    data: {
      label: step.name,
      nodeType: (step.nodeType as WorkflowNodeType) || 'Action',
      stepOrder: step.stepOrder,
      condition: step.conditions?.[0],
      action: step.actions?.[0],
    },
  }));

  const edges: Edge[] = [];
  for (const step of steps) {
    if (step.nextStepOrder) {
      edges.push({
        id: `e-${step.stepOrder}-${step.nextStepOrder}`,
        source: `step-${step.stepOrder}`,
        target: `step-${step.nextStepOrder}`,
        animated: true,
      });
    }
    if (step.conditions) {
      for (const cond of step.conditions) {
        if (cond.targetStepOrder && cond.targetStepOrder !== step.nextStepOrder) {
          edges.push({
            id: `e-cond-${step.stepOrder}-${cond.targetStepOrder}`,
            source: `step-${step.stepOrder}`,
            target: `step-${cond.targetStepOrder}`,
            label: `${cond.field} ${cond.operator} ${cond.value}`,
            animated: true,
          });
        }
      }
    }
  }

  return { nodes, edges };
}

interface WorkflowCanvasBuilderProps {
  workflow: WorkflowDto | null;
  onSave: (payload: SaveWorkflowPayload, existingId?: string) => Promise<void>;
  onPublish?: (id: string) => Promise<void>;
  isSaving: boolean;
}

export function WorkflowCanvasBuilder({
  workflow,
  onSave,
  onPublish,
  isSaving,
}: WorkflowCanvasBuilderProps) {
  const initialGraph = useMemo(() => workflowToGraph(workflow), [workflow]);

  const [name, setName] = useState(workflow?.name ?? 'New Automation Workflow');
  const [description, setDescription] = useState(workflow?.description ?? '');
  const [triggerType, setTriggerType] = useState(workflow?.triggerType ?? 'TicketCreated');
  const [nodes, setNodes, onNodesChange] = useNodesState<BuilderNode>(initialGraph.nodes);
  const [edges, setEdges, onEdgesChange] = useEdgesState(initialGraph.edges);
  const [selectedNodeId, setSelectedNodeId] = useState<string | null>(
    initialGraph.nodes[0]?.id ?? null,
  );
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  useEffect(() => {
    const graph = workflowToGraph(workflow);
    setName(workflow?.name ?? 'New Automation Workflow');
    setDescription(workflow?.description ?? '');
    setTriggerType(workflow?.triggerType ?? 'TicketCreated');
    setNodes(graph.nodes);
    setEdges(graph.edges);
    setSelectedNodeId(graph.nodes[0]?.id ?? null);
    setStatusMessage(null);
  }, [workflow, setNodes, setEdges]);

  const selectedNode = useMemo(
    () => nodes.find((n) => n.id === selectedNodeId) ?? null,
    [nodes, selectedNodeId],
  );

  const onConnect = useCallback(
    (connection: Connection) => {
      setEdges((eds) => addEdge({ ...connection, animated: true }, eds));
    },
    [setEdges],
  );

  const handleAddNode = (nodeType: WorkflowNodeType) => {
    const nextOrder =
      nodes.reduce((max, n) => Math.max(max, n.data.stepOrder), 0) + 1;
    const newNode: BuilderNode = {
      id: `step-${nextOrder}-${Date.now()}`,
      type: 'workflowNode',
      position: { x: 160 + (nodes.length % 3) * 180, y: 60 + nodes.length * 90 },
      data: {
        label: `${nodeType} ${nextOrder}`,
        nodeType,
        stepOrder: nextOrder,
        condition:
          nodeType === 'Condition'
            ? { field: 'Priority', operator: 'Equals', value: 'High' }
            : undefined,
        action:
          nodeType === 'Action'
            ? { actionType: 'SetStatus', parametersJson: '{"status":"Triaged"}' }
            : undefined,
      },
    };
    setNodes((nds) => [...nds, newNode]);
    setSelectedNodeId(newNode.id);
  };

  const handleDeleteSelected = () => {
    if (!selectedNodeId) return;
    setNodes((nds) => nds.filter((n) => n.id !== selectedNodeId));
    setEdges((eds) =>
      eds.filter((e) => e.source !== selectedNodeId && e.target !== selectedNodeId),
    );
    setSelectedNodeId(null);
  };

  const updateSelectedNodeData = (patch: Partial<WorkflowNodeData>) => {
    if (!selectedNodeId) return;
    setNodes((nds) =>
      nds.map((n) => (n.id === selectedNodeId ? { ...n, data: { ...n.data, ...patch } } : n)),
    );
  };

  const handleSave = async () => {
    const orderedNodes = [...nodes].sort((a, b) => a.data.stepOrder - b.data.stepOrder);
    const idToOrder = new Map<string, number>();
    orderedNodes.forEach((n, idx) => idToOrder.set(n.id, idx + 1));

    const steps: WorkflowStepDto[] = orderedNodes.map((n, idx) => {
      const order = idx + 1;
      const outgoing = edges.find((e) => e.source === n.id);
      const nextOrder = outgoing ? idToOrder.get(outgoing.target) ?? null : null;

      return {
        stepOrder: order,
        name: n.data.label.trim() || `${n.data.nodeType} ${order}`,
        nodeType: n.data.nodeType,
        nextStepOrder: nextOrder,
        conditions:
          n.data.nodeType === 'Condition' && n.data.condition
            ? [{ ...n.data.condition, targetStepOrder: nextOrder }]
            : undefined,
        actions:
          n.data.nodeType === 'Action' && n.data.action ? [n.data.action] : undefined,
      };
    });

    const payload: SaveWorkflowPayload = {
      name: name.trim() || 'Untitled Workflow',
      description: description.trim() || null,
      triggerType,
      definitionJson: JSON.stringify({ nodes, edges }),
      steps,
    };

    await onSave(payload, workflow?.id);
    setStatusMessage('Workflow saved.');
  };

  return (
    <section className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-4 sm:p-5 space-y-4">
      <div className="flex flex-col gap-3 lg:flex-row lg:items-end lg:justify-between">
        <div className="grid flex-1 gap-3 sm:grid-cols-3">
          <div>
            <label className="block text-xs font-medium text-[var(--color-text-secondary)]">
              Workflow Name
            </label>
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-1.5 text-sm text-[var(--color-text-primary)] focus:outline-none focus:ring-2 focus:ring-[var(--color-primary)]"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--color-text-secondary)]">
              Trigger
            </label>
            <select
              value={triggerType}
              onChange={(e) => setTriggerType(e.target.value)}
              className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-1.5 text-sm text-[var(--color-text-primary)] focus:outline-none focus:ring-2 focus:ring-[var(--color-primary)]"
            >
              <option value="TicketCreated">TicketCreated</option>
              <option value="TicketUpdated">TicketUpdated</option>
              <option value="SlaWarning">SlaWarning</option>
              <option value="Manual">Manual</option>
            </select>
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--color-text-secondary)]">
              Description
            </label>
            <input
              type="text"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Optional summary"
              className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background)] px-3 py-1.5 text-sm text-[var(--color-text-primary)] focus:outline-none focus:ring-2 focus:ring-[var(--color-primary)]"
            />
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            disabled={isSaving || nodes.length === 0}
            onClick={() => void handleSave()}
            className="inline-flex items-center gap-1.5 rounded-lg bg-[var(--color-primary)] px-3.5 py-2 text-xs font-medium text-white hover:bg-[var(--color-primary-hover)] disabled:opacity-50"
          >
            <Save className="h-3.5 w-3.5" />
            {workflow ? 'Save Changes' : 'Create Workflow'}
          </button>
          {workflow && !workflow.isPublished && onPublish && (
            <button
              type="button"
              onClick={() => void onPublish(workflow.id)}
              className="inline-flex items-center gap-1.5 rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3.5 py-2 text-xs font-medium text-[var(--color-text-primary)] hover:bg-[var(--color-border)]/40"
            >
              <Play className="h-3.5 w-3.5" />
              Publish
            </button>
          )}
        </div>
      </div>

      {statusMessage && (
        <div className="flex items-center gap-1.5 text-xs text-[var(--color-success)]">
          <CheckCircle2 className="h-3.5 w-3.5" />
          <span>{statusMessage}</span>
        </div>
      )}

      <div className="flex flex-wrap items-center gap-2 border-y border-[var(--color-border)] py-2.5">
        <span className="text-xs font-medium text-[var(--color-text-secondary)]">Add Node:</span>
        {(['Trigger', 'Condition', 'Action', 'Approval', 'End'] as WorkflowNodeType[]).map(
          (nt) => (
            <button
              key={nt}
              type="button"
              onClick={() => handleAddNode(nt)}
              className="inline-flex items-center gap-1 rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-2.5 py-1 text-xs font-medium text-[var(--color-text-primary)] hover:border-[var(--color-primary)]"
            >
              <Plus className="h-3 w-3" />
              {nt}
            </button>
          ),
        )}
      </div>

      <div className="grid gap-4 lg:grid-cols-[1fr_280px]">
        <div className="h-[420px] w-full overflow-hidden rounded-xl border border-[var(--color-border)] bg-[var(--color-background)]">
          <ReactFlow
            nodes={nodes}
            edges={edges}
            nodeTypes={nodeTypes}
            onNodesChange={onNodesChange}
            onEdgesChange={onEdgesChange}
            onConnect={onConnect}
            onNodeClick={(_event, node) => setSelectedNodeId(node.id)}
            fitView
          >
            <Background gap={16} size={1} />
            <Controls />
            <MiniMap zoomable pannable className="!bg-[var(--color-surface)]" />
          </ReactFlow>
        </div>

        <aside className="rounded-xl border border-[var(--color-border)] bg-[var(--color-background-secondary)] p-3.5 space-y-3">
          <div className="flex items-center justify-between">
            <h3 className="text-xs font-semibold uppercase tracking-wide text-[var(--color-text-secondary)]">
              Node Inspector
            </h3>
            {selectedNode && (
              <button
                type="button"
                aria-label="Delete selected node"
                onClick={handleDeleteSelected}
                className="rounded p-1 text-rose-500 hover:bg-rose-500/10"
              >
                <Trash2 className="h-3.5 w-3.5" />
              </button>
            )}
          </div>

          {!selectedNode ? (
            <p className="text-xs text-[var(--color-text-secondary)]">
              Select a node on the canvas to configure its properties.
            </p>
          ) : (
            <div className="space-y-3 text-xs">
              <div>
                <label className="block font-medium text-[var(--color-text-secondary)]">
                  Step Label
                </label>
                <input
                  type="text"
                  value={selectedNode.data.label}
                  onChange={(e) => updateSelectedNodeData({ label: e.target.value })}
                  className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 text-[var(--color-text-primary)]"
                />
              </div>

              <div>
                <label className="block font-medium text-[var(--color-text-secondary)]">
                  Node Type
                </label>
                <select
                  value={selectedNode.data.nodeType}
                  onChange={(e) =>
                    updateSelectedNodeData({ nodeType: e.target.value as WorkflowNodeType })
                  }
                  className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 text-[var(--color-text-primary)]"
                >
                  <option value="Trigger">Trigger</option>
                  <option value="Condition">Condition</option>
                  <option value="Action">Action</option>
                  <option value="Approval">Approval</option>
                  <option value="End">End</option>
                </select>
              </div>

              {selectedNode.data.nodeType === 'Condition' && (
                <div className="space-y-2 border-t border-[var(--color-border)] pt-2">
                  <label className="block font-medium text-[var(--color-text-secondary)]">
                    Condition Rule
                  </label>
                  <input
                    type="text"
                    placeholder="Field (e.g. Priority)"
                    value={selectedNode.data.condition?.field ?? 'Priority'}
                    onChange={(e) =>
                      updateSelectedNodeData({
                        condition: {
                          field: e.target.value,
                          operator: selectedNode.data.condition?.operator ?? 'Equals',
                          value: selectedNode.data.condition?.value ?? 'High',
                        },
                      })
                    }
                    className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 text-[var(--color-text-primary)]"
                  />
                  <select
                    value={selectedNode.data.condition?.operator ?? 'Equals'}
                    onChange={(e) =>
                      updateSelectedNodeData({
                        condition: {
                          field: selectedNode.data.condition?.field ?? 'Priority',
                          operator: e.target.value,
                          value: selectedNode.data.condition?.value ?? 'High',
                        },
                      })
                    }
                    className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 text-[var(--color-text-primary)]"
                  >
                    <option value="Equals">Equals</option>
                    <option value="In">In</option>
                    <option value="Contains">Contains</option>
                  </select>
                  <input
                    type="text"
                    placeholder="Value (e.g. High,Critical)"
                    value={selectedNode.data.condition?.value ?? 'High'}
                    onChange={(e) =>
                      updateSelectedNodeData({
                        condition: {
                          field: selectedNode.data.condition?.field ?? 'Priority',
                          operator: selectedNode.data.condition?.operator ?? 'Equals',
                          value: e.target.value,
                        },
                      })
                    }
                    className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 text-[var(--color-text-primary)]"
                  />
                </div>
              )}

              {selectedNode.data.nodeType === 'Action' && (
                <div className="space-y-2 border-t border-[var(--color-border)] pt-2">
                  <label className="block font-medium text-[var(--color-text-secondary)]">
                    Action Configuration
                  </label>
                  <select
                    value={selectedNode.data.action?.actionType ?? 'SetStatus'}
                    onChange={(e) =>
                      updateSelectedNodeData({
                        action: {
                          actionType: e.target.value,
                          parametersJson: selectedNode.data.action?.parametersJson ?? '{}',
                        },
                      })
                    }
                    className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 text-[var(--color-text-primary)]"
                  >
                    <option value="SetStatus">SetStatus</option>
                    <option value="SetPriority">SetPriority</option>
                    <option value="AssignTeam">AssignTeam</option>
                    <option value="AddNote">AddNote</option>
                  </select>
                  <textarea
                    rows={3}
                    value={selectedNode.data.action?.parametersJson ?? '{}'}
                    onChange={(e) =>
                      updateSelectedNodeData({
                        action: {
                          actionType: selectedNode.data.action?.actionType ?? 'SetStatus',
                          parametersJson: e.target.value,
                        },
                      })
                    }
                    className="w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-surface)] px-2.5 py-1.5 font-mono text-[11px] text-[var(--color-text-primary)]"
                  />
                </div>
              )}
            </div>
          )}
        </aside>
      </div>
    </section>
  );
}
