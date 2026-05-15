using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Common.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<RefreshToken> RefreshTokens { get; }
    IRepository<UserSession> Sessions { get; }
    IRepository<EmailVerification> EmailVerifications { get; }
    IRepository<ChatMessage> ChatMessages { get; }
    IRepository<ChatRoom> ChatRooms { get; }
    IRepository<ChatRoomMember> ChatRoomMembers { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<ActivityLog> ActivityLogs { get; }
    IRepository<FileUpload> FileUploads { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
