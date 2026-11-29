using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Gandia.UI.ViewModels;

namespace Gandia.UI.Views;

public partial class MainView : Window
{
    public MainView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnAddressKeyDown(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        if (e.Key == Avalonia.Input.Key.Enter)
        {
            if (DataContext is MainViewModel vm)
                _ = vm.NavigateAsync();
        }
    }
}