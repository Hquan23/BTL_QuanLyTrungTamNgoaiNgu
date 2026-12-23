using Model.Authentication;

namespace DAL.Authentication;

public interface IAccountRepository
{
    Task<UserAccount?> FindByUsernameAsync(string username, CancellationToken cancellationToken);
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<UserAccount?> FindByIdAsync(long id, CancellationToken cancellationToken);
    Task<UserAccount?> CreateStudentAsync(UserAccount account, CancellationToken cancellationToken);
    Task<bool> UpdatePasswordHashAsync(long id, string previousHash, string passwordHash, CancellationToken cancellationToken);
    Task<bool> SaveResetTokenAsync(long id, Guid securityStamp, string tokenHash, DateTimeOffset expiresAt, CancellationToken cancellationToken);
    Task<bool> ResetPasswordAsync(string tokenHash, string passwordHash, DateTimeOffset now, CancellationToken cancellationToken);
    Task RevokeSessionsAsync(long id, CancellationToken cancellationToken);
}
