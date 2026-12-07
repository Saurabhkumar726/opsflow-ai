import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { StateView } from '../components/common/StateView';
import {
  serviceCatalogService,
  type FormFieldDto,
  type ServiceItemDto,
} from '../services/serviceCatalogService';

function parseSchema(schemaJson?: string): FormFieldDto[] {
  if (!schemaJson) return [];
  try {
    return JSON.parse(schemaJson) as FormFieldDto[];
  } catch {
    return [];
  }
}

export function ServiceCatalogPage() {
  const [selectedItem, setSelectedItem] = useState<ServiceItemDto | null>(null);

  const catalogQuery = useQuery({
    queryKey: ['service-catalog'],
    queryFn: serviceCatalogService.getCatalog,
  });

  if (catalogQuery.isLoading) return <StateView status="loading" />;
  if (catalogQuery.isError) {
    return (
      <StateView
        status="error"
        title="Unable to load service catalog"
        message="Sign in to browse organization service items and request forms."
        onRetry={() => catalogQuery.refetch()}
      />
    );
  }

  const catalogs = catalogQuery.data ?? [];
  if (catalogs.length === 0) {
    return <StateView status="empty" title="No services configured yet" />;
  }

  const formFields = parseSchema(selectedItem?.activeForm?.schemaJson);

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-[var(--color-text-primary)]">
          Service Catalog
        </h1>
        <p className="text-sm text-[var(--color-text-secondary)]">
          Browse IT, Security, and HR services with configurable dynamic request forms.
        </p>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          {catalogs.map((cat) => (
            <section key={cat.id} className="space-y-3">
              <div className="flex items-baseline justify-between">
                <h2 className="text-lg font-semibold text-[var(--color-text-primary)]">
                  {cat.name}
                </h2>
                <span className="text-xs font-medium text-[var(--color-primary)]">
                  {cat.category}
                </span>
              </div>
              <div className="grid gap-3 sm:grid-cols-2">
                {cat.items.map((item) => (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => setSelectedItem(item)}
                    className={`rounded-xl border p-4 text-left transition-colors ${
                      selectedItem?.id === item.id
                        ? 'border-[var(--color-primary)] bg-[var(--color-surface-elevated)]'
                        : 'border-[var(--color-border)] bg-[var(--color-surface)] hover:border-[var(--color-primary)]'
                    }`}
                  >
                    <div className="flex items-center justify-between">
                      <span className="font-medium text-[var(--color-text-primary)]">
                        {item.name}
                      </span>
                      <span className="rounded bg-[var(--color-background-secondary)] px-2 py-0.5 text-xs text-[var(--color-accent)]">
                        {item.defaultPriority}
                      </span>
                    </div>
                    <p className="mt-1 text-xs text-[var(--color-text-secondary)]">
                      SLA target: {item.estimatedFulfillmentHours}h ·{' '}
                      {item.requiresApproval ? 'Approval required' : 'Auto-routed'}
                    </p>
                  </button>
                ))}
              </div>
            </section>
          ))}
        </div>

        <aside className="rounded-xl border border-[var(--color-border)] bg-[var(--color-surface)] p-5">
          {!selectedItem ? (
            <p className="text-sm text-[var(--color-text-secondary)]">
              Select a service item to preview its dynamic request form fields.
            </p>
          ) : (
            <div className="space-y-4">
              <div>
                <div className="text-xs font-semibold text-[var(--color-primary)]">
                  {selectedItem.code} · Form v{selectedItem.activeForm?.version ?? 1}
                </div>
                <h3 className="mt-1 text-lg font-semibold">{selectedItem.name}</h3>
              </div>
              <div className="space-y-3">
                {formFields.map((field) => (
                  <div key={field.key}>
                    <label className="block text-xs font-medium text-[var(--color-text-secondary)]">
                      {field.label} {field.required && <span className="text-[var(--color-danger)]">*</span>}
                    </label>
                    {field.type === 'select' ? (
                      <select className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm">
                        {(field.options ?? []).map((opt) => (
                          <option key={opt} value={opt}>{opt}</option>
                        ))}
                      </select>
                    ) : field.type === 'textarea' ? (
                      <textarea rows={3} className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm" />
                    ) : field.type === 'checkbox' ? (
                      <input type="checkbox" className="mt-2 h-4 w-4 accent-[var(--color-primary)]" />
                    ) : (
                      <input type={field.type} className="mt-1 w-full rounded-lg border border-[var(--color-border)] bg-[var(--color-background-secondary)] px-3 py-2 text-sm" />
                    )}
                  </div>
                ))}
              </div>
            </div>
          )}
        </aside>
      </div>
    </div>
  );
}
