using System.Windows;
namespace PersianGameTranslator.App;
public partial class ModelNameDialog : Window
{
    public string ModelName => ModelBox.Text;
    public ModelNameDialog() => InitializeComponent();
    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}