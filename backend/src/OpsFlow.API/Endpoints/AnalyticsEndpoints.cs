using System.Text;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Security;

namespace OpsFlow.API.Endpoints;

public static class AnalyticsEndpoints
{
    public static RouteGroupBuilder MapAnalyticsEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/analytics").WithTags("Analytics").RequireAuthorization(Permissions.ReportRead);

        group.MapGet("/overview", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var tickets = await db.Tickets
                .AsNoTracking()
                .Select(t => new { t.Status, t.Priority, t.Category })
                .ToListAsync(ct);

            var totalTickets = tickets.Count;
            var resolvedTickets = tickets.Count(t => t.Status is "Resolved" or "Closed");
            var openTickets = totalTickets - resolvedTickets;

            var byStatus = tickets
                .GroupBy(t => t.Status)
                .Select(g => new { key = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .ToList();

            var byPriority = tickets
                .GroupBy(t => t.Priority)
                .Select(g => new { key = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .ToList();

            var byCategory = tickets
                .GroupBy(t => t.Category)
                .Select(g => new { key = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .ToList();

            var totalSlas = await db.TicketSLAs.AsNoTracking().CountAsync(ct);
            var breachedSlas = await db.TicketSLAs.AsNoTracking().CountAsync(s => s.IsBreached, ct);
            var slaComplianceRate = totalSlas == 0
                ? 100.0
                : Math.Round(((double)(totalSlas - breachedSlas) / totalSlas) * 100.0, 1);

            var totalWorkflowExecutions = await db.WorkflowExecutions.AsNoTracking().CountAsync(ct);
            var pendingApprovals = await db.ApprovalRequests.AsNoTracking().CountAsync(a => a.Status == "Pending", ct);
            var totalAiExecutions = await db.AiExecutionLogs.AsNoTracking().CountAsync(ct);
            var blockedAiExecutions = await db.AiExecutionLogs.AsNoTracking().CountAsync(l => l.GuardrailStatus == "Blocked", ct);

            return Results.Ok(new
            {
                tickets = new
                {
                    total = totalTickets,
                    open = openTickets,
                    resolved = resolvedTickets,
                    byStatus,
                    byPriority,
                    byCategory
                },
                sla = new
                {
                    totalTracked = totalSlas,
                    breached = breachedSlas,
                    complianceRatePercent = slaComplianceRate
                },
                operations = new
                {
                    totalWorkflowExecutions,
                    pendingApprovals,
                    totalAiExecutions,
                    blockedAiExecutions
                }
            });
        });

        group.MapGet("/tickets/export", async (IApplicationDbContext db, CancellationToken ct) =>
        {
            var rows = await db.Tickets
                .AsNoTracking()
                .OrderByDescending(t => t.CreatedAt)
                .Take(1000)
                .Select(t => new { t.TicketNumber, t.Title, t.Type, t.Category, t.Priority, t.Status, t.CreatedAt })
                .ToListAsync(ct);

            var sb = new StringBuilder();
            sb.AppendLine("TicketNumber,Title,Type,Category,Priority,Status,CreatedAtUtc");
            foreach (var r in rows)
            {
                sb.AppendLine($"{EscapeCsv(r.TicketNumber)},{EscapeCsv(r.Title)},{EscapeCsv(r.Type)},{EscapeCsv(r.Category)},{EscapeCsv(r.Priority)},{EscapeCsv(r.Status)},{r.CreatedAt:O}");
            }

            return Results.File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "opsflow-tickets-report.csv");
        });

        return apiV1;
    }

    private static string EscapeCsv(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Contains(',') || v.Contains('"') || v.Contains('\n') || v.Contains('\r'))
        {
            return $"\"{v.Replace("\"", "\"\"")}\"";
        }
        return v;
    }
}
