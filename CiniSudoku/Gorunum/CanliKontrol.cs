using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace CiniSudoku.Gorunum;

// Yalnız gerektiği sürece kare kare yenilenen çizim kontrolü. Durgunken hiç işlemci harcamaz.
public abstract class CanliKontrol : Control
{
    static readonly Stopwatch saat = Stopwatch.StartNew();
    double bitis;
    bool istendi;

    public bool Animasyon { get; set; } = true;
    protected static double Simdi => saat.Elapsed.TotalSeconds;

    // Başlangıç anından bu yana geçen oran (0..1); animasyon kapalıysa hemen 1
    protected double Oran(double baslangic, double sure, double gecikme = 0) =>
        Animasyon ? Math.Clamp((Simdi - baslangic - gecikme) / sure, 0, 1) : 1;

    protected static double Yumusak(double t) => 1 - Math.Pow(1 - t, 3);

    protected void Oynat(double sure)
    {
        if (!Animasyon) { InvalidateVisual(); return; } // tek kare yeter
        bitis = Math.Max(bitis, Simdi + sure + 0.05);
        KareIste();
    }

    // Pencereye bağlanmadan istenen animasyon boşa düşmesin, bağlanınca başlasın
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Simdi < bitis) KareIste();
    }

    void KareIste()
    {
        InvalidateVisual();
        if (istendi || TopLevel.GetTopLevel(this) is not { } ust) return;
        istendi = true;
        ust.RequestAnimationFrame(_ =>
        {
            istendi = false;
            if (Simdi < bitis) KareIste();
            else Dispatcher.UIThread.Post(InvalidateVisual);
        });
    }
}
