---
name: azure-deployment
description: Use this skill when designing Infrastructure-as-Code (Bicep), Azure Container Apps/App Service, PostgreSQL Flexible Server, Redis, Key Vault, or Azure deployment workflows.
---

# Azure Deployment

## Architecture & Security
1. **Managed Services**:
   - Compute: Azure Container Apps or Azure App Service.
   - Data: Azure Database for PostgreSQL Flexible Server (with `pgvector` extension enabled) and Azure Cache for Redis.
   - Secrets & Identity: Managed Identity + Azure Key Vault (no static connection strings in app settings).
   - Observability: Application Insights + OpenTelemetry.
2. **Infrastructure as Code**:
   - Define resources declaratively in Bicep/Terraform with parameterized environments (`dev`, `staging`, `prod`).
   - Validate templates with `az bicep build` / `az deployment group what-if` before applying.
3. **Approval Gate**: **Never deploy to production or mutate production Azure resources without explicit user approval.**
