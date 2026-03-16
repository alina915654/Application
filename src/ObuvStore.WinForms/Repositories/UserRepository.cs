using System;
using Microsoft.Data.SqlClient;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;

namespace ObuvStore.WinForms.Repositories;

internal sealed class UserRepository
{
    public CurrentUser? Authenticate(string login, string password)
    {
        const string sql = @"
SELECT
    u.UserId,
    u.FullName,
    r.Name AS RoleName
FROM dbo.AppUsers AS u
INNER JOIN dbo.Roles AS r ON r.RoleId = u.RoleId
WHERE u.Login = @Login AND u.[Password] = @Password;";

        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            command.Parameters.AddWithValue("@Login", login);
            command.Parameters.AddWithValue("@Password", password);

            connection.Open();

            using (var reader = command.ExecuteReader())
            {
                if (!reader.Read())
                {
                    return null;
                }

                return new CurrentUser(
                    Convert.ToInt32(reader["UserId"]),
                    Convert.ToString(reader["FullName"]) ?? string.Empty,
                    ParseRole(Convert.ToString(reader["RoleName"])));
            }
        }
    }

    private static RoleType ParseRole(string? roleName)
    {
        switch (roleName)
        {
            case "Администратор":
                return RoleType.Administrator;
            case "Менеджер":
                return RoleType.Manager;
            case "Авторизированный клиент":
                return RoleType.AuthorizedClient;
            default:
                return RoleType.Guest;
        }
    }
}
