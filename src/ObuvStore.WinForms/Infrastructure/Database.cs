using System;
using System.IO;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace ObuvStore.WinForms.Infrastructure;

internal static class Database
{
    private static string? _connectionString;

    public static string ConnectionString
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_connectionString))
            {
                return _connectionString;
            }

            var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(settingsPath))
            {
                throw new InvalidOperationException("Не найден файл appsettings.json со строкой подключения.");
            }

            using (var stream = File.OpenRead(settingsPath))
            using (var document = JsonDocument.Parse(stream))
            {
                _connectionString = document.RootElement
                    .GetProperty("ConnectionStrings")
                    .GetProperty("ObuvStoreDb")
                    .GetString();
            }

            return _connectionString ?? throw new InvalidOperationException("Не удалось прочитать строку подключения ObuvStoreDb.");
        }
    }

    public static SqlConnection CreateConnection()
    {
        return new SqlConnection(ConnectionString);
    }
}
