using System;
using System.Drawing;
using System.Windows.Forms;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;
using ObuvStore.WinForms.Repositories;

namespace ObuvStore.WinForms.Forms;

internal sealed class LoginForm : BaseForm
{
    private readonly TextBox _loginTextBox;
    private readonly TextBox _passwordTextBox;
    private readonly UserRepository _userRepository;

    public LoginForm()
    {
        _userRepository = new UserRepository();

        Text = "ООО «Обувь» - вход";
        Width = 960;
        Height = 640;
        MaximizeBox = false;

        var root = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(32)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));

        var leftPanel = new Panel { Dock = DockStyle.Fill, BackColor = AppColors.SecondaryBackground };
        var logo = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = LoadLogo()
        };
        leftPanel.Controls.Add(logo);

        var rightPanel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 8,
            Padding = new Padding(24, 48, 24, 24)
        };

        var titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Times New Roman", 22F, FontStyle.Bold, GraphicsUnit.Point),
            Text = "Авторизация"
        };
        var subtitleLabel = new Label
        {
            AutoSize = true,
            Text = "Введите логин и пароль из базы данных или перейдите в режим гостя."
        };
        var loginLabel = new Label { AutoSize = true, Text = "Логин" };
        _loginTextBox = new TextBox { Dock = DockStyle.Top };
        var passwordLabel = new Label { AutoSize = true, Text = "Пароль" };
        _passwordTextBox = new TextBox
        {
            Dock = DockStyle.Top,
            UseSystemPasswordChar = true
        };

        var loginButton = CreateAccentButton("Войти");
        var guestButton = new Button
        {
            Text = "Войти как гость",
            Width = 180,
            Height = 36,
            BackColor = AppColors.SecondaryBackground,
            FlatStyle = FlatStyle.Flat
        };

        loginButton.Click += LoginButton_Click;
        guestButton.Click += (_, __) => OpenCatalog(CurrentUser.Guest);
        AcceptButton = loginButton;

        rightPanel.Controls.Add(titleLabel);
        rightPanel.Controls.Add(subtitleLabel);
        rightPanel.Controls.Add(loginLabel);
        rightPanel.Controls.Add(_loginTextBox);
        rightPanel.Controls.Add(passwordLabel);
        rightPanel.Controls.Add(_passwordTextBox);
        rightPanel.Controls.Add(loginButton);
        rightPanel.Controls.Add(guestButton);

        root.Controls.Add(leftPanel, 0, 0);
        root.Controls.Add(rightPanel, 1, 0);
        Controls.Add(root);
    }

    private void LoginButton_Click(object? sender, EventArgs e)
    {
        try
        {
            var login = _loginTextBox.Text.Trim();
            var password = _passwordTextBox.Text.Trim();
            if (login.Length == 0 || password.Length == 0)
            {
                MessageBox.Show(
                    "Введите логин и пароль.",
                    "Ошибка входа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var user = _userRepository.Authenticate(login, password);
            if (user == null)
            {
                MessageBox.Show(
                    "Пользователь с указанными учетными данными не найден.",
                    "Ошибка входа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            OpenCatalog(user);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message + Environment.NewLine + Environment.NewLine +
                "Если база данных еще не создана, используйте скрипты из папки database.",
                "Ошибка подключения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void OpenCatalog(CurrentUser user)
    {
        Hide();
        using (var form = new ProductListForm(user))
        {
            form.ShowDialog(this);
        }

        _passwordTextBox.Clear();
        Show();
    }

    private static Image? LoadLogo()
    {
        try
        {
            using (var image = Image.FromFile(AppPaths.LogoPath))
            {
                return new Bitmap(image);
            }
        }
        catch
        {
            return null;
        }
    }
}
