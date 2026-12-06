using System.Data;

namespace MedCare.Application.Common.Interfaces;
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation,IsolationLevel isolationLevel,CancellationToken cancellationToken = default);
}
