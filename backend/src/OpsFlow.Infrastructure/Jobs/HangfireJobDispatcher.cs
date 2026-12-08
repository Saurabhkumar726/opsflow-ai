using System.Linq.Expressions;
using Hangfire;
using OpsFlow.Application.Common.Interfaces;

namespace OpsFlow.Infrastructure.Jobs;

public sealed class HangfireJobDispatcher : IBackgroundJobDispatcher
{
    private readonly IBackgroundJobClient _client;

    public HangfireJobDispatcher(IBackgroundJobClient client)
    {
        _client = client;
    }

    public string Enqueue<T>(Expression<Func<T, Task>> methodCall) where T : notnull
        => _client.Enqueue(methodCall);
}
