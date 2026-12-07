import { apiClient } from './apiClient';

export interface FormFieldDto {
  key: string;
  label: string;
  type: 'text' | 'textarea' | 'select' | 'number' | 'checkbox' | 'date';
  required: boolean;
  options?: string[];
  placeholder?: string;
}

export interface ServiceItemDto {
  id: string;
  name: string;
  code: string;
  description?: string | null;
  defaultPriority: string;
  estimatedFulfillmentHours: number;
  requiresApproval: boolean;
  activeForm?: {
    id: string;
    version: number;
    schemaJson: string;
  } | null;
}

export interface ServiceCatalogDto {
  id: string;
  name: string;
  code: string;
  category: string;
  description?: string | null;
  displayOrder: number;
  items: ServiceItemDto[];
}

export const serviceCatalogService = {
  async getCatalog() {
    const { data } = await apiClient.get<ServiceCatalogDto[]>('/service-catalog');
    return data;
  },
};
