using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ObuvStore.WinForms.Infrastructure;

namespace ObuvStore.WinForms.Forms;

internal class BaseForm : Form
{
    protected BaseForm()
    {
        BackColor = AppColors.PrimaryBackground;
        Font = new Font("Times New Roman", 11F, FontStyle.Regular, GraphicsUnit.Point);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(960, 640);

        var iconPath = Path.Combine(AppPaths.BaseDirectory, "Assets", "Resources", "Icon.ico");
        if (File.Exists(iconPath))
        {
            Icon = new Icon(iconPath);
        }
    }

    protected Button CreateAccentButton(string text)
    {
        return new Button
        {
            AutoSize = false,
            BackColor = AppColors.Accent,
            FlatStyle = FlatStyle.Flat,
            Height = 36,
            Text = text,
            Width = 180
        };
    }

    protected Label CreateSectionLabel(string text)
    {
        return new Label
        {
            AutoSize = true,
            Font = new Font("Times New Roman", 14F, FontStyle.Bold, GraphicsUnit.Point),
            Text = text
        };
    }
}
