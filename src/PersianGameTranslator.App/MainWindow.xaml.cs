using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Security.Cryptography;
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
    private string? _latestReleaseUrl;
    private string? _selectedExecutable;
    private string? _workspaceDirectory;
    private string? _backupDirectory;
    private string? _generatedPakPatchPath;
    private string? _generatedPakSourcePath;
    private static readonly HttpClient UpdateClient = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MainWindow()
    {
        InitializeComponent();
        LoadSettings();
    }

    private string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PersianGameTranslator", "settings.json");

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                using var document = JsonDocument.Parse(File.ReadAllText(SettingsFilePath));
                if (document.RootElement.TryGetProperty("BackupDirectory", out var pathElement))
                    _backupDirectory = pathElement.GetString();
            }
        }
        catch
        {
            _backupDirectory = null;
        }

        BackupPathText.Text = string.IsNullOrWhiteSpace(_backupDirectory)
            ? "مسیر پیش‌فرض پوشه کاربری ویندوز"
            : _backupDirectory;
    }

    private void SaveSettings()
    {
        var directory = Path.GetDirectoryName(SettingsFilePath)!;
        Directory.CreateDirectory(directory);
        File.WriteAllText(SettingsFilePath,
            JsonSerializer.Serialize(new { BackupDirectory = _backupDirectory },
                new JsonSerializerOptions { WriteIndented = true }));
    }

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

    private async void ApplyChanges_Click(object sender, RoutedEventArgs e)
    {
        if (_lastScan is null || string.IsNullOrWhiteSpace(_workspaceDirectory) ||
            !Directory.Exists(_workspaceDirectory))
        {
            MessageBox.Show("ابتدا بازی را انتخاب و فایل‌ها را استخراج کنید.", "نصب ترجمه",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var changed = new List<(string RelativePath, string OriginalPath)>();
        foreach (var candidate in _lastScan.TextCandidates)
        {
            var relative = candidate.RelativePath;
            var originalPath = Path.GetFullPath(Path.Combine(_lastScan.RootPath, relative));
            var editedPath = Path.GetFullPath(Path.Combine(_workspaceDirectory, relative));
            var workspacePrefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_workspaceDirectory)) + Path.DirectorySeparatorChar;
            if (!editedPath.StartsWith(workspacePrefix, StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(originalPath) || !File.Exists(editedPath))
                continue;

            var originalHash = await ComputeSha256Async(originalPath);
            var editedHash = await ComputeSha256Async(editedPath);
            if (!originalHash.Equals(editedHash, StringComparison.OrdinalIgnoreCase))
                changed.Add((relative, originalPath));
        }

        var hasPakPatch = !string.IsNullOrWhiteSpace(_generatedPakPatchPath) &&
                          !string.IsNullOrWhiteSpace(_generatedPakSourcePath) &&
                          File.Exists(_generatedPakPatchPath) && File.Exists(_generatedPakSourcePath);
        if (changed.Count == 0 && !hasPakPatch)
        {
            InstallStatusText.Text = "هیچ فایل تغییرکرده یا پچ PAK آماده نصب پیدا نشد.";
            MessageBox.Show("فایل متنی را در پوشه کاری ویرایش و ذخیره کن یا ابتدا ترجمه LOCRES را آماده کن.",
                "فایلی برای نصب وجود ندارد", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var summary = $"{changed.Count:N0} فایل متنی مستقل" +
                      (hasPakPatch ? " و یک پچ PAK آماده نصب" : string.Empty);
        var confirm = MessageBox.Show(
            $"{summary} شناسایی شد. فایل‌های متنی قبل از نصب با SHA-256 پشتیبان‌گیری می‌شوند؛ پچ PAK نیز با نام جدید و بدون جایگزینی آرشیو اصلی نصب خواهد شد. ادامه می‌دهید؟",
            "تأیید نصب امن", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        PersianGameTranslator.Core.Backups.BackupResult? backup = null;
        string? deployedPatch = null;
        var written = 0;
        try
        {
            IsEnabled = false;
            InstallButton.IsEnabled = false;
            InstallProgress.Value = 5;
            InstallPercentText.Text = "۵٪";
            InstallStatusText.Text = "در حال ساخت و اعتبارسنجی پشتیبان…";

            if (changed.Count > 0)
            {
                var backupDirectory = _backupDirectory ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PersianGameTranslator", "Backups", Path.GetFileName(_lastScan.RootPath));
                backup = await new BackupService().CreateAsync(
                    _lastScan.RootPath, changed.Select(x => x.OriginalPath), backupDirectory);
            }

            InstallProgress.Value = 45;
            InstallPercentText.Text = "۴۵٪";
            InstallStatusText.Text = "پشتیبان تأیید شد؛ در حال نصب فایل‌های ترجمه…";

            if (changed.Count > 0)
                written = await new LooseTextWriter().ApplyAsync(
                    _lastScan.RootPath, _workspaceDirectory, changed.Select(x => x.RelativePath));

            if (hasPakPatch)
            {
                InstallStatusText.Text = "در حال نصب اتمیک پچ PAK کنار آرشیو اصلی…";
                deployedPatch = await new UnrealPakPatchInstaller().InstallAsync(
                    _generatedPakSourcePath!, _generatedPakPatchPath!);
            }

            InstallProgress.Value = 100;
            InstallPercentText.Text = "۱۰۰٪";
            InstallStatusText.Text = $"نصب انجام شد؛ {written:N0} فایل متنی و {(deployedPatch is null ? 0 : 1)} پچ PAK. پشتیبان: {backup?.ArchivePath ?? "نیازی نبود"}";
            _generatedPakPatchPath = null;
            _generatedPakSourcePath = null;
            MessageBox.Show(
                $"نصب ترجمه انجام شد.\n\nفایل‌های متنی: {written:N0}\nپچ PAK نصب‌شده: {deployedPatch ?? "ندارد"}\nپشتیبان: {backup?.ArchivePath ?? "نیازی نبود"}\n\nآرشیوهای اصلی بازی جایگزین نشدند.",
                "نصب ترجمه", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            var rollbackMessage = string.Empty;
            if (deployedPatch is not null)
            {
                try
                {
                    UnrealPakPatchInstaller.Rollback(deployedPatch);
                    rollbackMessage += "\nپچ PAK تازه نصب‌شده حذف شد.";
                }
                catch (Exception rollbackError)
                {
                    rollbackMessage += "\nحذف پچ ناموفق بود؛ فایل را دستی بررسی کن: " + rollbackError.Message;
                }
            }

            if (backup is not null && changed.Count > 0)
            {
                try
                {
                    await new RestoreService().RestoreAsync(backup.ArchivePath, _lastScan.RootPath);
                    rollbackMessage += "\nفایل‌های متنی از پشتیبان بازیابی شدند.";
                }
                catch (Exception rollbackError)
                {
                    rollbackMessage += "\nبازیابی خودکار فایل‌های متنی ناموفق بود؛ پشتیبان محفوظ است: " +
                                       backup.ArchivePath + " | " + rollbackError.Message;
                }
            }

            InstallStatusText.Text = "نصب کامل نشد؛ تلاش برای بازگردانی انجام شد.";
            MessageBox.Show("نصب انجام نشد:\n" + ex.Message + rollbackMessage,
                "خطای نصب امن", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
            InstallButton.IsEnabled = true;
        }
    }

    private static async Task<string> ComputeSha256Async(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream));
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
        if (dialog.ShowDialog() != true) return;

        _selectedExecutable = Path.GetFullPath(dialog.FileName);
        _lastScan = null;
        _workspaceDirectory = null;
        _generatedPakPatchPath = null;
        _generatedPakSourcePath = null;
        SelectedGameText.Text = "بازی انتخاب‌شده: " + Path.GetFileName(_selectedExecutable);
        ExtractStatusText.Text = "فایل بازی انتخاب شد. برای استخراج، دکمه زیر را بزن.";
        ExtractSummaryText.Text = "آماده شروع استخراج.";
        ExtractProgress.Value = 0;
        ExtractPercentText.Text = "۰٪";
        ShowPanel("Extract");
        await Task.CompletedTask;
    }

    private async void ExtractPak_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_selectedExecutable) || !File.Exists(_selectedExecutable))
        {
            MessageBox.Show("ابتدا فایل EXE بازی را انتخاب کنید.", "استخراج",
                MessageBoxButton.OK, MessageBoxImage.Information);
            ShowPanel("Home");
            return;
        }

        try
        {
            IsEnabled = false;
            ExtractButton.IsEnabled = false;
            ExtractStatusText.Text = "در حال بررسی منابع قابل پشتیبانی بازی…";
            ExtractSummaryText.Text = "در حال آماده‌سازی فضای کاری امن خارج از پوشه بازی.";
            ExtractProgress.Value = 0;
            ExtractPercentText.Text = "۰٪";

            _lastScan = await _scanner.ScanExecutableAsync(_selectedExecutable);
            _generatedPakPatchPath = null;
            _generatedPakSourcePath = null;
            _workspaceDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PersianGameTranslator", "Workspace",
                Path.GetFileNameWithoutExtension(_selectedExecutable));
            Directory.CreateDirectory(_workspaceDirectory);

            var copied = 0;
            var candidates = _lastScan.TextCandidates;
            foreach (var candidate in candidates)
            {
                var source = Path.GetFullPath(Path.Combine(_lastScan.RootPath, candidate.RelativePath));
                var target = Path.GetFullPath(Path.Combine(_workspaceDirectory, candidate.RelativePath));
                var prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(_workspaceDirectory)) + Path.DirectorySeparatorChar;
                if (!target.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !File.Exists(source))
                    continue;

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(source, target, true);
                copied++;
                ExtractProgress.Value = candidates.Count == 0 ? 0 : copied * 100d / candidates.Count;
                ExtractPercentText.Text = ToPersianDigits($"{(int)ExtractProgress.Value}٪");
                await Task.Yield();
            }

            // Keep the game workspace stable so rollback backups remain discoverable.
            // Clear only generated extraction and archive outputs before a fresh extraction.
            foreach (var generatedDirectory in new[] { "UnrealArchives", "TranslatedLocres", "PatchFiles" })
            {
                var generatedPath = Path.Combine(_workspaceDirectory, generatedDirectory);
                if (Directory.Exists(generatedPath)) Directory.Delete(generatedPath, true);
            }
            foreach (var generatedFile in Directory.EnumerateFiles(_workspaceDirectory, "*_Persian_*_P.pak", SearchOption.TopDirectoryOnly))
                File.Delete(generatedFile);
            foreach (var generatedFile in Directory.EnumerateFiles(_workspaceDirectory, "*_Persian_*_Rebuilt.*", SearchOption.TopDirectoryOnly))
                File.Delete(generatedFile);

            var archiveWarnings = new List<string>();
            var archiveExtracted = 0;
            if (_lastScan.Engine == GameEngine.UnrealEngine &&
                _lastScan.PakArchives.Count > 0)
            {
                try
                {
                    var archiveOutput = Path.Combine(_workspaceDirectory, "UnrealArchives");
                    var archiveResult = await new UnrealPakTextExtractor().ExtractTextFilesAsync(
                        _lastScan.RootPath, archiveOutput);
                    archiveExtracted = archiveResult.TextFilesExtracted;
                    archiveWarnings.AddRange(archiveResult.Warnings);
                }
                catch (Exception ex)
                {
                    archiveWarnings.Add("برخی منابع بسته‌بندی‌شده قابل استخراج نبودند: " + ex.Message);
                }
            }

            ExtractProgress.Value = 100;
            ExtractPercentText.Text = "۱۰۰٪";
            var total = copied + archiveExtracted;
            ExtractStatusText.Text = total > 0
                ? "استخراج منابع قابل‌خواندن به پایان رسید."
                : "منبع متنیِ قابل استخراج پیدا نشد.";
            ExtractSummaryText.Text = total > 0
                ? $"{total:N0} فایل متنی در فضای کاری برنامه آماده شد. فایل‌های اصلی بازی تغییر نکردند."
                : "هیچ فایل متنی قابل‌خواندن پیدا نشد. ممکن است منابع بازی در قالب‌های پشتیبانی‌نشده یا رمزگذاری‌شده باشند.";
            if (archiveWarnings.Count > 0)
                ExtractSummaryText.Text += Environment.NewLine + "بعضی منابع قابل پردازش نبودند و در گزارش داخلی ثبت شدند.";

            if (total > 0)
            {
                TranslationStatusText.Text = $"{total:N0} فایل متنی استخراج‌شده برای مرحله ترجمه آماده است.";
                ShowPanel("Translate");
            }
        }
        catch (Exception ex)
        {
            ExtractStatusText.Text = "استخراج کامل نشد.";
            ExtractSummaryText.Text = "عملیات ناموفق بود؛ نتیجه ناقص به‌عنوان موفق ثبت نشد.";
            MessageBox.Show("استخراج کامل نشد:\n" + ex.Message,
                "خطای استخراج", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
            ExtractButton.IsEnabled = true;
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
            var backupDirectory = _backupDirectory ?? Path.Combine(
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

    private async void Translate_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_workspaceDirectory) || !Directory.Exists(_workspaceDirectory))
        {
            MessageBox.Show("ابتدا استخراج فایل‌ها را کامل کنید.", "ترجمه",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var locresFiles = Directory.EnumerateFiles(_workspaceDirectory, "*.locres.tsv",
            SearchOption.AllDirectories).ToArray();
        if (locresFiles.Length == 0)
        {
            TranslationStatusText.Text = "منبع LOCRES برای ترجمه خودکار پیدا نشد. فایل‌های متنی مستقل را در پوشه کاری باز کن، ترجمه کن و ذخیره کن؛ سپس نصب امن را انجام بده.";
            InstallStatusText.Text = "ترجمه دستی فایل‌های متنی مستقل آماده بررسی است. پس از ذخیره تغییرات، دکمه نصب را بزن.";
            try
            {
                var explorer = new ProcessStartInfo("explorer.exe") { UseShellExecute = true };
                explorer.ArgumentList.Add(_workspaceDirectory);
                Process.Start(explorer);
            }
            catch { }
            catch { }
            ShowPanel("Install");
            return;
        }

        try
        {
            IsEnabled = false;
            TranslateButton.IsEnabled = false;
            TranslateProgress.Value = 0;
            TranslatePercentText.Text = "۰٪";
            TranslationStatusText.Text = "در حال اتصال به سرویس ترجمه معنایی…";
            var provider = new OpenAiCompatibleTranslationProvider();
            var outputRoot = Path.Combine(_workspaceDirectory, "TranslatedLocres");
            Directory.CreateDirectory(outputRoot);
            var totalRows = 0;
            var binaryResources = 0;
            var patchRoot = Path.Combine(_workspaceDirectory, "PatchFiles");
            Directory.CreateDirectory(patchRoot);
            for (var i = 0; i < locresFiles.Length; i++)
            {
                var input = locresFiles[i];
                var archiveRoot = Path.Combine(_workspaceDirectory, "UnrealArchives");
                var archivePrefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(archiveRoot)) + Path.DirectorySeparatorChar;
                var fullInput = Path.GetFullPath(input);
                var relative = fullInput.StartsWith(archivePrefix, StringComparison.OrdinalIgnoreCase)
                    ? Path.GetRelativePath(archiveRoot, fullInput)
                    : Path.GetRelativePath(_workspaceDirectory, fullInput);
                var output = Path.Combine(outputRoot, relative + ".translated.tsv");
                var originalBinary = input + ".original.locres";
                Directory.CreateDirectory(Path.GetDirectoryName(output)!);
                var result = await new UnrealLocresTsvTranslator().TranslateAsync(
                    input, output, provider, Path.GetFileNameWithoutExtension(_selectedExecutable ?? "Game"));
                totalRows += result.RowsTranslated;

                if (!File.Exists(originalBinary))
                    throw new FileNotFoundException("فایل LOCRES اصلی کنار TSV پیدا نشد؛ استخراج قدیمی است و باید دوباره انجام شود.", originalBinary);
                var binaryRelative = relative.EndsWith(".tsv", StringComparison.OrdinalIgnoreCase)
                    ? relative[..^4] : relative + ".locres";
                var binaryOutput = Path.Combine(patchRoot, binaryRelative);
                Directory.CreateDirectory(Path.GetDirectoryName(binaryOutput)!);
                binaryResources += await new UnrealLocresBinaryRewriter().RewriteFromTsvAsync(
                    originalBinary, output, binaryOutput);

                TranslateProgress.Value = (i + 1) * 100d / locresFiles.Length;
                TranslatePercentText.Text = ToPersianDigits($"{(int)TranslateProgress.Value}٪");
            }

            var buildStamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
            _generatedPakPatchPath = null;
            _generatedPakSourcePath = null;
            var packageStatus = "بسته‌بندی آرشیو انجام نشد؛ فایل‌های باینری LOCRES در PatchFiles آماده‌اند.";
            if (Environment.Is64BitOperatingSystem)
            {
                var toolsRoot = Path.Combine(AppContext.BaseDirectory, "Tools");
                var repak = Path.Combine(toolsRoot, "repak.exe");
                var retoc = Path.Combine(toolsRoot, "retoc.exe");
                var gameRoot = _lastScan?.RootPath ?? Path.GetDirectoryName(_selectedExecutable!)!;
                var pakCandidates = _lastScan?.PakArchives.Select(p => p.Path).ToArray()
                    ?? Directory.EnumerateFiles(gameRoot, "*.pak", SearchOption.AllDirectories).Take(100).ToArray();
                foreach (var sourcePak in pakCandidates)
                {
                    try
                    {
                        var outputPak = Path.Combine(_workspaceDirectory,
                            Path.GetFileNameWithoutExtension(sourcePak) + "_Persian_" + buildStamp + "_P.pak");
                        var built = await new UnrealPakModBuilder().BuildPatchAsync(
                            repak, sourcePak, patchRoot, outputPak);
                        _generatedPakPatchPath = built.OutputPak;
                        _generatedPakSourcePath = sourcePak;
                        packageStatus = $"پچ PAK ساخته و بررسی شد و برای نصب امن آماده است: {built.OutputPak} ({built.FilesPacked} فایل، {built.PakVersion}).";
                        break;
                    }
                    catch (Exception ex)
                    {
                        packageStatus = "ساخت PAK ممکن نشد: " + ex.Message;
                    }
                }

                if (!packageStatus.StartsWith("پچ PAK ساخته", StringComparison.Ordinal))
                {
                    var utocCandidates = Directory.EnumerateFiles(gameRoot, "*.utoc", SearchOption.AllDirectories)
                        .Take(100).ToArray();
                    foreach (var sourceUtoc in utocCandidates)
                    {
                        try
                        {
                            var outputUtoc = Path.Combine(_workspaceDirectory,
                                Path.GetFileNameWithoutExtension(_selectedExecutable ?? "Game") + "_Persian_" + buildStamp + "_Rebuilt.utoc");
                            var built = await new UnrealIoStoreRebuilder().RebuildAsync(
                                retoc, sourceUtoc, patchRoot, outputUtoc);
                            packageStatus = $"کانتینر IoStore کامل بازسازی و بررسی شد: {built.OutputUtoc} و {built.OutputUcas} ({built.ChunksReplaced} چانک). این خروجی جایگزین کامل کانتینر است، نه پچ کوچک.";
                            break;
                        }
                        catch (Exception ex)
                        {
                            packageStatus = "بازسازی IoStore ممکن نشد: " + ex.Message;
                        }
                    }
                }
            }
            else
            {
                packageStatus = "ابزارهای repak و retoc نسخه x64 هستند و روی ویندوز ۳۲ بیتی اجرا نمی‌شوند.";
            }

            TranslationStatusText.Text =
                $"{totalRows:N0} رشته ترجمه و {binaryResources:N0} رشته در فایل‌های باینری LOCRES بازنویسی شد. {packageStatus} فایل‌های اصلی بازی دست‌نخورده مانده‌اند؛ خروجی را قبل از نصب روی نسخهٔ پشتیبان آزمایش کن.";
            InstallStatusText.Text =
                $"{binaryResources:N0} رشته LOCRES بازنویسی شد. {packageStatus} " +
                (_generatedPakPatchPath is not null
                    ? "دکمه نصب، پچ PAK را بدون جایگزینی آرشیو اصلی کنار همان آرشیو نصب می‌کند."
                    : "خروجی IoStore در فضای کاری باقی می‌ماند و تا زمان اعتبارسنجی با فایل واقعی بازی به‌صورت خودکار جایگزین نمی‌شود.");
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_workspaceDirectory}\"")
                { UseShellExecute = true });
            ShowPanel("Install");
        }
        catch (Exception ex)
        {
            TranslationStatusText.Text = "ترجمه کامل نشد؛ خروجی ناقص به‌عنوان موفق ثبت نشد.";
            MessageBox.Show("ترجمه خودکار انجام نشد:\n" + ex.Message +
                "\n\nبرای ترجمه آنلاین، متغیر محیطی PGT_OPENAI_API_KEY را در ویندوز تنظیم و برنامه را دوباره اجرا کن.",
                "خطای ترجمه معنایی", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
            TranslateButton.IsEnabled = true;
        }
    }

    private void Home_Click(object sender, RoutedEventArgs e) => ShowPanel("Home");
    private void Settings_Click(object sender, RoutedEventArgs e) => ShowPanel("Settings");
    private void About_Click(object sender, RoutedEventArgs e) => ShowPanel("About");

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (HomePanel.Visibility == Visibility.Visible) return;
        if (ExtractPanel.Visibility == Visibility.Visible) ShowPanel("Home");
        else if (TranslatePanel.Visibility == Visibility.Visible) ShowPanel("Extract");
        else if (InstallPanel.Visibility == Visibility.Visible) ShowPanel("Translate");
        else ShowPanel("Home");
    }

    private void ShowPanel(string panel)
    {
        HomePanel.Visibility = panel == "Home" ? Visibility.Visible : Visibility.Collapsed;
        ExtractPanel.Visibility = panel == "Extract" ? Visibility.Visible : Visibility.Collapsed;
        TranslatePanel.Visibility = panel == "Translate" ? Visibility.Visible : Visibility.Collapsed;
        InstallPanel.Visibility = panel == "Install" ? Visibility.Visible : Visibility.Collapsed;
        SettingsPanel.Visibility = panel == "Settings" ? Visibility.Visible : Visibility.Collapsed;
        AboutPanel.Visibility = panel == "About" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ChooseBackupPath_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "محل ذخیره پشتیبان‌ها را انتخاب کنید" };
        if (dialog.ShowDialog(this) != true) return;
        _backupDirectory = dialog.FolderName;
        BackupPathText.Text = _backupDirectory;
        SaveSettings();
    }

    private void OpenGitHub_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com/m-taha-ochi/PersianGameTranslator")
            { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("باز کردن صفحه پروژه ناموفق بود: " + ex.Message,
                "GitHub", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string ToPersianDigits(string value)
    {
        const string western = "0123456789";
        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        for (var i = 0; i < western.Length; i++)
            value = value.Replace(western[i], persian[i]);
        return value;
    }

}
