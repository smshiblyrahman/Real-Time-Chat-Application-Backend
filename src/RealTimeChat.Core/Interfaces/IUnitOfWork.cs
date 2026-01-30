using RealTimeChat.Core.Interfaces.Repositories;

namespace RealTimeChat.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IMessageRepository Messages { get; }
    IGroupRepository Groups { get; }
    IDirectMessageRepository DirectMessages { get; }
    IConnectionRepository Connections { get; }
    IRepository<T> Repository<T>() where T : Entities.BaseEntity;
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
