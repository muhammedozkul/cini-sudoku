using Avalonia;

namespace CiniSudoku;

static class Program
{
    [STAThread]
    public static void Main(string[] args) => AvaloniaKur().StartWithClassicDesktopLifetime(args);

    public static AppBuilder AvaloniaKur() => AppBuilder.Configure<App>().UsePlatformDetect();
}
