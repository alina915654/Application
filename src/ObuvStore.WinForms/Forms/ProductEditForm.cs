using System;
using System.Drawing;
using System.Windows.Forms;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;
using ObuvStore.WinForms.Repositories;
using ObuvStore.WinForms.Services;

namespace ObuvStore.WinForms.Forms;

internal sealed class ProductEditForm : BaseForm
{
    private readonly int? _productId;
    private readonly ProductRepository _productRepository;
    private readonly LookupRepository _lookupRepository;
    private readonly ImageStorageService _imageStorageService;
    private TextBox _articleTextBox = null!;
    private TextBox _nameTextBox = null!;
    private ComboBox _categoryComboBox = null!;
    private TextBox _descriptionTextBox = null!;
    private ComboBox _manufacturerComboBox = null!;
    private TextBox _supplierTextBox = null!;
    private ComboBox _unitComboBox = null!;
    private NumericUpDown _priceNumeric = null!;
    private NumericUpDown _quantityNumeric = null!;
    private NumericUpDown _discountNumeric = null!;
    private Label _idValueLabel = null!;
    private PictureBox _pictureBox = null!;
    private string? _currentImagePath;
    private string? _selectedImagePath;

    public ProductEditForm(int? productId)
    {
        _productId = productId;
        _productRepository = new ProductRepository();
        _lookupRepository = new LookupRepository();
        _imageStorageService = new ImageStorageService();

        Text = productId.HasValue ? "Редактирование товара" : "Добавление товара";
        Width = 1040;
        Height = 760;

        var root = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(16)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));

        var formTable = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220F));
        formTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _idValueLabel = AddRow(formTable, 0, "ID товара");
        _articleTextBox = AddTextBoxRow(formTable, 1, "Артикул");
        _nameTextBox = AddTextBoxRow(formTable, 2, "Наименование товара");
        _categoryComboBox = AddComboRow(formTable, 3, "Категория товара");
        _descriptionTextBox = AddMultilineTextBoxRow(formTable, 4, "Описание товара");
        _manufacturerComboBox = AddComboRow(formTable, 5, "Производитель");
        _supplierTextBox = AddTextBoxRow(formTable, 6, "Поставщик");
        _priceNumeric = AddNumericRow(formTable, 7, "Цена", 2, 0, 1000000);
        _unitComboBox = AddComboRow(formTable, 8, "Единица измерения");
        _quantityNumeric = AddNumericRow(formTable, 9, "Количество на складе", 0, 0, 100000);
        _discountNumeric = AddNumericRow(formTable, 10, "Действующая скидка", 2, 0, 100);

        var rightPanel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 4
        };
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        rightPanel.Controls.Add(CreateSectionLabel("Фото товара"), 0, 0);
        _pictureBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White
        };
        rightPanel.Controls.Add(_pictureBox, 0, 1);

        var chooseImageButton = CreateAccentButton("Выбрать изображение");
        chooseImageButton.Click += ChooseImageButton_Click;
        rightPanel.Controls.Add(chooseImageButton, 0, 2);

        var buttonsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };
        var saveButton = CreateAccentButton("Сохранить");
        saveButton.Click += SaveButton_Click;
        var cancelButton = new Button
        {
            Text = "Отмена",
            Width = 120,
            Height = 36,
            BackColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        cancelButton.Click += (_, __) => Close();
        buttonsPanel.Controls.Add(saveButton);
        buttonsPanel.Controls.Add(cancelButton);
        rightPanel.Controls.Add(buttonsPanel, 0, 3);

        root.Controls.Add(formTable, 0, 0);
        root.Controls.Add(rightPanel, 1, 0);
        Controls.Add(root);

        Load += ProductEditForm_Load;
    }

    private void ProductEditForm_Load(object? sender, EventArgs e)
    {
        _categoryComboBox.DataSource = _lookupRepository.GetCategories();
        _manufacturerComboBox.DataSource = _lookupRepository.GetManufacturers();
        _unitComboBox.DataSource = _lookupRepository.GetUnits();

        if (_productId.HasValue)
        {
            var model = _productRepository.GetProduct(_productId.Value);
            _idValueLabel.Text = model.ProductId.ToString();
            _articleTextBox.Text = model.Article;
            _nameTextBox.Text = model.ProductName;
            SelectLookupItem(_categoryComboBox, model.CategoryId);
            _descriptionTextBox.Text = model.Description;
            SelectLookupItem(_manufacturerComboBox, model.ManufacturerId);
            _supplierTextBox.Text = model.SupplierName;
            _priceNumeric.Value = model.Price;
            SelectLookupItem(_unitComboBox, model.UnitId);
            _quantityNumeric.Value = model.StockQuantity;
            _discountNumeric.Value = model.DiscountPercent;
            _currentImagePath = model.ImagePath;
        }
        else
        {
            _idValueLabel.Text = _productRepository.GetNextProductId().ToString();
            if (_unitComboBox.Items.Count > 0)
            {
                _unitComboBox.SelectedIndex = 0;
            }
        }

        SetPreview(_currentImagePath);
    }

    private void ChooseImageButton_Click(object? sender, EventArgs e)
    {
        using (var dialog = new OpenFileDialog())
        {
            dialog.Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp";
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _selectedImagePath = dialog.FileName;
                SetPreviewFromAbsolutePath(dialog.FileName);
            }
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        try
        {
            if (_articleTextBox.Text.Trim().Length == 0)
            {
                throw new InvalidOperationException("Артикул не может быть пустым.");
            }

            if (_nameTextBox.Text.Trim().Length == 0)
            {
                throw new InvalidOperationException("Введите наименование товара.");
            }

            if (_supplierTextBox.Text.Trim().Length == 0)
            {
                throw new InvalidOperationException("Введите поставщика.");
            }

            var category = _categoryComboBox.SelectedItem as LookupItem
                ?? throw new InvalidOperationException("Выберите категорию товара.");
            var manufacturer = _manufacturerComboBox.SelectedItem as LookupItem
                ?? throw new InvalidOperationException("Выберите производителя.");
            var unit = _unitComboBox.SelectedItem as LookupItem
                ?? throw new InvalidOperationException("Выберите единицу измерения.");

            var imagePath = _currentImagePath;
            if (!string.IsNullOrWhiteSpace(_selectedImagePath))
            {
                imagePath = _imageStorageService.SaveImage(_selectedImagePath, _articleTextBox.Text.Trim(), _currentImagePath);
            }

            var model = new ProductEditModel
            {
                ProductId = int.Parse(_idValueLabel.Text),
                Article = _articleTextBox.Text.Trim(),
                ProductName = _nameTextBox.Text.Trim(),
                CategoryId = category.Id,
                Description = _descriptionTextBox.Text.Trim(),
                ManufacturerId = manufacturer.Id,
                SupplierName = _supplierTextBox.Text.Trim(),
                Price = _priceNumeric.Value,
                UnitId = unit.Id,
                StockQuantity = (int)_quantityNumeric.Value,
                DiscountPercent = _discountNumeric.Value,
                ImagePath = imagePath
            };

            _productRepository.SaveProduct(model);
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

    private Label AddRow(TableLayoutPanel table, int rowIndex, string labelText)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label
        {
            AutoSize = true,
            Margin = new Padding(0, 10, 8, 8),
            Text = labelText
        }, 0, rowIndex);
        var valueLabel = new Label
        {
            AutoSize = true,
            Margin = new Padding(0, 10, 8, 8)
        };
        table.Controls.Add(valueLabel, 1, rowIndex);
        return valueLabel;
    }

    private TextBox AddTextBoxRow(TableLayoutPanel table, int rowIndex, string labelText)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = labelText }, 0, rowIndex);
        var textBox = new TextBox { Dock = DockStyle.Fill };
        table.Controls.Add(textBox, 1, rowIndex);
        return textBox;
    }

    private TextBox AddMultilineTextBoxRow(TableLayoutPanel table, int rowIndex, string labelText)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = labelText }, 0, rowIndex);
        var textBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 90,
            ScrollBars = ScrollBars.Vertical
        };
        table.Controls.Add(textBox, 1, rowIndex);
        return textBox;
    }

    private ComboBox AddComboRow(TableLayoutPanel table, int rowIndex, string labelText)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = labelText }, 0, rowIndex);
        var comboBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        table.Controls.Add(comboBox, 1, rowIndex);
        return comboBox;
    }

    private NumericUpDown AddNumericRow(TableLayoutPanel table, int rowIndex, string labelText, int decimals, decimal min, decimal max)
    {
        EnsureRow(table, rowIndex);
        table.Controls.Add(new Label { AutoSize = true, Margin = new Padding(0, 10, 8, 8), Text = labelText }, 0, rowIndex);
        var numeric = new NumericUpDown
        {
            DecimalPlaces = decimals,
            Dock = DockStyle.Left,
            Maximum = max,
            Minimum = min,
            Width = 180
        };
        table.Controls.Add(numeric, 1, rowIndex);
        return numeric;
    }

    private static void EnsureRow(TableLayoutPanel table, int rowIndex)
    {
        while (table.RowCount <= rowIndex)
        {
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowCount++;
        }
    }

    private static void SelectLookupItem(ComboBox comboBox, int id)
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

    private void SetPreview(string? relativePath)
    {
        SetPreviewFromAbsolutePath(AppPaths.ResolveImagePath(relativePath));
    }

    private void SetPreviewFromAbsolutePath(string path)
    {
        try
        {
            using (var image = Image.FromFile(path))
            {
                _pictureBox.Image = new Bitmap(image);
            }
        }
        catch
        {
            _pictureBox.Image = null;
        }
    }
}
