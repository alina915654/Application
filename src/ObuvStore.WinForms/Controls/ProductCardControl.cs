using System;
using System.Drawing;
using System.Windows.Forms;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;

namespace ObuvStore.WinForms.Controls;

internal sealed class ProductCardControl : UserControl
{
    private readonly PictureBox _pictureBox;
    private readonly Label _titleLabel;
    private readonly Label _categoryLabel;
    private readonly Label _descriptionLabel;
    private readonly Label _metaLabel;
    private readonly Label _stockLabel;
    private readonly Label _oldPriceLabel;
    private readonly Label _newPriceLabel;
    private readonly Button _editButton;
    private readonly Button _deleteButton;

    public ProductCardControl()
    {
        BorderStyle = BorderStyle.FixedSingle;
        Margin = new Padding(0, 0, 0, 12);
        Padding = new Padding(12);
        Height = 190;

        var root = new TableLayoutPanel
        {
            ColumnCount = 3,
            Dock = DockStyle.Fill,
            RowCount = 1
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));

        _pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White
        };

        var infoPanel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 7,
            Padding = new Padding(12, 0, 12, 0)
        };

        _titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Times New Roman", 14F, FontStyle.Bold, GraphicsUnit.Point)
        };
        _categoryLabel = new Label { AutoSize = true };
        _descriptionLabel = new Label
        {
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            MaximumSize = new Size(0, 64)
        };
        _metaLabel = new Label { AutoSize = true };
        _stockLabel = new Label { AutoSize = true };
        _oldPriceLabel = new Label { AutoSize = true };
        _newPriceLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Times New Roman", 12F, FontStyle.Bold, GraphicsUnit.Point)
        };

        infoPanel.Controls.Add(_titleLabel, 0, 0);
        infoPanel.Controls.Add(_categoryLabel, 0, 1);
        infoPanel.Controls.Add(_descriptionLabel, 0, 2);
        infoPanel.Controls.Add(_metaLabel, 0, 3);
        infoPanel.Controls.Add(_stockLabel, 0, 4);
        infoPanel.Controls.Add(_oldPriceLabel, 0, 5);
        infoPanel.Controls.Add(_newPriceLabel, 0, 6);

        var actionsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        _editButton = new Button
        {
            Text = "Изменить",
            Width = 120,
            Height = 34,
            BackColor = AppColors.Accent,
            FlatStyle = FlatStyle.Flat
        };
        _deleteButton = new Button
        {
            Text = "Удалить",
            Width = 120,
            Height = 34,
            BackColor = AppColors.SecondaryBackground,
            FlatStyle = FlatStyle.Flat
        };

        _editButton.Click += (_, __) => EditRequested?.Invoke(this, EventArgs.Empty);
        _deleteButton.Click += (_, __) => DeleteRequested?.Invoke(this, EventArgs.Empty);

        actionsPanel.Controls.Add(_editButton);
        actionsPanel.Controls.Add(_deleteButton);

        root.Controls.Add(_pictureBox, 0, 0);
        root.Controls.Add(infoPanel, 1, 0);
        root.Controls.Add(actionsPanel, 2, 0);
        Controls.Add(root);
    }

    public ProductListItem? Product { get; private set; }

    public event EventHandler? EditRequested;

    public event EventHandler? DeleteRequested;

    public void Bind(ProductListItem item, bool allowEdit)
    {
        Product = item;
        _titleLabel.Text = item.ProductName + " [" + item.Article + "]";
        _categoryLabel.Text = "Категория: " + item.CategoryName;
        _descriptionLabel.Text = item.Description;
        _metaLabel.Text = "Производитель: " + item.ManufacturerName + " | Поставщик: " + item.SupplierName;
        _stockLabel.Text = "На складе: " + item.StockQuantity + " " + item.UnitName;
        _pictureBox.Image = LoadImage(AppPaths.ResolveImagePath(item.ImagePath));

        if (item.DiscountPercent > 0)
        {
            _oldPriceLabel.Visible = true;
            _oldPriceLabel.Text = "Цена: " + item.Price.ToString("0.00") + " руб.";
            _oldPriceLabel.Font = new Font("Times New Roman", 11F, FontStyle.Strikeout, GraphicsUnit.Point);
            _oldPriceLabel.ForeColor = Color.Red;
            _newPriceLabel.Text = "Итоговая цена: " + item.DiscountedPrice.ToString("0.00") + " руб. (" + item.DiscountPercent.ToString("0.##") + "%)";
            _newPriceLabel.ForeColor = Color.Black;
        }
        else
        {
            _oldPriceLabel.Visible = false;
            _newPriceLabel.Text = "Цена: " + item.Price.ToString("0.00") + " руб.";
        }

        if (item.StockQuantity <= 0)
        {
            BackColor = AppColors.OutOfStock;
        }
        else if (item.DiscountPercent > 15)
        {
            BackColor = AppColors.DiscountHighlight;
        }
        else
        {
            BackColor = AppColors.PrimaryBackground;
        }

        _editButton.Visible = allowEdit;
        _deleteButton.Visible = allowEdit;
    }

    private static Image LoadImage(string path)
    {
        using (var image = Image.FromFile(path))
        {
            return new Bitmap(image);
        }
    }
}
