using System.Windows;
using Microsoft.Win32;

namespace PersianGameTranslator.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void SelectGameFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "پوشه نصب بازی را انتخاب کنید",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            MessageBox.Show(
                $"پوشه انتخاب‌شده:\n{dialog.FolderName}\n\nشناسایی و بررسی سازگاری در مرحله بعد اضافه می‌شود.",
                "PersianGameTranslator",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
