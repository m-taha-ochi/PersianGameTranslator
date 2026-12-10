using System.Windows;
using PersianGameTranslator.Core.Translation;

namespace PersianGameTranslator.App;

public partial class PersianTextToolsWindow : Window
{
    private readonly LocalizationMemory _memory = new();

    public PersianTextToolsWindow() => InitializeComponent();

    private void Normalize_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var report = PersianTextProcessor.Normalize(
                SourceTextBox.Text, ConvertDigitsCheckBox.IsChecked == true);
            PersianTextBox.Text = report.Text;
            QualityText.Text = report.Issues.Count == 0
                ? "متن از نظر قواعد پایه نگارش فارسی تغییری لازم نداشت."
                : string.Join(Environment.NewLine, report.Issues.Select(issue =>
                    $"• {issue.Message} (تعداد: {issue.Count})"));
            StatusText.Text = "اصلاح نگارش انجام شد؛ معنی جمله تغییر داده نشده است.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "خطا در پردازش متن", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveTranslation_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var validation = LocalizationQualityValidator.Validate(SourceTextBox.Text, PersianTextBox.Text);
            QualityText.Text = validation.Issues.Count == 0
                ? "کنترل کیفیت موفق بود؛ متغیرها و نشانه‌گذاری حفظ شده‌اند."
                : string.Join(Environment.NewLine, validation.Issues.Select(issue =>
                    $"• [{issue.Severity}] {issue.Message}"));
            if (!validation.CanApply)
            {
                MessageBox.Show("ترجمه ذخیره نشد؛ ابتدا خطاهای کنترل کیفیت را اصلاح کن.",
                    "کنترل کیفیت", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var normalized = PersianTextProcessor.Normalize(PersianTextBox.Text).Text;
            await _memory.SaveApprovedTranslationAsync(SourceTextBox.Text, normalized);
            PersianTextBox.Text = normalized;
            StatusText.Text = "ترجمه تأییدشده در حافظه محلی ذخیره شد.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "خطا در ذخیره ترجمه", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void FindTranslation_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var translation = await _memory.FindApprovedTranslationAsync(SourceTextBox.Text);
            if (translation is null)
            {
                StatusText.Text = "برای این متن، ترجمه تأییدشده‌ای در حافظه پیدا نشد.";
                return;
            }
            PersianTextBox.Text = translation;
            StatusText.Text = "ترجمه تأییدشده از حافظه محلی بارگذاری شد.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "خطا در جست‌وجوی حافظه", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SaveGlossary_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await _memory.SaveGlossaryTermAsync(new GlossaryEntry(
                GlossarySourceBox.Text.Trim(), GlossaryPersianBox.Text.Trim(), GlossaryNotesBox.Text.Trim()));
            StatusText.Text = "اصطلاح در واژه‌نامه محلی ذخیره شد.";
            GlossarySourceBox.Clear();
            GlossaryPersianBox.Clear();
            GlossaryNotesBox.Clear();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "خطا در ذخیره واژه‌نامه", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
    private async void ApplyGlossary_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var glossary = await _memory.ReadGlossaryAsync();
            if (glossary.Count == 0)
            {
                StatusText.Text = "واژه‌نامه خالی است؛ ابتدا چند اصطلاح ذخیره کن.";
                return;
            }

            var before = PersianTextBox.Text;
            var after = GlossaryApplier.Apply(before, glossary);
            PersianTextBox.Text = after;
            var changed = !string.Equals(before, after, StringComparison.Ordinal);
            StatusText.Text = changed
                ? "معادل‌های واژه‌نامه اعمال شدند؛ متن را بررسی و سپس کنترل کیفیت کن."
                : "اصطلاحی از واژه‌نامه در متن پیدا نشد.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "خطا در اعمال واژه‌نامه", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

}
