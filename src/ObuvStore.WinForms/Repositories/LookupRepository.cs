using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;

namespace ObuvStore.WinForms.Repositories;

internal sealed class LookupRepository
{
    public List<LookupItem> GetSuppliers(bool includeAllItem)
    {
        return ReadLookupItems("SELECT SupplierId, Name FROM dbo.Suppliers ORDER BY Name;", includeAllItem, "Все поставщики");
    }

    public List<LookupItem> GetManufacturers()
    {
        return ReadLookupItems("SELECT ManufacturerId, Name FROM dbo.Manufacturers ORDER BY Name;");
    }

    public List<LookupItem> GetCategories()
    {
        return ReadLookupItems("SELECT CategoryId, Name FROM dbo.Categories ORDER BY Name;");
    }

    public List<LookupItem> GetUnits()
    {
        return ReadLookupItems("SELECT UnitId, Name FROM dbo.Units ORDER BY Name;");
    }

    public List<LookupItem> GetStatuses()
    {
        return ReadLookupItems("SELECT StatusId, Name FROM dbo.OrderStatuses ORDER BY Name;");
    }

    public List<LookupItem> GetPickupPoints()
    {
        return ReadLookupItems(
            "SELECT PickupPointId, Address + N' (' + PostalCode + N')' AS Name FROM dbo.PickupPoints ORDER BY PickupPointId;");
    }

    public List<LookupItem> GetUsers()
    {
        return ReadLookupItems("SELECT UserId, FullName AS Name FROM dbo.AppUsers ORDER BY FullName;");
    }

    private static List<LookupItem> ReadLookupItems(string sql, bool includeAllItem = false, string allText = "Все")
    {
        var items = new List<LookupItem>();
        if (includeAllItem)
        {
            items.Add(new LookupItem(0, allText));
        }

        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            connection.Open();

            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new LookupItem(
                        Convert.ToInt32(reader[0]),
                        Convert.ToString(reader[1]) ?? string.Empty));
                }
            }
        }

        return items;
    }
}
