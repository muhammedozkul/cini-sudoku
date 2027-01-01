using Avalonia;
using Avalonia.Media;
using CiniSudoku.Mantik;

namespace CiniSudoku.Gorunum;

// Bir çini panosunun boyaları. Ana: madalyon ve dallar, Cicek: büyük çiçekler.
public record CiniBoya(Color Ana, Color Cicek, Color Ikinci, Color Yaprak, Color Sir);

// Dokuz kutuluk çini panosunu vektörle çizer; resim dosyası yoktur.
// Her kutu kendi içinde [-1, 1] birimlik bir alanda çizilir, kenar ve köşeler döndürülerek çoğaltılır.
public static class Motif
{
    static readonly Geometry LaleOrta = Geometry.Parse("M0,-1 C0.3,-0.55 0.3,0.1 0,0.5 C-0.3,0.1 -0.3,-0.55 0,-1 Z");
    static readonly Geometry LaleSol = Geometry.Parse("M0,0.55 C-0.5,0.5 -0.66,0.02 -0.47,-0.42 C-0.4,-0.6 -0.5,-0.8 -0.68,-0.9 C-0.28,-0.9 -0.06,-0.45 -0.05,0 C-0.04,0.25 -0.02,0.42 0,0.55 Z");
    static readonly Geometry LaleDamar = Geometry.Parse("M0,-0.72 C0.1,-0.4 0.1,0 0,0.25 C-0.1,0 -0.1,-0.4 0,-0.72 Z");
    static readonly Geometry Saz = Geometry.Parse("M0,0 C-0.3,-0.15 -0.5,-0.55 -0.34,-1 C-0.3,-0.86 -0.2,-0.8 -0.1,-0.74 C0.16,-0.55 0.16,-0.2 0,0 Z");
    static readonly Geometry SazDamar = Geometry.Parse("M0,-0.06 C-0.08,-0.35 -0.16,-0.6 -0.3,-0.86");
    static readonly Geometry Damla = Geometry.Parse("M0,0 C-0.5,-0.3 -0.45,-0.85 0,-1 C0.45,-0.85 0.5,-0.3 0,0 Z");
    static readonly Geometry Sivri = Geometry.Parse("M0,0 C-0.42,-0.25 -0.4,-0.62 0,-1 C0.4,-0.62 0.42,-0.25 0,0 Z");
    static readonly Geometry Karanfil = KaranfilKur();
    static readonly Geometry Semse = Dilimli(16, 0.95, 0.84);
    static readonly Geometry Halka = Dilimli(8, 0.62, 0.5);

    public static CiniBoya Boya(Seviye seviye, bool koyu)
    {
        Color kobalt = Color.Parse(koyu ? "#5C8BF0" : "#1F4FB5"), firuze = Color.Parse(koyu ? "#35C2BE" : "#12979B"),
              mercan = Color.Parse(koyu ? "#FF7A5E" : "#DB4630"), yaprak = Color.Parse(koyu ? "#4FB583" : "#2F8A5B"),
              sir = Color.Parse(koyu ? "#13224A" : "#FBFDFD");
        return seviye switch
        {
            Seviye.Kolay => new(kobalt, mercan, firuze, yaprak, sir),
            Seviye.Orta => new(firuze, kobalt, mercan, yaprak, sir),
            Seviye.Zor => new(kobalt, firuze, mercan, yaprak, sir),
            _ => new(mercan, kobalt, firuze, yaprak, sir)
        };
    }

    // ilerleme 0..1: çininin fırından çıkışı (büyüyerek belirir)
    public static void Kutu(DrawingContext ctx, Rect alan, int kutu, Seviye seviye, CiniBoya boya, double ilerleme = 1)
    {
        if (ilerleme <= 0) return;
        double olcek = alan.Width / 2 * (0.6 + 0.4 * ilerleme);
        int donus = kutu switch { 0 or 1 => 0, 2 or 5 => 90, 8 or 7 => 180, 6 or 3 => 270, _ => 0 };

        using var kirp = ctx.PushClip(alan);
        using var saydam = ctx.PushOpacity(Math.Min(1, ilerleme * 1.4));
        using var yer = ctx.PushTransform(
            Matrix.CreateRotation(donus * Math.PI / 180) * Matrix.CreateScale(olcek, olcek)
            * Matrix.CreateTranslation(alan.Center.X, alan.Center.Y));

        var f = new Firca(ctx, boya);
        if (kutu == 4) Orta(f, seviye);
        else if (kutu % 2 == 1) Kenar(f, seviye);
        else Kose(f, seviye);
    }

    // Panonun tam ortası: on altı dilimli şemse
    static void Orta(Firca f, Seviye seviye)
    {
        f.Dolu(Semse, f.Ana);
        for (int i = 0; i < 16; i++)
            f.Dolu(Damla, i % 2 == 0 ? f.Sir : f.Ikinci, 0, 0, 0.13, i * 22.5, kaydir: 0.68);
        f.Dolu(Halka, f.Sir);
        for (int i = 0; i < 8; i++)
            f.Dolu(Sivri, i % 2 == 0 ? f.Cicek : f.Yaprak, 0, 0, i % 2 == 0 ? 0.52 : 0.44, i * 45);
        Penc(f, 0, 0, 0.24, f.Ikinci, f.Sir);
    }

    // Kenar ortaları: merkeze dönük kökten yükselen buket
    static void Kenar(Firca f, Seviye seviye)
    {
        f.Cizgi("M0,1 C0.02,0.6 0,0.3 0,-0.2", f.Yaprak, 0.045);
        f.Cizgi("M0,0.8 C-0.1,0.45 -0.5,0.5 -0.58,0.02", f.Yaprak, 0.035);
        f.Cizgi("M0,0.8 C0.1,0.45 0.5,0.5 0.58,0.02", f.Yaprak, 0.035);
        f.Cizgi("M-1,0 C-0.9,0.25 -0.72,0.5 -0.34,0.46", f.Ana, 0.035);
        f.Cizgi("M1,0 C0.9,0.25 0.72,0.5 0.34,0.46", f.Ana, 0.035);

        YaprakCiz(f, -0.06, 0.78, 0.62, -62, false);
        YaprakCiz(f, 0.06, 0.78, 0.62, 62, true);
        f.Dolu(Damla, f.Ana, 0, 1.02, 0.3, -38);
        f.Dolu(Damla, f.Ana, 0, 1.02, 0.3, 38);
        f.Dolu(Damla, f.Ikinci, 0, 1.02, 0.34, 0);

        Cicek(f, seviye, 0, -0.28, 0.6, 0, buyuk: true);
        Cicek(f, seviye, -0.6, -0.16, 0.33, -14, buyuk: false);
        Cicek(f, seviye, 0.6, -0.16, 0.33, 14, buyuk: false);
        Penc(f, -0.8, 0.36, 0.13, f.Ikinci, f.Sir);
        Penc(f, 0.8, 0.36, 0.13, f.Ikinci, f.Sir);
        f.Dolu(Damla, f.Ana, -0.36, -0.72, 0.17, -30);
        f.Dolu(Damla, f.Ana, 0.36, -0.72, 0.17, 30);
        f.Dolu(Damla, f.Ikinci, -0.82, -0.72, 0.15, 20);
        f.Dolu(Damla, f.Ikinci, 0.82, -0.72, 0.15, -20);
    }

    // Köşeler: dilimli çeyrek madalyon ve merkeze bakan hatayi
    static void Kose(Firca f, Seviye seviye)
    {
        f.Dolu(Semse, f.Ana, -1, -1, 1.02, 0);
        for (int i = 0; i < 5; i++)
            f.Dolu(Sivri, i % 2 == 0 ? f.Sir : f.Ikinci, -1, -1, i % 2 == 0 ? 0.3 : 0.24, 90 + i * 22.5, kaydir: 0.48);
        f.Dolu(Halka, f.Sir, -1, -1, 0.7, 0);
        f.Dolu(Halka, f.Cicek, -1, -1, 0.48, 0);

        f.Cizgi("M1,0 C0.8,-0.3 0.45,-0.35 0.2,-0.12", f.Ana, 0.035);
        f.Cizgi("M0,1 C-0.3,0.8 -0.35,0.45 -0.12,0.2", f.Ana, 0.035);
        f.Cizgi("M0.72,-0.22 C0.66,-0.5 0.5,-0.62 0.38,-0.7", f.Yaprak, 0.03);
        f.Cizgi("M-0.22,0.72 C-0.5,0.66 -0.62,0.5 -0.7,0.38", f.Yaprak, 0.03);
        YaprakCiz(f, 0.5, -0.24, 0.5, 118, true);
        YaprakCiz(f, -0.24, 0.5, 0.5, 152, false);
        Penc(f, 0.36, -0.74, 0.17, f.Ikinci, f.Sir);
        Penc(f, -0.74, 0.36, 0.17, f.Ikinci, f.Sir);
        Penc(f, 0.84, -0.66, 0.11, f.Cicek, f.Sir);
        Penc(f, -0.66, 0.84, 0.11, f.Cicek, f.Sir);

        Hatayi(f, 0.16, 0.16, 0.52, 135);
        f.Dolu(Damla, f.Ana, 0.84, 0.5, 0.16, 60);
        f.Dolu(Damla, f.Ana, 0.5, 0.84, 0.16, 210);
    }

    static void Cicek(Firca f, Seviye seviye, double x, double y, double boy, double aci, bool buyuk)
    {
        switch (seviye)
        {
            case Seviye.Kolay: Lale(f, x, y, boy, aci); break;
            case Seviye.Orta: KaranfilCiz(f, x, y, boy, aci); break;
            case Seviye.Zor: if (buyuk) Hatayi(f, x, y, boy, aci); else Lale(f, x, y, boy, aci); break;
            default: if (buyuk) KaranfilCiz(f, x, y, boy, aci); else Lale(f, x, y, boy, aci); break;
        }
    }

    static void Lale(Firca f, double x, double y, double boy, double aci)
    {
        f.Dolu(LaleSol, f.Cicek, x, y, boy, aci);
        f.Dolu(LaleSol, f.Cicek, x, y, boy, aci, ayna: true);
        f.Dolu(LaleOrta, f.Sir, x, y, boy * 1.06, aci);
        f.Dolu(LaleOrta, f.Cicek, x, y, boy * 0.94, aci);
        f.Dolu(LaleDamar, f.Ikinci, x, y, boy * 0.8, aci);
    }

    static void KaranfilCiz(Firca f, double x, double y, double boy, double aci)
    {
        f.Dolu(Karanfil, f.Cicek, x, y, boy, aci);
        for (int i = -2; i <= 2; i++)
            f.Dolu(Sivri, i % 2 == 0 ? f.Sir : f.Ikinci, x, y, boy * 0.34, aci + i * 23, kaydir: 1.5, tabanY: 1.03);
        // Çanak: çiçeğin dibinde, sapın ucunda
        double a = aci * Math.PI / 180;
        f.Dolu(Damla, f.Yaprak, x - Math.Sin(a) * boy * 0.72, y + Math.Cos(a) * boy * 0.72, boy * 0.5, aci);
    }

    // Hatayi: kat kat açılmış üsluplaşmış çiçek
    static void Hatayi(Firca f, double x, double y, double boy, double aci)
    {
        for (int i = -3; i <= 3; i++)
            f.Dolu(Sivri, f.Cicek, x, y, boy * (1.0 - Math.Abs(i) * 0.07), aci + i * 32);
        for (int i = -2; i <= 2; i++)
            f.Dolu(Sivri, f.Sir, x, y, boy * 0.72, aci + i * 32);
        for (int i = -2; i <= 2; i++)
            f.Dolu(Sivri, i % 2 == 0 ? f.Ikinci : f.Ana, x, y, boy * 0.6, aci + i * 32);
        Penc(f, x, y, boy * 0.3, f.Sir, f.Ana);
    }

    static void Penc(Firca f, double x, double y, double boy, IBrush yaprak, IBrush goz)
    {
        for (int i = 0; i < 6; i++) f.Dolu(Damla, yaprak, x, y, boy, i * 60);
        f.Daire(goz, x, y, boy * 0.3);
    }

    static void YaprakCiz(Firca f, double x, double y, double boy, double aci, bool ayna)
    {
        f.Dolu(Saz, f.Yaprak, x, y, boy, aci, ayna);
        f.Cizgi(SazDamar, f.Sir, 0.05, x, y, boy, aci, ayna);
    }

    // Kenarı dalgalı daire (şemse dilimleri)
    static Geometry Dilimli(int dilim, double dis, double ic)
    {
        var g = new StreamGeometry();
        using var c = g.Open();
        Point P(double a, double r) => new(Math.Cos(a) * r, Math.Sin(a) * r);
        double adim = Math.PI * 2 / dilim;
        c.BeginFigure(P(-adim / 2, ic), true);
        for (int i = 0; i < dilim; i++)
            c.CubicBezierTo(P((i - 0.38) * adim, dis * 1.02), P((i + 0.38) * adim, dis * 1.02), P((i + 0.5) * adim, ic));
        c.EndFigure(true);
        return g;
    }

    // Yelpaze biçimli, ucu tırtıklı karanfil
    static Geometry KaranfilKur()
    {
        var g = new StreamGeometry();
        using var c = g.Open();
        Point P(double derece, double r)
        {
            double a = (derece - 90) * Math.PI / 180;
            return new Point(Math.Cos(a) * r, Math.Sin(a) * r + 0.35);
        }
        c.BeginFigure(P(0, 0), true);
        const int dis = 15;
        for (int i = 0; i <= dis; i++)
        {
            double derece = -62 + 124.0 * i / dis;
            bool bosluk = i % 3 == 0;
            c.LineTo(P(derece, bosluk ? 0.92 : 1.12));
            if (i < dis) c.LineTo(P(derece + 62.0 / dis, bosluk || (i + 1) % 3 == 0 ? 1.06 : 1.0));
        }
        c.EndFigure(true);
        return g;
    }

    // Çizim yardımcıları: birim boydaki şekli yerine taşır, çevirir, büyütür
    class Firca(DrawingContext ctx, CiniBoya b)
    {
        public readonly IBrush Ana = new SolidColorBrush(b.Ana), Cicek = new SolidColorBrush(b.Cicek),
            Ikinci = new SolidColorBrush(b.Ikinci), Yaprak = new SolidColorBrush(b.Yaprak), Sir = new SolidColorBrush(b.Sir);

        // kaydir: şekli kendi ekseninde merkezden uzaklaştırır; tabanY: dönme merkezini aşağı alır
        static Matrix Yer(double x, double y, double boy, double aci, bool ayna, double kaydir, double tabanY)
        {
            double r = aci * Math.PI / 180;
            return Matrix.CreateScale(ayna ? -boy : boy, boy) * Matrix.CreateTranslation(0, -kaydir * (tabanY > 0 ? boy : 1))
                   * Matrix.CreateRotation(r) * Matrix.CreateTranslation(x, y + tabanY * boy);
        }

        public void Dolu(Geometry g, IBrush firca, double x = 0, double y = 0, double boy = 1, double aci = 0,
            bool ayna = false, double kaydir = 0, double tabanY = 0)
        {
            using var _ = ctx.PushTransform(Yer(x, y, boy, aci, ayna, kaydir, tabanY));
            ctx.DrawGeometry(firca, null, g);
        }

        public void Cizgi(string yol, IBrush firca, double kalinlik) => Cizgi(Geometry.Parse(yol), firca, kalinlik);

        public void Cizgi(Geometry g, IBrush firca, double kalinlik, double x = 0, double y = 0, double boy = 1,
            double aci = 0, bool ayna = false)
        {
            using var _ = ctx.PushTransform(Yer(x, y, boy, aci, ayna, 0, 0));
            ctx.DrawGeometry(null, new Pen(firca, kalinlik, lineCap: PenLineCap.Round), g);
        }

        public void Daire(IBrush firca, double x, double y, double r) => ctx.DrawEllipse(firca, null, new Point(x, y), r, r);
    }
}
