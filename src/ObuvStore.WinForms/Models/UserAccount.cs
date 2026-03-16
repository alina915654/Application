namespace ObuvStore.WinForms.Models;

internal sealed class UserAccount
{
    public int UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Login { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public RoleType Role { get; set; }
}
