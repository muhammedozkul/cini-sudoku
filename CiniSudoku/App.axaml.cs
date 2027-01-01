using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CiniSudoku.Mantik;

namespace CiniSudoku;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime masaustu)
            masaustu.MainWindow = new AnaPencere(Kayit.Ac(Kayit.VarsayilanDosya));
        base.OnFrameworkInitializationCompleted();
    }
}
