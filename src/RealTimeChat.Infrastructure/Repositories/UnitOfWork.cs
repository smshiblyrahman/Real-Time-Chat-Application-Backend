using Microsoft.EntityFrameworkCore.Storage;
using RealTimeChat.Core.Entities;
using RealTimeChat.Core.Interfaces;
using RealTimeChat.Core.Interfaces.Repositories;
using RealTimeChat.Infrastructure.Data;

namespace RealTimeChat.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ChatDbContext _context;
    private IDbContextTransaction? _transaction;
    private readonly Dictionary<Type, object> _repositories = new();
    
    private IUserRepository? _users;
    private IMessageRepository? _messages;
    private IGroupRepository? _groups;
    private IDirectMessageRepository? _directMessages;
    private IConnectionRepository? _connections;

    public UnitOfWork(ChatDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => 
        _users ??= new UserRepository(_context);

    public IMessageRepository Messages => 
        _messages ??= new MessageRepository(_context);

    public IGroupRepository Groups => 
        _groups ??= new GroupRepository(_context);

    public IDirectMessageRepository DirectMessages => 
        _directMessages ??= new DirectMessageRepository(_context);

    public IConnectionRepository Connections => 
        _connections ??= new ConnectionRepository(_context);

    public IRepository<T> Repository<T>() where T : BaseEntity
    {
        var type = typeof(T);
        if (!_repositories.ContainsKey(type))
        {
            var repositoryInstance = new Repository<T>(_context);
            _repositories.Add(type, repositoryInstance);
        }
        return (IRepository<T>)_repositories[type];
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
