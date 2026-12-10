using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using PersianGameTranslator.Core.Backups;
using PersianGameTranslator.Core.Games;

namespace PersianGameTranslator.App;

public partial class MainWindow : Window
{
    private readonly GameScanner _scanner = new();
    private GameScanResult? _lastScan;
    private string? _latestReleaseUrl;
    private static readonly HttpClient UpdateClient = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MainWindow() => InitializeComponent();

    private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
        {
            if (e.ClickCount == 2)
                MaximizeWindow_Click(this, new RoutedEventArgs());
            else
                DragMove();
        }
    }

    private void MinimizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeWindow_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();



    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await CheckForUpdatesAsync();
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                "https://api.github.com/repos/m-taha-ochi/PersianGameTranslator/releases/latest");
            request.Headers.UserAgent.ParseAdd("PersianGameTranslator-App");
            using var response = await UpdateClient.SendAsync(request);
            if (!response.IsSuccessStatusCode) return;

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var release = await JsonDocument.ParseAsync(stream);
            var root = release.RootElement;
            var tag = root.TryGetProperty("tag_name", out var tagElement) ? tagElement.GetString() : null;
            var url = root.TryGetProperty("html_url", out var urlElement) ? urlElement.GetString() : null;
            if (string.IsNullOrWhiteSpace(tag) || !Uri.TryCreate(url, UriKind.Absolute, out var releaseUri))
                return;

            var currentText = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            var latestText = tag.TrimStart('v', 'V');
            if (!Version.TryParse(currentText, out var current) ||
                !Version.TryParse(latestText, out var latest) || latest <= current)
                return;

            _latestReleaseUrl = releaseUri.ToString();
            UpdateVersionText.Text = $"نسخه {tag} منتشر شده است. برای دریافت جزئیات و فایل نصب به صفحه رسمی انتشار بروید. این اعلان هیچ تغییری در عملکرد نسخه فعلی ایجاد نمی‌کند.";
            UpdateNotice.Visibility = Visibility.Visible;
            NewsText.Text = $"نسخه {tag} در GitHub منتشر شده است.";
        }
        catch
        {
            // Update checks are optional. Network failures must never block normal app use.
        }
    }

    private void DismissUpdate_Click(object sender, RoutedEventArgs e)
    {
        UpdateNotice.Visibility = Visibility.Collapsed;
    }

    private void OpenUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_latestReleaseUrl)) return;
        try
        {
            Process.Start(new ProcessStartInfo(_latestReleaseUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("باز کردن صفحه انتشار ناموفق بود:\n" + ex.Message,
                "به‌روزرسانی", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyChanges_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("اعمال تغییرات روی فایل‌های بازی هنوز به موتور و قالب فایل انتخاب‌شده وابسته است. تا زمان اعتبارسنجی خروجی، فایل اصلی بازی تغییر نمی‌کند.",
            "اعمال تغییرات", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void PersianTools_Click(object sender, RoutedEventArgs e)
    {
        var window = new PersianTextToolsWindow { Owner = this };
        window.ShowDialog();
    }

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
            _lastScan = result;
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

            report.AppendLine().AppendLine("توجه: این نسخه هنوز ترجمه خودکار انجام نمی‌دهد؛ فایل‌های پیدا‌شده فقط برای مرحله آماده‌سازی هستند.");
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


    private async void ExtractPak_Click(object sender, RoutedEventArgs e)
    {
        if (_lastScan is null)
        {
            MessageBox.Show("اول فایل EXE بازی را انتخاب و اسکن کن.", "استخراج PAK",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = "پوشه خروجی فایل‌های متنی استخراج‌شده را انتخاب کنید",
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            IsEnabled = false;
            var result = await new UnrealPakTextExtractor().ExtractTextFilesAsync(
                _lastScan.RootPath, dialog.FolderName);
            var report = new StringBuilder()
                .AppendLine("استخراج آرشیوهای Unreal تمام شد.")
                .AppendLine($"آرشیوهای PAK/IoStore: {result.ArchivesDiscovered:N0}")
                .AppendLine($"فایل‌های شناسایی‌شده: {result.FilesDiscovered:N0}")
                .AppendLine($"فایل‌های متنی استخراج‌شده: {result.TextFilesExtracted:N0}")
                .AppendLine($"حجم خروجی: {result.BytesExtracted / 1024d / 1024d:F2} MB")
                .AppendLine($"مسیر خروجی: {result.OutputDirectory}");
            if (result.Warnings.Count > 0)
            {
                report.AppendLine().AppendLine("هشدارها:");
                foreach (var warning in result.Warnings.Take(15))
                    report.AppendLine("• " + warning);
                if (result.Warnings.Count > 15)
                    report.AppendLine($"… و {result.Warnings.Count - 15:N0} هشدار دیگر");
            }
            MessageBox.Show(report.ToString(), "گزارش استخراج PAK",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("استخراج PAK انجام نشد. اگر آرشیو رمزگذاری شده باشد، کلید معتبر بازی لازم است.\n\n" + ex.Message,
                "خطای استخراج", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
        }
    }


    private async void CreateBackup_Click(object sender, RoutedEventArgs e)
    {
        if (_lastScan is null)
        {
            MessageBox.Show("اول بازی را اسکن کن تا فایل‌های قابل پشتیبان‌گیری مشخص شوند.",
                "تهیه پشتیبان", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var files = _lastScan.TextCandidates
            .Select(candidate => Path.GetFullPath(Path.Combine(_lastScan.RootPath, candidate.RelativePath)))
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (files.Length == 0)
        {
            MessageBox.Show("فایل متنی قابل پشتیبان‌گیری پیدا نشد.", "تهیه پشتیبان",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            IsEnabled = false;
            var backupDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PersianGameTranslator", "Backups", Path.GetFileName(_lastScan.RootPath));
            var backup = await new BackupService().CreateAsync(_lastScan.RootPath, files, backupDirectory);
            MessageBox.Show($"پشتیبان با موفقیت ساخته شد.\n\nفایل‌ها: {backup.Files.Count:N0}\nمسیر:\n{backup.ArchivePath}",
                "پشتیبان امن", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("ساخت پشتیبان ناموفق بود:\n" + ex.Message,
                "خطای پشتیبان", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private async void RestoreBackup_Click(object sender, RoutedEventArgs e)
    {
        var backupDialog = new OpenFileDialog
        {
            Title = "فایل پشتیبان را انتخاب کنید",
            Filter = "PersianGameTranslator backup (*.zip)|*.zip",
            CheckFileExists = true,
            Multiselect = false
        };
        if (backupDialog.ShowDialog() != true) return;

        var gameDialog = new OpenFileDialog
        {
            Title = "فایل EXE همان بازی را برای تعیین پوشه مقصد انتخاب کنید",
            Filter = "Game executable (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false
        };
        if (gameDialog.ShowDialog() != true) return;

        var root = FindInstallRoot(Path.GetDirectoryName(gameDialog.FileName)!);
        var confirm = MessageBox.Show(
            $"فایل‌های موجود در بکاپ در این پوشه بازگردانی می‌شوند:\n{root}\n\nفایل‌های فعلیِ هم‌نام جایگزین می‌شوند. ادامه می‌دهی؟",
            "تأیید بازگردانی", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            IsEnabled = false;
            var result = await new RestoreService().RestoreAsync(backupDialog.FileName, root);
            MessageBox.Show($"بازگردانی کامل شد.\nتعداد فایل: {result.RestoredFiles:N0}",
                "بازیابی پشتیبان", MessageBoxButton.OK, MessageBoxImage.Information);
            _lastScan = null;
        }
        catch (Exception ex)
        {
            MessageBox.Show("بازگردانی انجام نشد و فایل‌های قبلی تا حد امکان حفظ شدند:\n" + ex.Message,
                "خطای بازیابی", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private static string FindInstallRoot(string executableDirectory)
    {
        var current = new DirectoryInfo(executableDirectory);
        for (var i = 0; current is not null && i < 5; i++, current = current.Parent)
        {
            if (current.Name.Equals("Win64", StringComparison.OrdinalIgnoreCase) ||
                current.Name.Equals("Win32", StringComparison.OrdinalIgnoreCase))
                return current.Parent?.Parent?.FullName ?? current.FullName;

            if (Directory.Exists(Path.Combine(current.FullName, "Content")) ||
                Directory.Exists(Path.Combine(current.FullName, "Engine")) ||
                Directory.Exists(Path.Combine(current.FullName, "Data")) ||
                Directory.Exists(Path.Combine(current.FullName, "www")) ||
                Directory.Exists(Path.Combine(current.FullName, current.Name + "_Data")))
                return current.FullName;
        }
        return executableDirectory;
    }
}
