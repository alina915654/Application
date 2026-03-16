using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using ObuvStore.WinForms.Controls;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;
using ObuvStore.WinForms.Repositories;

namespace ObuvStore.WinForms.Forms;

internal sealed class ProductListForm : BaseForm
{
    private readonly CurrentUser _currentUser;
    private readonly ProductRepository _productRepository;
    private readonly LookupRepository _lookupRepository;
    private TextBox _searchTextBox = null!;
    private ComboBox _supplierComboBox = null!;
    private ComboBox _sortComboBox = null!;
    private readonly FlowLayoutPanel _cardsPanel;
    private Label _countLabel = null!;

    public ProductListForm(CurrentUser currentUser)
    {
        _currentUser = currentUser;
        _productRepository = new ProductRepository();
        _lookupRepository = new LookupRepository();

        Text = "ООО «Обувь» - каталог товаров";
        Width = 1280;
        Height = 820;

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 3,
            Padding = new Padding(16)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(BuildHeaderPanel(), 0, 0);
        root.Controls.Add(BuildFiltersPanel(), 0, 1);

        _cardsPanel = new FlowLayoutPanel
        {
            AutoScroll = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 12, 0, 0)
        };
        _cardsPanel.Resize += (_, __) => ResizeCards();

        root.Controls.Add(_cardsPanel, 0, 2);
        Controls.Add(root);

        Shown += (_, __) => LoadData();
    }

    private Control BuildHeaderPanel()
    {
        var header = new TableLayoutPanel
        {
            ColumnCount = 4,
            Dock = DockStyle.Top,
            Height = 120,
            BackColor = AppColors.SecondaryBackground,
            Padding = new Padding(12)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var logo = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom
        };
        try
        {
            using (var image = Image.FromFile(AppPaths.LogoPath))
            {
                logo.Image = new Bitmap(image);
            }
        }
        catch
        {
            logo.Image = null;
        }

        var titlePanel = new Panel { Dock = DockStyle.Fill };
        var titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Times New Roman", 22F, FontStyle.Bold, GraphicsUnit.Point),
            Location = new Point(0, 16),
            Text = "Каталог товаров"
        };
        var roleLabel = new Label
        {
            AutoSize = true,
            Location = new Point(0, 60),
            Text = "Пользователь: " + _currentUser.FullName
        };
        _countLabel = new Label
        {
            AutoSize = true,
            Location = new Point(0, 84),
            Text = "Товаров: 0"
        };
        titlePanel.Controls.Add(titleLabel);
        titlePanel.Controls.Add(roleLabel);
        titlePanel.Controls.Add(_countLabel);

        var buttonsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };

        if (_currentUser.CanViewOrders)
        {
            var ordersButton = CreateAccentButton("Заказы");
            ordersButton.Click += (_, __) => OpenOrders();
            buttonsPanel.Controls.Add(ordersButton);
        }

        if (_currentUser.CanManageProducts)
        {
            var addButton = CreateAccentButton("Добавить товар");
            addButton.Click += (_, __) => OpenProductEditor(null);
            buttonsPanel.Controls.Add(addButton);
        }

        var closeButton = new Button
        {
            Text = "Выход",
            Width = 120,
            Height = 36,
            BackColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        closeButton.Click += (_, __) => Close();
        buttonsPanel.Controls.Add(closeButton);

        header.Controls.Add(logo, 0, 0);
        header.Controls.Add(titlePanel, 1, 0);
        header.Controls.Add(buttonsPanel, 2, 0);
        return header;
    }

    private Control BuildFiltersPanel()
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 6,
            Dock = DockStyle.Top,
            Height = 72,
            Padding = new Padding(0, 12, 0, 0)
        };

        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));

        panel.Controls.Add(new Label { AutoSize = true, Text = "Поиск", Anchor = AnchorStyles.Left, Margin = new Padding(0, 10, 8, 0) }, 0, 0);
        _searchTextBox = new TextBox { Dock = DockStyle.Fill };
        _searchTextBox.TextChanged += (_, __) => LoadProducts();
        panel.Controls.Add(_searchTextBox, 1, 0);

        panel.Controls.Add(new Label { AutoSize = true, Text = "Поставщик", Anchor = AnchorStyles.Left, Margin = new Padding(16, 10, 8, 0) }, 2, 0);
        _supplierComboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _supplierComboBox.SelectedIndexChanged += (_, __) => LoadProducts();
        panel.Controls.Add(_supplierComboBox, 3, 0);

        panel.Controls.Add(new Label { AutoSize = true, Text = "Сортировка", Anchor = AnchorStyles.Left, Margin = new Padding(16, 10, 8, 0) }, 4, 0);
        _sortComboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _sortComboBox.Items.AddRange(new object[]
        {
            "Без сортировки",
            "По количеству (возрастание)",
            "По количеству (убывание)"
        });
        _sortComboBox.SelectedIndex = 0;
        _sortComboBox.SelectedIndexChanged += (_, __) => LoadProducts();
        panel.Controls.Add(_sortComboBox, 5, 0);

        panel.Visible = _currentUser.CanFilterProducts;
        return panel;
    }

    private void LoadData()
    {
        try
        {
            if (_currentUser.CanFilterProducts)
            {
                _supplierComboBox.DataSource = _lookupRepository.GetSuppliers(true);
            }

            LoadProducts();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message + Environment.NewLine + Environment.NewLine +
                "Проверьте, что база данных создана и заполнена.",
                "Ошибка загрузки данных",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void LoadProducts()
    {
        var supplierId = (_supplierComboBox.SelectedItem as LookupItem)?.Id;
        var sortMode = "Default";
        if (_sortComboBox.SelectedIndex == 1)
        {
            sortMode = "QuantityAsc";
        }
        else if (_sortComboBox.SelectedIndex == 2)
        {
            sortMode = "QuantityDesc";
        }

        var products = _productRepository.GetProducts(
            _currentUser.CanFilterProducts ? _searchTextBox.Text.Trim() : null,
            _currentUser.CanFilterProducts ? supplierId : null,
            _currentUser.CanFilterProducts ? sortMode : "Default");

        _cardsPanel.SuspendLayout();
        _cardsPanel.Controls.Clear();

        foreach (var product in products)
        {
            var card = new ProductCardControl();
            card.Width = Math.Max(840, _cardsPanel.ClientSize.Width - 28);
            card.Bind(product, _currentUser.CanManageProducts);
            card.EditRequested += (_, __) => OpenProductEditor(product.ProductId);
            card.DeleteRequested += (_, __) => DeleteProduct(product.ProductId, product.ProductName);
            _cardsPanel.Controls.Add(card);
        }

        _cardsPanel.ResumeLayout();
        _countLabel.Text = "Товаров: " + products.Count;
    }

    private void ResizeCards()
    {
        foreach (var card in _cardsPanel.Controls.OfType<ProductCardControl>())
        {
            card.Width = Math.Max(840, _cardsPanel.ClientSize.Width - 28);
        }
    }

    private void OpenProductEditor(int? productId)
    {
        using (var form = new ProductEditForm(productId))
        {
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                LoadProducts();
            }
        }
    }

    private void DeleteProduct(int productId, string productName)
    {
        var confirmation = MessageBox.Show(
            "Удалить товар \"" + productName + "\"?",
            "Подтверждение удаления",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
        if (confirmation != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _productRepository.DeleteProduct(productId);
            LoadProducts();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            MessageBox.Show(
                "Товар нельзя удалить, потому что он уже используется в заказе.",
                "Удаление запрещено",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void OpenOrders()
    {
        using (var form = new OrderListForm(_currentUser))
        {
            form.ShowDialog(this);
        }

        LoadProducts();
    }
}
