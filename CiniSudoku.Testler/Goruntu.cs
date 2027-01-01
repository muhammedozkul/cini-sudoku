using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;

namespace CiniSudoku.Testler;

// Pencereyi ekrana açmadan gerçek çizim motoruyla (Skia) çalıştırır; ekran görüntülerini diske yazar.
public static class Goruntu
{
    public class TestUygulamasi
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
            .UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }

    static readonly Lazy<HeadlessUnitTestSession> oturum =
        new(() => HeadlessUnitTestSession.StartNew(typeof(TestUygulamasi)));

    public static Task Calistir(Func<Task> is_) =>
        oturum.Value.Dispatch(async () => { await is_(); return 0; }, CancellationToken.None);

    public static string Klasor => Environment.GetEnvironmentVariable("CINI_GORUNTU")
        ?? Path.Combine(Path.GetTempPath(), "cini-goruntu");

    public static void Kaydet(this TopLevel pencere, string ad)
    {
        Directory.CreateDirectory(Klasor);
        using WriteableBitmap? b = pencere.CaptureRenderedFrame();
        #pragma warning disable CS0618 // varsayılan PNG kaydı yeterli
        b!.Save(Path.Combine(Klasor, ad + ".png"));
#pragma warning restore CS0618
    }
}
