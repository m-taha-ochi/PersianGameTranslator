using System.IO;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using PersianGameTranslator.Core.Backups;
using PersianGameTranslator.Core.Games;
using PersianGameTranslator.Core.Translation;

namespace PersianGameTranslator.App;

public partial class MainWindow : Window
{
    private readonly GameScanner _scanner = new();
    private GameScanResult? _lastScan;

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


    private async void TranslateTsv_Click(object sender, RoutedEventArgs e)
    {
        var input = new OpenFileDialog
        {
            Title = "فایل خروجی locres.tsv را انتخاب کنید",
            Filter = "Unreal localization TSV (*.tsv)|*.tsv|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (input.ShowDialog() != true) return;

        var modelDialog = new ModelNameDialog();
        if (modelDialog.ShowDialog() != true || string.IsNullOrWhiteSpace(modelDialog.ModelName)) return;

        var output = new SaveFileDialog
        {
            Title = "ذخیره فایل ترجمه‌شده",
            Filter = "TSV translation (*.tsv)|*.tsv",
            FileName = Path.GetFileNameWithoutExtension(input.FileName) + ".fa.tsv",
            AddExtension = true
        };
        if (output.ShowDialog() != true) return;

        try
        {
            IsEnabled = false;
            using var service = new LocalTranslationService();
            var progress = new Progress<TranslationProgress>(p =>
                Title = $"PersianGameTranslator — ترجمه {p.Completed}/{p.Total}");
            var result = await service.TranslateTsvAsync(input.FileName, output.FileName,
                modelDialog.ModelName.Trim(), progress);
            var report = new StringBuilder()
                .AppendLine("پردازش ترجمه تمام شد.")
                .AppendLine($"ترجمه موفق: {result.Translated:N0}")
                .AppendLine($"رد یا ناموفق: {result.Skipped:N0}")
                .AppendLine($"فایل خروجی: {output.FileName}")
                .AppendLine()
                .AppendLine("توجه: این خروجی TSV بازبینی‌پذیر است؛ هنوز فایل باینری LOCRES یا PAK بازی را بازسازی نمی‌کند.");
            foreach (var warning in result.Warnings.Take(10)) report.AppendLine("• " + warning);
            MessageBox.Show(report.ToString(), "ترجمه آفلاین", MessageBoxButton.OK,
                result.Warnings.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("ترجمه انجام نشد. مطمئن شوید Ollama اجراست و مدل انتخابی دانلود شده است.\\n\\n" + ex.Message,
                "خطای ترجمه آفلاین", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Title = "PersianGameTranslator";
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
