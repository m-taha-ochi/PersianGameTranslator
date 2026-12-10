using System.Text;
using System.Windows;
using Microsoft.Win32;
using PersianGameTranslator.Core.Games;

namespace PersianGameTranslator.App;

public partial class MainWindow : Window
{
    private readonly GameScanner _scanner = new();

    public MainWindow() => InitializeComponent();

    private async void SelectGameFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "پوشه نصب بازی را انتخاب کنید",
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            IsEnabled = false;
            var result = await _scanner.ScanAsync(dialog.FolderName);
            var report = new StringBuilder()
                .AppendLine($"موتور شناسایی‌شده: {result.Engine}")
                .AppendLine($"نام پروژه: {result.ProjectName ?? "نامشخص"}")
                .AppendLine($"نسخه/شناسه موتور: {result.EngineVersion ?? "نامشخص"}")
                .AppendLine($"فایل PAK: {(result.HasPakFiles ? "پیدا شد" : "پیدا نشد")}")
                .AppendLine($"فایل‌های IoStore: {(result.HasIoStoreFiles ? "پیدا شد" : "پیدا نشد")}")
                .AppendLine($"فایل اجرایی: {result.Executables.Count} مورد")
                .AppendLine()
                .AppendLine("هشدارها:");

            foreach (var warning in result.Warnings)
                report.AppendLine($"• {warning}");

            if (result.Warnings.Count == 0)
                report.AppendLine("مورد خاصی پیدا نشد.");

            MessageBox.Show(report.ToString(), "گزارش بررسی بازی",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"بررسی پوشه ناموفق بود:\n{ex.Message}",
                "خطا", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
        }
    }
}
