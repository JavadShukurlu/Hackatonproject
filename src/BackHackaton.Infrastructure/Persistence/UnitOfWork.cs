using Microsoft.EntityFrameworkCore.Storage;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Domain.Entities;
using BackHackaton.Infrastructure.Persistence.Repositories;

namespace BackHackaton.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private IDbContextTransaction? _transaction;

    public IRepository<RefreshToken> RefreshTokens { get; }
    public IRepository<UserSession> Sessions { get; }
    public IRepository<EmailVerification> EmailVerifications { get; }
    public IRepository<ChatMessage> ChatMessages { get; }
    public IRepository<ChatRoom> ChatRooms { get; }
    public IRepository<ChatRoomMember> ChatRoomMembers { get; }
    public IRepository<Notification> Notifications { get; }
    public IRepository<ActivityLog> ActivityLogs { get; }
    public IRepository<FileUpload> FileUploads { get; }

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        RefreshTokens = new GenericRepository<RefreshToken>(context);
        Sessions = new GenericRepository<UserSession>(context);
        EmailVerifications = new GenericRepository<EmailVerification>(context);
        ChatMessages = new GenericRepository<ChatMessage>(context);
        ChatRooms = new GenericRepository<ChatRoom>(context);
        ChatRoomMembers = new GenericRepository<ChatRoomMember>(context);
        Notifications = new GenericRepository<Notification>(context);
        ActivityLogs = new GenericRepository<ActivityLog>(context);
        FileUploads = new GenericRepository<FileUpload>(context);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        => _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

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
