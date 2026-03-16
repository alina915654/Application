using System;
using System.ComponentModel;
using System.Windows.Forms;
using ObuvStore.WinForms.Models;
using ObuvStore.WinForms.Repositories;

namespace ObuvStore.WinForms.Forms;

internal sealed class OrderListForm : BaseForm
{
    private readonly CurrentUser _currentUser;
    private readonly OrderRepository _orderRepository;
    private readonly DataGridView _grid;

    public OrderListForm(CurrentUser currentUser)
    {
        _currentUser = currentUser;
        _orderRepository = new OrderRepository();

        Text = "Заказы";
        Width = 1200;
        Height = 720;

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 2,
            Padding = new Padding(16)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var buttonsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill
        };

        if (_currentUser.CanManageOrders)
        {
            var addButton = CreateAccentButton("Добавить заказ");
            addButton.Click += (_, __) => OpenEditor(null);
            var editButton = CreateAccentButton("Редактировать");
            editButton.Click += (_, __) => OpenSelectedOrder();
            var deleteButton = new Button
            {
                Text = "Удалить",
                Width = 120,
                Height = 36
            };
            deleteButton.Click += (_, __) => DeleteSelectedOrder();
            buttonsPanel.Controls.Add(addButton);
            buttonsPanel.Controls.Add(editButton);
            buttonsPanel.Controls.Add(deleteButton);
        }

        var closeButton = new Button
        {
            Text = "Закрыть",
            Width = 120,
            Height = 36
        };
        closeButton.Click += (_, __) => Close();
        buttonsPanel.Controls.Add(closeButton);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OrderId", HeaderText = "Номер" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OrderDate", HeaderText = "Дата заказа" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DeliveryDate", HeaderText = "Дата выдачи" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PickupPointAddress", HeaderText = "Пункт выдачи" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "CustomerName", HeaderText = "Пользователь" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ReceiptCode", HeaderText = "Код" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "StatusName", HeaderText = "Статус" });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ItemsSummary", HeaderText = "Товары" });

        root.Controls.Add(buttonsPanel, 0, 0);
        root.Controls.Add(_grid, 0, 1);
        Controls.Add(root);

        Shown += (_, __) => LoadOrders();
    }

    private void LoadOrders()
    {
        var orders = _orderRepository.GetOrders();
        _grid.DataSource = new BindingList<OrderListItem>(orders);
    }

    private void OpenSelectedOrder()
    {
        var selected = GetSelectedOrder();
        if (selected == null)
        {
            MessageBox.Show("Выберите заказ.", "Заказы", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        OpenEditor(selected.OrderId);
    }

    private void OpenEditor(int? orderId)
    {
        using (var form = new OrderEditForm(orderId))
        {
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                LoadOrders();
            }
        }
    }

    private void DeleteSelectedOrder()
    {
        var selected = GetSelectedOrder();
        if (selected == null)
        {
            MessageBox.Show("Выберите заказ.", "Заказы", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var result = MessageBox.Show(
            "Удалить заказ №" + selected.OrderId + "?",
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (result != DialogResult.Yes)
        {
            return;
        }

        _orderRepository.DeleteOrder(selected.OrderId);
        LoadOrders();
    }

    private OrderListItem? GetSelectedOrder()
    {
        return _grid.CurrentRow?.DataBoundItem as OrderListItem;
    }
}
