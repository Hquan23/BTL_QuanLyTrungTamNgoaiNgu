namespace Model.Authentication;

public sealed class UserAccount
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = RoleNames.Student;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();

    public UserInfo ToUserInfo() => new(Id, Username, Email, FullName, Role);
}
