using System.Windows;
using System.Windows.Controls;
using DevPilot.UI.ViewModels;

namespace DevPilot.UI.Views;

public partial class BreaksView : UserControl
{
    public BreaksView() => InitializeComponent();

    private void SaveRehabSecret_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is BreaksViewModel vm) vm.SaveRehabSecret(RehabSecret.Password);
        RehabSecret.Clear();
    }
}
