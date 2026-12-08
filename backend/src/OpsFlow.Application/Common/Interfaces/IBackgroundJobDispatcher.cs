using System.Linq.Expressions;

namespace OpsFlow.Application.Common.Interfaces;

public interface IBackgroundJobDispatcher
{
    string Enqueue<T>(Expression<Func<T, Task>> methodCall) where T : notnull;
}
