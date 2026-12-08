using Hangfire;
using Hangfire.Storage;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Common.Security;
using OpsFlow.Infrastructure.Jobs;

namespace OpsFlow.API.Endpoints;

public static class JobEndpoints
{
    public static RouteGroupBuilder MapJobEndpoints(this RouteGroupBuilder apiV1)
    {
        var group = apiV1.MapGroup("/jobs").WithTags("Background Jobs");

        group.MapGet("/recurring", (IHostEnvironment env) =>
        {
            var isTesting = env.IsEnvironment("Testing");
            var recurring = new List<object>();

            try
            {
                using var conn = JobStorage.Current.GetConnection();
                foreach (var job in conn.GetRecurringJobs())
                {
                    recurring.Add(new
                    {
                        job.Id,
                        job.Cron,
                        job.NextExecution,
                        job.LastExecution,
                        job.LastJobState
                    });
                }
            }
            catch
            {
                // Storage not initialized in isolated test runs
            }

            return Results.Ok(new
            {
                storageMode = isTesting ? "InMemory" : "SqlServer",
                recurringJobs = recurring
            });
        })
        .RequireAuthorization(Permissions.WorkflowRead);

        group.MapPost("/sla-evaluation/trigger", (IBackgroundJobDispatcher dispatcher) =>
        {
            var jobId = dispatcher.Enqueue<SlaEvaluationJob>(j => j.ExecuteAsync(CancellationToken.None));
            return Results.Accepted($"/hangfire/jobs/details/{jobId}", new
            {
                jobId,
                job = nameof(SlaEvaluationJob),
                status = "Enqueued"
            });
        })
        .RequireAuthorization(Permissions.WorkflowManage);

        return apiV1;
    }
}
