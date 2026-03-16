namespace ObuvStore.WinForms.Models;

internal sealed class CurrentUser
{
    public static CurrentUser Guest { get; } = new CurrentUser(0, "Гость", RoleType.Guest);

    public CurrentUser(int userId, string fullName, RoleType role)
    {
        UserId = userId;
        FullName = fullName;
        Role = role;
    }

    public int UserId { get; }

    public string FullName { get; }

    public RoleType Role { get; }

    public bool IsGuest => Role == RoleType.Guest;

    public bool CanManageProducts => Role == RoleType.Administrator;

    public bool CanFilterProducts => Role == RoleType.Administrator || Role == RoleType.Manager;

    public bool CanViewOrders => Role == RoleType.Administrator || Role == RoleType.Manager;

    public bool CanManageOrders => Role == RoleType.Administrator;
}
