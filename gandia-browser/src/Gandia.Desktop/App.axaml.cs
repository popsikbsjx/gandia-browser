using Avalonia;
using Avalonia.Controls.Application;
using Avalonia.Markup.Xaml;

namespace Gandia.Desktop;

public partial class App : Application
{
    public override void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}