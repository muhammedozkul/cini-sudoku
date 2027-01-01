using Avalonia;
using Avalonia.Media;

namespace CiniSudoku.Gorunum;

// Panonun etrafındaki kobalt bordür: arka arkaya dizilmiş palmetler ve köşe çiçekleri.
public static class Cerceve
{
    static readonly Geometry Palmet = Geometry.Parse(
        "M0,0.5 C-0.5,0.3 -0.5,-0.3 0,-0.5 C0.5,-0.3 0.5,0.3 0,0.5 Z");

    public static double Kalinlik(double boy) => Math.Round(boy * 0.042);

    public static void Ciz(DrawingContext ctx, double boy, bool koyu)
    {
        double k = Kalinlik(boy);
        IBrush zemin = new SolidColorBrush(Color.Parse(koyu ? "#2B52B8" : "#12337F"));
        IBrush acik = new SolidColorBrush(Color.Parse(koyu ? "#BFD4FF" : "#F3F9FA"));
        IBrush firuze = new SolidColorBrush(Color.Parse(koyu ? "#35C2BE" : "#1DA9AB"));
        IBrush mercan = new SolidColorBrush(Color.Parse(koyu ? "#FF8468" : "#E2553E"));

        ctx.DrawRectangle(zemin, null, new Rect(0, 0, boy, boy), 6, 6);

        const int adet = 27;
        double ara = (boy - 2 * k) / adet, orta = k / 2;
        for (int i = 0; i < adet; i++)
        {
            double p = k + ara * (i + 0.5);
            IBrush f = i % 2 == 0 ? acik : firuze;
            double en = i % 2 == 0 ? k * 0.56 : k * 0.34;
            Sekil(ctx, f, p, orta, en, 0);
            Sekil(ctx, f, p, boy - orta, en, 0);
            Sekil(ctx, f, orta, p, en, 90);
            Sekil(ctx, f, boy - orta, p, en, 90);
        }
        foreach (double x in new[] { orta, boy - orta })
            foreach (double y in new[] { orta, boy - orta })
            {
                for (int i = 0; i < 4; i++) Sekil(ctx, acik, x, y, k * 0.8, i * 45);
                ctx.DrawEllipse(mercan, null, new Point(x, y), k * 0.15, k * 0.15);
            }
    }

    static void Sekil(DrawingContext ctx, IBrush firca, double x, double y, double boy, double aci)
    {
        using var _ = ctx.PushTransform(Matrix.CreateScale(boy * 0.72, boy) * Matrix.CreateRotation(aci * Math.PI / 180)
                                        * Matrix.CreateTranslation(x, y));
        ctx.DrawGeometry(firca, null, Palmet);
    }
}
