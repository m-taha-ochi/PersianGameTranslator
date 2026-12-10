using System.IO;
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
        var dialog = new OpenFileDialog
        {
            Title = "فایل اجرایی بازی را انتخاب کنید",
            Filter = "Game executable (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            IsEnabled = false;
            var result = await _scanner.ScanExecutableAsync(dialog.FileName);
            var report = new StringBuilder()
                .AppendLine($"فایل انتخاب‌شده: {Path.GetFileName(result.ExecutablePath)}")
                .AppendLine($"موتور: {result.Engine}")
                .AppendLine($"اطمینان تشخیص: {result.Confidence}")
                .AppendLine($"فایل‌های بررسی‌شده: {result.FilesInspected:N0}")
                .AppendLine($"فایل‌های متنیِ کاندید: {result.TextCandidates.Count:N0}")
                .AppendLine()
                .AppendLine("نشانه‌های موتور:");

            foreach (var evidence in result.DetectionEvidence)
                report.AppendLine($"• {evidence}");

            report.AppendLine().AppendLine("نمونه فایل‌های متنی:");
            foreach (var candidate in result.TextCandidates.Take(25))
                report.AppendLine($"• {candidate.RelativePath} ({candidate.Encoding})");

            if (result.TextCandidates.Count > 25)
                report.AppendLine($"… و {result.TextCandidates.Count - 25:N0} فایل دیگر");

            if (result.PakArchives.Count > 0)
            {
                report.AppendLine().AppendLine("بررسی آرشیوهای PAK:");
                foreach (var pak in result.PakArchives)
                {
                    var pakVersion = pak.PakVersion?.ToString() ?? "نامشخص";
                    var pakSizeGb = (pak.SizeBytes / 1024d / 1024d / 1024d).ToString("F2");
                    var pakName = Path.GetFileName(pak.Path);
                    report.AppendLine("• " + pakName + " | " + pakSizeGb + " GB | " + pak.IndexStatus + " | نسخه: " + pakVersion);
                    report.AppendLine("  " + pak.Message);
                }
            }

            if (result.Warnings.Count > 0)
            {
                report.AppendLine().AppendLine("هشدارها:");
                foreach (var warning in result.Warnings)
                    report.AppendLine($"• {warning}");
            }

            MessageBox.Show(report.ToString(), "گزارش بررسی بازی",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"بررسی فایل ناموفق بود:\n{ex.Message}",
                "خطا", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
        }
    }
}
