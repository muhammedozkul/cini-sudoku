using Avalonia;
using Avalonia.Media;
using CiniSudoku.Mantik;

namespace CiniSudoku.Gorunum;

// Menüdeki bitmiş pano. Seviye değişince karolar ortadan dışarı doğru yenilenir.
public class PanoGorunum : CanliKontrol
{
    const double Sure = 0.5;
    Seviye seviye;
    Seviye? onceki;
    double baslangic = Simdi;

    public bool Koyu { get; set; }

    public void Goster(Seviye yeni)
    {
        if (yeni == seviye && onceki != null) return;
        onceki = seviye;
        seviye = yeni;
        baslangic = Simdi;
        Oynat(Sure + 0.3);
    }

    // Bütün panoyu boştan açar
    public void Ac()
    {
        onceki = null;
        baslangic = Simdi;
        Oynat(Sure + 0.3);
    }

    protected override Size MeasureOverride(Size alan)
    {
        double b = Math.Min(alan.Width, alan.Height);
        return double.IsInfinity(b) ? new Size(300, 300) : new Size(b, b);
    }

    public override void Render(DrawingContext ctx)
    {
        double boy = Math.Min(Bounds.Width, Bounds.Height);
        if (boy < 20) return;
        Cerceve.Ciz(ctx, boy, Koyu);

        double k = Cerceve.Kalinlik(boy), kutu = (boy - 2 * k) / 3;
        CiniBoya boya = Motif.Boya(seviye, Koyu);
        IBrush sir = new SolidColorBrush(boya.Sir);
        ctx.FillRectangle(sir, new Rect(k, k, kutu * 3, kutu * 3));
        for (int i = 0; i < 9; i++)
        {
            var r = new Rect(k + i % 3 * kutu, k + i / 3 * kutu, kutu, kutu);
            double t = Yumusak(Oran(baslangic, Sure, Gecikme(i)));
            if (onceki is { } o && t < 1)
                using (ctx.PushOpacity(1 - t)) Motif.Kutu(ctx, r, i, o, Motif.Boya(o, Koyu));
            Motif.Kutu(ctx, r, i, seviye, boya, t);
        }

        // Karo derzleri
        var derz = new Pen(new SolidColorBrush(Color.Parse(Koyu ? "#0A1430" : "#C9DAE6")), Math.Max(1, boy / 400));
        for (int i = 1; i < 3; i++)
        {
            ctx.DrawLine(derz, new Point(k + i * kutu, k), new Point(k + i * kutu, boy - k));
            ctx.DrawLine(derz, new Point(k, k + i * kutu), new Point(boy - k, k + i * kutu));
        }
    }

    static double Gecikme(int kutu) => kutu == 4 ? 0 : kutu % 2 == 1 ? 0.12 : 0.24;
}

// Seviye düğmelerindeki tek karo
public class KaroGorunum : CanliKontrol
{
    public Seviye Seviye { get; set; }
    public bool Koyu { get; set; }

    public override void Render(DrawingContext ctx)
    {
        CiniBoya boya = Motif.Boya(Seviye, Koyu);
        var r = new Rect(Bounds.Size);
        ctx.FillRectangle(new SolidColorBrush(boya.Sir), r);
        Motif.Kutu(ctx, r, Seviye == Seviye.Uzman ? 4 : 1, Seviye, boya);
        ctx.DrawRectangle(null, new Pen(new SolidColorBrush(boya.Ana), 2), r.Deflate(1));
    }
}

// Oyunun arkasındaki duvar: ton sür ton sekiz köşeli yıldız örgüsü
public class Duvar : CanliKontrol
{
    static readonly Geometry Yildiz = YildizKur();

    public static readonly StyledProperty<IBrush?> ZeminProperty = AvaloniaProperty.Register<Duvar, IBrush?>(nameof(Zemin));
    public static readonly StyledProperty<IBrush?> CizgiProperty = AvaloniaProperty.Register<Duvar, IBrush?>(nameof(Cizgi));
    public IBrush? Zemin { get => GetValue(ZeminProperty); set => SetValue(ZeminProperty, value); }
    public IBrush? Cizgi { get => GetValue(CizgiProperty); set => SetValue(CizgiProperty, value); }

    static Duvar() => AffectsRender<Duvar>(ZeminProperty, CizgiProperty);

    public override void Render(DrawingContext ctx)
    {
        ctx.FillRectangle(Zemin ?? Brushes.Navy, new Rect(Bounds.Size));
        const double adim = 72;
        var kalem = new Pen(Cizgi, 0.035);
        for (double y = 0; y < Bounds.Height + adim; y += adim)
            for (double x = 0; x < Bounds.Width + adim; x += adim)
                using (ctx.PushTransform(Matrix.CreateScale(adim / 2, adim / 2) * Matrix.CreateTranslation(x, y)))
                    ctx.DrawGeometry(null, kalem, Yildiz);
    }

    // Uçları komşu yıldızlara değen sekiz köşeli yıldız + iç kare
    static Geometry YildizKur()
    {
        var g = new StreamGeometry();
        using var c = g.Open();
        for (int i = 0; i < 16; i++)
        {
            double a = i * Math.PI / 8, r = i % 2 == 0 ? 1 : 0.765;
            var p = new Point(Math.Cos(a) * r, Math.Sin(a) * r);
            if (i == 0) c.BeginFigure(p, false); else c.LineTo(p);
        }
        c.EndFigure(true);
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4 + Math.PI / 8;
            var p = new Point(Math.Cos(a) * 0.42, Math.Sin(a) * 0.42);
            if (i == 0) c.BeginFigure(p, false); else c.LineTo(p);
        }
        c.EndFigure(true);
        return g;
    }
}
