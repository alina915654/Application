using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;

namespace ObuvStore.WinForms.Repositories;

internal sealed class OrderRepository
{
    public List<OrderListItem> GetOrders()
    {
        const string sql = @"
SELECT
    o.OrderId,
    o.OrderDate,
    o.DeliveryDate,
    pp.Address + N' (' + pp.PostalCode + N')' AS PickupPointAddress,
    u.FullName AS CustomerName,
    o.ReceiptCode,
    os.Name AS StatusName,
    STUFF((
        SELECT
            N', ' + p.Article + N' x' + CAST(oi2.Quantity AS nvarchar(10))
        FROM dbo.OrderItems AS oi2
        INNER JOIN dbo.Products AS p ON p.ProductId = oi2.ProductId
        WHERE oi2.OrderId = o.OrderId
        FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'') AS ItemsSummary
FROM dbo.Orders AS o
INNER JOIN dbo.PickupPoints AS pp ON pp.PickupPointId = o.PickupPointId
INNER JOIN dbo.OrderStatuses AS os ON os.StatusId = o.StatusId
LEFT JOIN dbo.AppUsers AS u ON u.UserId = o.CustomerUserId
ORDER BY o.OrderId;";

        var items = new List<OrderListItem>();
        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            connection.Open();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new OrderListItem
                    {
                        OrderId = Convert.ToInt32(reader["OrderId"]),
                        OrderDate = Convert.ToDateTime(reader["OrderDate"]),
                        DeliveryDate = Convert.ToDateTime(reader["DeliveryDate"]),
                        PickupPointAddress = Convert.ToString(reader["PickupPointAddress"]) ?? string.Empty,
                        CustomerName = reader["CustomerName"] == DBNull.Value ? null : Convert.ToString(reader["CustomerName"]),
                        ReceiptCode = Convert.ToString(reader["ReceiptCode"]) ?? string.Empty,
                        StatusName = Convert.ToString(reader["StatusName"]) ?? string.Empty,
                        ItemsSummary = Convert.ToString(reader["ItemsSummary"]) ?? string.Empty
                    });
                }
            }
        }

        return items;
    }

    public OrderEditModel GetOrder(int orderId)
    {
        const string orderSql = @"
SELECT
    o.OrderId,
    o.CustomerUserId,
    u.FullName AS CustomerName,
    o.PickupPointId,
    o.StatusId,
    o.OrderDate,
    o.DeliveryDate,
    o.ReceiptCode
FROM dbo.Orders AS o
LEFT JOIN dbo.AppUsers AS u ON u.UserId = o.CustomerUserId
WHERE o.OrderId = @OrderId;";

        const string itemSql = @"
SELECT
    oi.OrderItemId,
    oi.ProductId,
    p.Article,
    oi.Quantity
FROM dbo.OrderItems AS oi
INNER JOIN dbo.Products AS p ON p.ProductId = oi.ProductId
WHERE oi.OrderId = @OrderId
ORDER BY oi.OrderItemId;";

        var model = new OrderEditModel();
        using (var connection = Database.CreateConnection())
        {
            connection.Open();
            using (var command = new SqlCommand(orderSql, connection))
            {
                command.Parameters.AddWithValue("@OrderId", orderId);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        throw new InvalidOperationException("Заказ не найден.");
                    }

                    model.OrderId = Convert.ToInt32(reader["OrderId"]);
                    model.CustomerUserId = reader["CustomerUserId"] == DBNull.Value
                        ? (int?)null
                        : Convert.ToInt32(reader["CustomerUserId"]);
                    model.CustomerName = reader["CustomerName"] == DBNull.Value ? null : Convert.ToString(reader["CustomerName"]);
                    model.PickupPointId = Convert.ToInt32(reader["PickupPointId"]);
                    model.StatusId = Convert.ToInt32(reader["StatusId"]);
                    model.OrderDate = Convert.ToDateTime(reader["OrderDate"]);
                    model.DeliveryDate = Convert.ToDateTime(reader["DeliveryDate"]);
                    model.ReceiptCode = Convert.ToString(reader["ReceiptCode"]) ?? string.Empty;
                }
            }

            using (var itemCommand = new SqlCommand(itemSql, connection))
            {
                itemCommand.Parameters.AddWithValue("@OrderId", orderId);
                using (var reader = itemCommand.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        model.Items.Add(new OrderLineEditModel
                        {
                            OrderItemId = Convert.ToInt32(reader["OrderItemId"]),
                            ProductId = Convert.ToInt32(reader["ProductId"]),
                            Article = Convert.ToString(reader["Article"]) ?? string.Empty,
                            Quantity = Convert.ToInt32(reader["Quantity"])
                        });
                    }
                }
            }
        }

        return model;
    }

    public int GetNextOrderId()
    {
        return GetNextId("dbo.Orders", "OrderId");
    }

    public string GetNextReceiptCode()
    {
        const string sql = "SELECT ISNULL(MAX(CAST(ReceiptCode AS int)), 900) + 1 FROM dbo.Orders WHERE ISNUMERIC(ReceiptCode) = 1;";
        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            connection.Open();
            return Convert.ToString(command.ExecuteScalar()) ?? "901";
        }
    }

    public void SaveOrder(OrderEditModel model)
    {
        using (var connection = Database.CreateConnection())
        {
            connection.Open();
            using (var transaction = connection.BeginTransaction())
            {
                if (OrderExists(connection, transaction, model.OrderId))
                {
                    const string updateSql = @"
UPDATE dbo.Orders
SET
    CustomerUserId = @CustomerUserId,
    PickupPointId = @PickupPointId,
    StatusId = @StatusId,
    OrderDate = @OrderDate,
    DeliveryDate = @DeliveryDate,
    ReceiptCode = @ReceiptCode
WHERE OrderId = @OrderId;";

                    using (var command = new SqlCommand(updateSql, connection, transaction))
                    {
                        FillOrderParameters(command, model);
                        command.ExecuteNonQuery();
                    }

                    using (var deleteItemsCommand = new SqlCommand("DELETE FROM dbo.OrderItems WHERE OrderId = @OrderId;", connection, transaction))
                    {
                        deleteItemsCommand.Parameters.AddWithValue("@OrderId", model.OrderId);
                        deleteItemsCommand.ExecuteNonQuery();
                    }
                }
                else
                {
                    const string insertSql = @"
INSERT INTO dbo.Orders
(
    OrderId,
    CustomerUserId,
    PickupPointId,
    StatusId,
    OrderDate,
    DeliveryDate,
    ReceiptCode
)
VALUES
(
    @OrderId,
    @CustomerUserId,
    @PickupPointId,
    @StatusId,
    @OrderDate,
    @DeliveryDate,
    @ReceiptCode
);";

                    using (var command = new SqlCommand(insertSql, connection, transaction))
                    {
                        FillOrderParameters(command, model);
                        command.ExecuteNonQuery();
                    }
                }

                var nextItemId = GetNextId(connection, transaction, "dbo.OrderItems", "OrderItemId");
                const string insertItemSql = @"
INSERT INTO dbo.OrderItems (OrderItemId, OrderId, ProductId, Quantity)
VALUES (@OrderItemId, @OrderId, @ProductId, @Quantity);";

                foreach (var item in model.Items)
                {
                    using (var command = new SqlCommand(insertItemSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@OrderItemId", nextItemId++);
                        command.Parameters.AddWithValue("@OrderId", model.OrderId);
                        command.Parameters.AddWithValue("@ProductId", item.ProductId);
                        command.Parameters.AddWithValue("@Quantity", item.Quantity);
                        command.ExecuteNonQuery();
                    }
                }

                transaction.Commit();
            }
        }
    }

    public void DeleteOrder(int orderId)
    {
        using (var connection = Database.CreateConnection())
        {
            connection.Open();
            using (var transaction = connection.BeginTransaction())
            {
                using (var deleteItemsCommand = new SqlCommand("DELETE FROM dbo.OrderItems WHERE OrderId = @OrderId;", connection, transaction))
                {
                    deleteItemsCommand.Parameters.AddWithValue("@OrderId", orderId);
                    deleteItemsCommand.ExecuteNonQuery();
                }

                using (var deleteOrderCommand = new SqlCommand("DELETE FROM dbo.Orders WHERE OrderId = @OrderId;", connection, transaction))
                {
                    deleteOrderCommand.Parameters.AddWithValue("@OrderId", orderId);
                    deleteOrderCommand.ExecuteNonQuery();
                }

                transaction.Commit();
            }
        }
    }

    private static void FillOrderParameters(SqlCommand command, OrderEditModel model)
    {
        command.Parameters.AddWithValue("@OrderId", model.OrderId);
        command.Parameters.Add("@CustomerUserId", SqlDbType.Int).Value = model.CustomerUserId.HasValue
            ? (object)model.CustomerUserId.Value
            : DBNull.Value;
        command.Parameters.AddWithValue("@PickupPointId", model.PickupPointId);
        command.Parameters.AddWithValue("@StatusId", model.StatusId);
        command.Parameters.AddWithValue("@OrderDate", model.OrderDate.Date);
        command.Parameters.AddWithValue("@DeliveryDate", model.DeliveryDate.Date);
        command.Parameters.AddWithValue("@ReceiptCode", model.ReceiptCode);
    }

    private static bool OrderExists(SqlConnection connection, SqlTransaction transaction, int orderId)
    {
        using (var command = new SqlCommand("SELECT COUNT(1) FROM dbo.Orders WHERE OrderId = @OrderId;", connection, transaction))
        {
            command.Parameters.AddWithValue("@OrderId", orderId);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }
    }

    private static int GetNextId(string tableName, string idColumn)
    {
        using (var connection = Database.CreateConnection())
        {
            connection.Open();
            return GetNextId(connection, null, tableName, idColumn);
        }
    }

    private static int GetNextId(SqlConnection connection, SqlTransaction? transaction, string tableName, string idColumn)
    {
        var sql = $"SELECT ISNULL(MAX({idColumn}), 0) + 1 FROM {tableName};";
        using (var command = new SqlCommand(sql, connection, transaction))
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
    }
}
