using Microsoft.EntityFrameworkCore;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence;

public static class OpsFlowDbContextSeed
{
    public static readonly Guid DemoOrganizationId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task SeedAsync(OpsFlowDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.Organizations.IgnoreQueryFilters().AnyAsync(o => o.Id == DemoOrganizationId, cancellationToken))
        {
            db.Organizations.Add(new Organization
            {
                Id = DemoOrganizationId,
                Name = "OpsFlow Demo",
                Slug = "opsflow-demo",
                TimeZone = "UTC",
                Currency = "USD",
                Language = "en-US",
                IsActive = true
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        var roleNames = new[]
        {
            "Super Admin",
            "Organization Admin",
            "Manager",
            "Employee",
            "IT Support Agent",
            "Security Reviewer",
            "Finance Approver",
            "HR/Admin",
            "Auditor"
        };

        foreach (var roleName in roleNames)
        {
            var exists = await db.Roles.IgnoreQueryFilters()
                .AnyAsync(r => r.OrganizationId == null && r.Name == roleName, cancellationToken);
            if (!exists)
            {
                db.Roles.Add(new Role
                {
                    OrganizationId = null,
                    Name = roleName,
                    Description = $"System role: {roleName}",
                    IsSystemRole = true
                });
            }
        }

        var permissions = new (string Code, string Module, string Description)[]
        {
            ("User.Read", "Identity", "View users"),
            ("User.Create", "Identity", "Create users"),
            ("User.Update", "Identity", "Update users"),
            ("User.Delete", "Identity", "Delete users"),
            ("Ticket.Read", "Tickets", "View tickets"),
            ("Ticket.Create", "Tickets", "Create tickets"),
            ("Ticket.Update", "Tickets", "Update tickets"),
            ("Ticket.Assign", "Tickets", "Assign tickets"),
            ("Ticket.Resolve", "Tickets", "Resolve tickets"),
            ("Workflow.Read", "Workflows", "View workflows"),
            ("Workflow.Manage", "Workflows", "Create and edit workflows"),
            ("Knowledge.Read", "Knowledge", "View knowledge articles"),
            ("Knowledge.Manage", "Knowledge", "Create and publish knowledge articles"),
            ("Report.Read", "Analytics", "View reports and analytics"),
            ("AuditLog.Read", "Audit", "View audit logs"),
            ("AI.Use", "AI", "Use AI assistant features"),
            ("AI.Configure", "AI", "Configure AI providers and guardrails")
        };

        foreach (var (code, module, description) in permissions)
        {
            var exists = await db.Permissions.IgnoreQueryFilters()
                .AnyAsync(p => p.Code == code, cancellationToken);
            if (!exists)
            {
                db.Permissions.Add(new Permission
                {
                    Code = code,
                    Module = module,
                    Description = description
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        await SeedRolePermissionsAsync(db, cancellationToken);
        await SeedDepartmentsAndTeamsAsync(db, cancellationToken);
        await SeedServiceCatalogAsync(db, cancellationToken);
        await SeedSlaPoliciesAsync(db, cancellationToken);
        await SeedWorkflowsAsync(db, cancellationToken);
    }

    private static async Task SeedWorkflowsAsync(OpsFlowDbContext db, CancellationToken cancellationToken)
    {
        const string wfName = "High-Priority Ticket Triage & Routing";
        var exists = await db.Workflows.IgnoreQueryFilters()
            .AnyAsync(w => w.OrganizationId == DemoOrganizationId && w.Name == wfName, cancellationToken);

        if (exists) return;

        var wf = new Workflow
        {
            OrganizationId = DemoOrganizationId,
            Name = wfName,
            Description = "Routes High/Critical tickets to Platform Engineering and marks them Triaged.",
            TriggerType = "TicketCreated",
            Version = 1,
            IsPublished = true,
            IsActive = true
        };

        var step1 = new WorkflowStep
        {
            OrganizationId = DemoOrganizationId,
            WorkflowId = wf.Id,
            StepOrder = 1,
            Name = "Ticket Created Trigger",
            NodeType = "Trigger",
            NextStepOrder = 2
        };

        var step2 = new WorkflowStep
        {
            OrganizationId = DemoOrganizationId,
            WorkflowId = wf.Id,
            StepOrder = 2,
            Name = "Check Priority",
            NodeType = "Condition",
            NextStepOrder = 4
        };
        step2.Conditions.Add(new WorkflowCondition
        {
            OrganizationId = DemoOrganizationId,
            WorkflowStepId = step2.Id,
            Field = "Priority",
            Operator = "In",
            Value = "High,Critical",
            TargetStepOrder = 3
        });

        var step3 = new WorkflowStep
        {
            OrganizationId = DemoOrganizationId,
            WorkflowId = wf.Id,
            StepOrder = 3,
            Name = "Route to Platform Engineering",
            NodeType = "Assignment",
            NextStepOrder = 4
        };
        step3.Actions.Add(new WorkflowAction
        {
            OrganizationId = DemoOrganizationId,
            WorkflowStepId = step3.Id,
            ActionType = "AssignTeam",
            ParametersJson = """{"teamName":"Platform Engineering"}"""
        });
        step3.Actions.Add(new WorkflowAction
        {
            OrganizationId = DemoOrganizationId,
            WorkflowStepId = step3.Id,
            ActionType = "SetStatus",
            ParametersJson = """{"status":"Triaged"}"""
        });

        var step4 = new WorkflowStep
        {
            OrganizationId = DemoOrganizationId,
            WorkflowId = wf.Id,
            StepOrder = 4,
            Name = "Complete",
            NodeType = "End"
        };

        wf.Steps.Add(step1);
        wf.Steps.Add(step2);
        wf.Steps.Add(step3);
        wf.Steps.Add(step4);

        db.Workflows.Add(wf);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedSlaPoliciesAsync(OpsFlowDbContext db, CancellationToken cancellationToken)
    {
        var policies = new (string Priority, string Name, int ResponseMins, int ResolutionMins)[]
        {
            ("Critical", "Critical P1 SLA (1h)", 15, 60),
            ("High", "High P2 SLA (4h)", 30, 240),
            ("Medium", "Medium P3 SLA (8h)", 60, 480),
            ("Low", "Low P4 SLA (24h)", 240, 1440)
        };

        foreach (var (priority, name, respMins, resMins) in policies)
        {
            var exists = await db.SLAPolicies.IgnoreQueryFilters()
                .AnyAsync(p => p.OrganizationId == DemoOrganizationId && p.Priority == priority, cancellationToken);

            if (!exists)
            {
                var policy = new SLAPolicy
                {
                    OrganizationId = DemoOrganizationId,
                    Name = name,
                    Priority = priority,
                    ResponseTargetMinutes = respMins,
                    ResolutionTargetMinutes = resMins,
                    BusinessHoursOnly = false,
                    IsActive = true
                };
                db.SLAPolicies.Add(policy);
                db.EscalationRules.AddRange(
                    new EscalationRule { OrganizationId = DemoOrganizationId, SLAPolicyId = policy.Id, ThresholdPercent = 70, ActionType = "NotifyAgent", NotifyRoleName = "IT Support Agent" },
                    new EscalationRule { OrganizationId = DemoOrganizationId, SLAPolicyId = policy.Id, ThresholdPercent = 85, ActionType = "NotifyManager", NotifyRoleName = "Manager" },
                    new EscalationRule { OrganizationId = DemoOrganizationId, SLAPolicyId = policy.Id, ThresholdPercent = 95, ActionType = "Escalate", NotifyRoleName = "Manager" },
                    new EscalationRule { OrganizationId = DemoOrganizationId, SLAPolicyId = policy.Id, ThresholdPercent = 100, ActionType = "MarkBreached", NotifyRoleName = "Organization Admin" }
                );
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedServiceCatalogAsync(OpsFlowDbContext db, CancellationToken cancellationToken)
    {
        var catalogs = new (string Code, string Name, string Category, string Description, int Order)[]
        {
            ("IT-ACCESS", "IT & Access Services", "IT", "VPN, software installation, and hardware provisioning", 1),
            ("SEC-GOV", "Security & Production Access", "Security", "Controlled production access and security approvals", 2),
            ("HR-ADMIN", "HR & Administration", "HR", "Onboarding, offboarding, and workplace requests", 3)
        };

        foreach (var (code, name, category, desc, order) in catalogs)
        {
            var exists = await db.ServiceCatalogs.IgnoreQueryFilters()
                .AnyAsync(c => c.OrganizationId == DemoOrganizationId && c.Code == code, cancellationToken);
            if (!exists)
            {
                db.ServiceCatalogs.Add(new ServiceCatalog
                {
                    OrganizationId = DemoOrganizationId,
                    Code = code,
                    Name = name,
                    Category = category,
                    Description = desc,
                    DisplayOrder = order,
                    IsActive = true
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var itCat = await db.ServiceCatalogs.IgnoreQueryFilters()
            .FirstAsync(c => c.OrganizationId == DemoOrganizationId && c.Code == "IT-ACCESS", cancellationToken);
        var secCat = await db.ServiceCatalogs.IgnoreQueryFilters()
            .FirstAsync(c => c.OrganizationId == DemoOrganizationId && c.Code == "SEC-GOV", cancellationToken);
        var deskTeam = await db.Teams.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.OrganizationId == DemoOrganizationId && t.Name == "Service Desk L1", cancellationToken);

        var items = new (Guid CatalogId, string Code, string Name, string Priority, int Hours, bool Approval, string SchemaJson)[]
        {
            (
                itCat.Id,
                "VPN-ACCESS",
                "VPN Access Request",
                "Medium",
                8,
                true,
                """[{"key":"region","label":"VPN Region","type":"select","required":true,"options":["US-East","EU-West","AP-South"]},{"key":"justification","label":"Business Justification","type":"textarea","required":true}]"""
            ),
            (
                itCat.Id,
                "LAPTOP-REQ",
                "Laptop Hardware Request",
                "Medium",
                48,
                true,
                """[{"key":"model","label":"Device Profile","type":"select","required":true,"options":["Developer Pro 32GB","Standard Business 16GB"]},{"key":"shippingAddress","label":"Delivery Location","type":"text","required":true}]"""
            ),
            (
                itCat.Id,
                "SOFTWARE-INSTALL",
                "Software Installation",
                "Low",
                16,
                false,
                """[{"key":"softwareName","label":"Software Name & Version","type":"text","required":true},{"key":"licenseRequired","label":"Requires Paid License","type":"checkbox","required":false}]"""
            ),
            (
                secCat.Id,
                "PROD-ACCESS",
                "Production Access Request",
                "High",
                4,
                true,
                """[{"key":"environment","label":"Target Environment","type":"select","required":true,"options":["Production-API","Production-DB-ReadOnly"]},{"key":"durationHours","label":"Access Duration (Hours)","type":"number","required":true},{"key":"ticketRef","label":"Change/Incident Reference","type":"text","required":true}]"""
            )
        };

        foreach (var (catId, code, name, priority, hours, approval, schema) in items)
        {
            var existingItem = await db.ServiceItems.IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.OrganizationId == DemoOrganizationId && i.Code == code, cancellationToken);

            if (existingItem is null)
            {
                var item = new ServiceItem
                {
                    OrganizationId = DemoOrganizationId,
                    ServiceCatalogId = catId,
                    OwnerTeamId = deskTeam?.Id,
                    Code = code,
                    Name = name,
                    DefaultPriority = priority,
                    EstimatedFulfillmentHours = hours,
                    RequiresApproval = approval,
                    IsActive = true
                };
                db.ServiceItems.Add(item);
                db.DynamicFormDefinitions.Add(new DynamicFormDefinition
                {
                    OrganizationId = DemoOrganizationId,
                    ServiceItemId = item.Id,
                    Version = 1,
                    SchemaJson = schema,
                    IsActive = true
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedDepartmentsAndTeamsAsync(OpsFlowDbContext db, CancellationToken cancellationToken)
    {
        var departments = new (string Code, string Name, string Description)[]
        {
            ("IT-OPS", "IT Operations", "Service desk, infrastructure, and incident response"),
            ("ENG", "Engineering", "Platform and application engineering"),
            ("SEC", "Security", "Information security, compliance, and risk reviews")
        };

        foreach (var (code, name, description) in departments)
        {
            var exists = await db.Departments.IgnoreQueryFilters()
                .AnyAsync(d => d.OrganizationId == DemoOrganizationId && d.Code == code, cancellationToken);
            if (!exists)
            {
                db.Departments.Add(new Department
                {
                    OrganizationId = DemoOrganizationId,
                    Code = code,
                    Name = name,
                    Description = description
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var itOps = await db.Departments.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.OrganizationId == DemoOrganizationId && d.Code == "IT-OPS", cancellationToken);
        var eng = await db.Departments.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.OrganizationId == DemoOrganizationId && d.Code == "ENG", cancellationToken);

        var teams = new (string Name, Guid? DeptId, string Description)[]
        {
            ("Service Desk L1", itOps?.Id, "Frontline IT support and ticket triage"),
            ("Platform Engineering", eng?.Id, "Core backend, cloud, and automation engineering")
        };

        foreach (var (name, deptId, description) in teams)
        {
            var exists = await db.Teams.IgnoreQueryFilters()
                .AnyAsync(t => t.OrganizationId == DemoOrganizationId && t.Name == name, cancellationToken);
            if (!exists)
            {
                db.Teams.Add(new Team
                {
                    OrganizationId = DemoOrganizationId,
                    DepartmentId = deptId,
                    Name = name,
                    Description = description
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedRolePermissionsAsync(OpsFlowDbContext db, CancellationToken cancellationToken)
    {
        var roles = await db.Roles.IgnoreQueryFilters()
            .Where(r => r.OrganizationId == null && !r.IsDeleted)
            .ToDictionaryAsync(r => r.Name, r => r.Id, cancellationToken);

        var permissions = await db.Permissions.IgnoreQueryFilters()
            .Where(p => !p.IsDeleted)
            .ToDictionaryAsync(p => p.Code, p => p.Id, cancellationToken);

        var mappings = new Dictionary<string, string[]>
        {
            ["Super Admin"] = permissions.Keys.ToArray(),
            ["Organization Admin"] =
            [
                "User.Read", "User.Create", "User.Update", "User.Delete",
                "Ticket.Read", "Ticket.Create", "Ticket.Update", "Ticket.Assign", "Ticket.Resolve",
                "Workflow.Read", "Workflow.Manage",
                "Knowledge.Read", "Knowledge.Manage",
                "Report.Read", "AuditLog.Read", "AI.Use", "AI.Configure"
            ],
            ["Manager"] =
            [
                "User.Read", "Ticket.Read", "Ticket.Create", "Ticket.Update", "Ticket.Assign",
                "Workflow.Read", "Knowledge.Read", "Report.Read", "AI.Use"
            ],
            ["IT Support Agent"] =
            [
                "Ticket.Read", "Ticket.Create", "Ticket.Update", "Ticket.Assign", "Ticket.Resolve",
                "Knowledge.Read", "Knowledge.Manage", "AI.Use"
            ],
            ["Employee"] = ["Ticket.Read", "Ticket.Create", "Knowledge.Read", "AI.Use"],
            ["Security Reviewer"] = ["Ticket.Read", "Workflow.Read", "AuditLog.Read", "Report.Read"],
            ["Finance Approver"] = ["Ticket.Read", "Report.Read"],
            ["HR/Admin"] = ["User.Read", "Ticket.Read", "Ticket.Create", "Knowledge.Read", "Knowledge.Manage"],
            ["Auditor"] = ["User.Read", "Ticket.Read", "Workflow.Read", "Knowledge.Read", "Report.Read", "AuditLog.Read"]
        };

        var existingPairs = await db.RolePermissions.IgnoreQueryFilters()
            .Where(rp => !rp.IsDeleted)
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(cancellationToken);

        var existingSet = existingPairs.Select(x => (x.RoleId, x.PermissionId)).ToHashSet();

        foreach (var (roleName, permCodes) in mappings)
        {
            if (!roles.TryGetValue(roleName, out var roleId)) continue;

            foreach (var code in permCodes)
            {
                if (!permissions.TryGetValue(code, out var permId)) continue;
                if (existingSet.Contains((roleId, permId))) continue;

                db.RolePermissions.Add(new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permId
                });
                existingSet.Add((roleId, permId));
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var kbExists = await db.KnowledgeArticles.IgnoreQueryFilters()
            .AnyAsync(a => a.OrganizationId == DemoOrganizationId && !a.IsDeleted, cancellationToken);
        if (!kbExists)
        {
            db.KnowledgeArticles.AddRange(
                new KnowledgeArticle
                {
                    OrganizationId = DemoOrganizationId,
                    Title = "VPN Troubleshooting Guide",
                    Slug = "vpn-troubleshooting-guide",
                    Category = "Network",
                    Tags = "vpn,network,remote-access",
                    ContentMarkdown = "## Quick Checks\n1. Verify MFA token sync.\n2. Switch gateway to nearest region (US-East, EU-West, AP-South).\n3. Restart OpsFlow VPN client and retry.",
                    Status = "Published",
                    PublishedAtUtc = DateTime.UtcNow
                },
                new KnowledgeArticle
                {
                    OrganizationId = DemoOrganizationId,
                    Title = "Production Incident Escalation Runbook",
                    Slug = "production-incident-escalation-runbook",
                    Category = "Operations",
                    Tags = "incident,sla,escalation,runbook",
                    ContentMarkdown = "## Escalation Steps\n1. Confirm severity (Critical/High) and affected service.\n2. Page on-call Platform Engineering.\n3. Post status update every 15 minutes until mitigated.",
                    Status = "Published",
                    PublishedAtUtc = DateTime.UtcNow
                });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
