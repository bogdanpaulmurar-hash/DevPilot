using System.Windows;
using System.Windows.Controls;
using DevPilot.UI.ViewModels;

namespace DevPilot.UI.Views;

public partial class RehabView : UserControl
{
    public RehabView() => InitializeComponent();

    private void SaveRehabSecret_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is RehabViewModel vm) vm.SaveRehabSecret(RehabSecret.Password);
        RehabSecret.Clear();
    }
}
