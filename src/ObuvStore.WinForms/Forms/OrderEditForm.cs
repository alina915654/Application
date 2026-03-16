using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using ObuvStore.WinForms.Models;
using ObuvStore.WinForms.Repositories;

namespace ObuvStore.WinForms.Forms;

internal sealed class OrderEditForm : BaseForm
{
    private readonly int? _orderId;
    private readonly OrderRepository _orderRepository;
    private readonly LookupRepository _lookupRepository;
    private readonly ProductRepository _productRepository;
    private Label _orderIdLabel = null!;
    private TextBox _receiptCodeTextBox = null!;
    private ComboBox _customerComboBox = null!;
    private ComboBox _pickupPointComboBox = null!;
    private ComboBox _statusComboBox = null!;
    private DateTimePicker _orderDatePicker = null!;
    private DateTimePicker _deliveryDatePicker = null!;
    private DataGridView _itemsGrid = null!;
    private readonly BindingList<OrderLineRow> _itemRows;

    public OrderEditForm(int? orderId)
    {
        _orderId = orderId;
        _orderRepository = new OrderRepository();
        _lookupRepository = new LookupRepository();
        _productRepository = new ProductRepository();
        _itemRows = new BindingList<OrderLineRow>();

        Text = orderId.HasValue ? "Редактирование заказа" : "Добавление заказа";
        Width = 1080;
        Height = 760;

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 3,
            Padding = new Padding(16)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var formTable = new TableLayoutPanel
        {
            ColumnCount = 4,
            Dock = DockStyle.Top,
            AutoSize = true
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180F));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180F));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        _orderIdLabel = AddLabelValueRow(formTable, 0, "Номер заказа");
        _receiptCodeTextBox = AddReadOnlyTextBoxRow(formTable, 1, "Код получения");
        _customerComboBox = AddComboBoxRow(formTable, 2, "Пользователь");
        _pickupPointComboBox = AddComboBoxRow(formTable, 3, "Пункт выдачи");
        _statusComboBox = AddComboBoxRow(formTable, 4, "Статус заказа");
        _orderDatePicker = AddDateTimeRow(formTable, 5, "Дата заказа");
        _deliveryDatePicker = AddDateTimeRow(formTable, 6, "Дата выдачи");

        var itemsPanel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        itemsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        itemsPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var itemButtons = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill
        };
        var addItemButton = CreateAccentButton("Добавить позицию");
        addItemButton.Click += (_, __) => _itemRows.Add(new OrderLineRow { Quantity = 1 });
        var removeItemButton = new Button
        {
            Text = "Удалить позицию",
            Width = 140,
            Height = 36
        };
        removeItemButton.Click += (_, __) => RemoveSelectedRow();
        itemButtons.Controls.Add(addItemButton);
        itemButtons.Controls.Add(removeItemButton);

        _itemsGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            DataSource = _itemRows
        };

        var productColumn = new DataGridViewComboBoxColumn
        {
            DataPropertyName = "ProductId",
            HeaderText = "Артикул",
            DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
            DisplayMember = "Name",
            ValueMember = "Id",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        };
        var quantityColumn = new DataGridViewTextBoxColumn
        {
            DataPropertyName = "Quantity",
            HeaderText = "Количество",
            Width = 120
        };
        _itemsGrid.Columns.Add(productColumn);
        _itemsGrid.Columns.Add(quantityColumn);

        itemsPanel.Controls.Add(itemButtons, 0, 0);
        itemsPanel.Controls.Add(_itemsGrid, 0, 1);

        var footerPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };
        var saveButton = CreateAccentButton("Сохранить");
        saveButton.Click += SaveButton_Click;
        var cancelButton = new Button
        {
            Text = "Отмена",
            Width = 120,
            Height = 36
        };
        cancelButton.Click += (_, __) => Close();
        footerPanel.Controls.Add(saveButton);
        footerPanel.Controls.Add(cancelButton);

        root.Controls.Add(formTable, 0, 0);
        root.Controls.Add(itemsPanel, 0, 1);
        root.Controls.Add(footerPanel, 0, 2);
        Controls.Add(root);

        Load += OrderEditForm_Load;
    }

    private void OrderEditForm_Load(object? sender, EventArgs e)
    {
        var users = _lookupRepository.GetUsers();
        var pickupPoints = _lookupRepository.GetPickupPoints();
        var statuses = _lookupRepository.GetStatuses();
        var products = _productRepository.GetProductOptions();

        _customerComboBox.DataSource = users;
        _pickupPointComboBox.DataSource = pickupPoints;
        _statusComboBox.DataSource = statuses;

        var productColumn = (DataGridViewComboBoxColumn)_itemsGrid.Columns[0];
        productColumn.DataSource = products;

        if (_orderId.HasValue)
        {
            var order = _orderRepository.GetOrder(_orderId.Value);
            _orderIdLabel.Text = order.OrderId.ToString();
            _receiptCodeTextBox.Text = order.ReceiptCode;
            SelectLookup(_customerComboBox, order.CustomerUserId ?? 0);
            SelectLookup(_pickupPointComboBox, order.PickupPointId);
            SelectLookup(_statusComboBox, order.StatusId);
            _orderDatePicker.Value = order.OrderDate;
            _deliveryDatePicker.Value = order.DeliveryDate;

            foreach (var item in order.Items)
            {
                _itemRows.Add(new OrderLineRow
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity
                });
            }
        }
        else
        {
            _orderIdLabel.Text = _orderRepository.GetNextOrderId().ToString();
            _receiptCodeTextBox.Text = _orderRepository.GetNextReceiptCode();
            _orderDatePicker.Value = DateTime.Today;
            _deliveryDatePicker.Value = DateTime.Today.AddDays(1);

            if (_pickupPointComboBox.Items.Count > 0)
            {
                _pickupPointComboBox.SelectedIndex = 0;
            }

            if (_statusComboBox.Items.Count > 0)
            {
                _statusComboBox.SelectedIndex = 0;
            }

            if (_customerComboBox.Items.Count > 0)
            {
                _customerComboBox.SelectedIndex = 0;
            }

            _itemRows.Add(new OrderLineRow { Quantity = 1 });
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_deliveryDatePicker.Value.Date < _orderDatePicker.Value.Date)
            {
                throw new InvalidOperationException("Дата выдачи не может быть раньше даты заказа.");
            }

            var lines = _itemRows
                .Where(item => item.ProductId > 0 && item.Quantity > 0)
                .GroupBy(item => item.ProductId)
                .Select(group => new OrderLineEditModel
                {
                    ProductId = group.Key,
                    Quantity = group.Sum(x => x.Quantity)
                })
                .ToList();

            if (lines.Count == 0)
            {
                throw new InvalidOperationException("Добавьте хотя бы одну позицию заказа.");
            }

            var customer = _customerComboBox.SelectedItem as LookupItem;
            var pickupPoint = _pickupPointComboBox.SelectedItem as LookupItem
                ?? throw new InvalidOperationException("Выберите пункт выдачи.");
            var status = _statusComboBox.SelectedItem as LookupItem
                ?? throw new InvalidOperationException("Выберите статус заказа.");
            var order = new OrderEditModel
            {
                OrderId = int.Parse(_orderIdLabel.Text),
                CustomerUserId = customer?.Id,
                PickupPointId = pickupPoint.Id,
                StatusId = status.Id,
                OrderDate = _orderDatePicker.Value.Date,
                DeliveryDate = _deliveryDatePicker.Value.Date,
                ReceiptCode = _receiptCodeTextBox.Text.Trim(),
                Items = lines
            };

            _orderRepository.SaveOrder(order);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Ошибка сохранения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void RemoveSelectedRow()
    {
        if (_itemsGrid.CurrentRow?.DataBoundItem is OrderLineRow row)
        {
            _itemRows.Remove(row);
        }
    }

    private static Label AddLabelValueRow(TableLayoutPanel table, int rowIndex, string title)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = title }, 0, rowIndex);
        var label = new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8) };
        table.Controls.Add(label, 1, rowIndex);
        return label;
    }

    private static TextBox AddReadOnlyTextBoxRow(TableLayoutPanel table, int rowIndex, string title)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = title }, 2, rowIndex);
        var textBox = new TextBox { Dock = DockStyle.Fill, ReadOnly = true };
        table.Controls.Add(textBox, 3, rowIndex);
        return textBox;
    }

    private static ComboBox AddComboBoxRow(TableLayoutPanel table, int rowIndex, string title)
    {
        EnsureRow(table, rowIndex);
        var column = rowIndex % 2 == 0 ? 0 : 2;
        var valueColumn = column + 1;
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = title }, column, rowIndex);
        var comboBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        table.Controls.Add(comboBox, valueColumn, rowIndex);
        return comboBox;
    }

    private static DateTimePicker AddDateTimeRow(TableLayoutPanel table, int rowIndex, string title)
    {
        EnsureRow(table, rowIndex);
        var column = rowIndex % 2 == 0 ? 0 : 2;
        var valueColumn = column + 1;
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = title }, column, rowIndex);
        var picker = new DateTimePicker { Dock = DockStyle.Left, Format = DateTimePickerFormat.Short, Width = 180 };
        table.Controls.Add(picker, valueColumn, rowIndex);
        return picker;
    }

    private static void EnsureRow(TableLayoutPanel table, int rowIndex)
    {
        while (table.RowCount <= rowIndex)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowCount++;
        }
    }

    private static void SelectLookup(ComboBox comboBox, int id)
    {
        foreach (LookupItem item in comboBox.Items)
        {
            if (item.Id == id)
            {
                comboBox.SelectedItem = item;
                return;
            }
        }
    }

    private sealed class OrderLineRow
    {
        public int ProductId { get; set; }

        public int Quantity { get; set; }
    }
}
