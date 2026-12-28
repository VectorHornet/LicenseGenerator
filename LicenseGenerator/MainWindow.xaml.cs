using System.Windows;
using LicenseGenerator.ViewModels;

namespace LicenseGenerator;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
