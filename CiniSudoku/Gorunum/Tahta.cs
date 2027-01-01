using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using CiniSudoku.Mantik;

namespace CiniSudoku.Gorunum;

// Sudoku tahtası: sayılar, notlar, vurgular ve çözüldükçe açılan çiniler.
public class Tahta : CanliKontrol
{
    static readonly Typeface Rakam = new(new FontFamily("avares://CiniSudoku/Varliklar/Yazi#Philosopher"), weight: FontWeight.Bold);
    static readonly Typeface NotRakam = new(new FontFamily("avares://CiniSudoku/Varliklar/Yazi#Alegreya Sans"), weight: FontWeight.Bold);

    // Hiç başlamamış animasyon için çok eski, kapalı çini için gelecekteki bir an
    const double Eski = -1000, Kapali = double.PositiveInfinity;

    readonly double[] kutuAni = new double[9], yazmaAni = new double[81], hataAni = new double[81], dalgaAni = new double[81];
    readonly ResimOnbellek onbellek = new();
    double zaferAni = Kapali;
    Renkler renk = Renkler.Acik;

    record Renkler(Color Sir, Color Verili, Color Senin, Color Yanlis, Color Not, Color Ince, Color Kalin,
        Color Komsu, Color Ayni, Color Secim, Color Ipucu, Color Elenen)
    {
        public static readonly Renkler Acik = new(
            Sir: Color.Parse("#FBFDFD"), Verili: Color.Parse("#14265C"), Senin: Color.Parse("#0A7378"),
            Yanlis: Color.Parse("#C7321C"), Not: Color.Parse("#44577F"), Ince: Color.Parse("#B9CBDC"),
            Kalin: Color.Parse("#2C4A94"), Komsu: Color.Parse("#262F7BC4"), Ayni: Color.Parse("#5A3BB8BE"),
            Secim: Color.Parse("#C7321C"), Ipucu: Color.Parse("#66F2B84B"), Elenen: Color.Parse("#C7321C"));

        public static readonly Renkler Koyu = new(
            Sir: Color.Parse("#13224A"), Verili: Color.Parse("#F2F6FF"), Senin: Color.Parse("#62DDD8"),
            Yanlis: Color.Parse("#FF8C74"), Not: Color.Parse("#B4C5EA"), Ince: Color.Parse("#2D427C"),
            Kalin: Color.Parse("#7FA2F0"), Komsu: Color.Parse("#2E6A95F5"), Ayni: Color.Parse("#6637A5B5"),
            Secim: Color.Parse("#FF8C74"), Ipucu: Color.Parse("#66D99A2B"), Elenen: Color.Parse("#FF8C74"));
    }

    public Oyun? Oyun { get; private set; }
    public int Secili { get; set; } = 40;
    public int VurguSayi { get; set; }
    public List<Adim>? Ipucu { get; set; } // gerekçe zinciri; son adım sayıyı yerleştirir
    public int IpucuAdim { get; set; }     // şu an anlatılan adım
    public bool Gizli { get; set; }

    public bool Koyu
    {
        set { renk = value ? Renkler.Koyu : Renkler.Acik; koyu = value; InvalidateVisual(); }
    }
    bool koyu;

    public event Action<int>? HucreSecildi;

    public void Ac(Oyun oyun)
    {
        Oyun = oyun;
        Ipucu = null;
        zaferAni = Kapali;
        Array.Fill(yazmaAni, Eski);
        Array.Fill(hataAni, Eski);
        Array.Fill(dalgaAni, Eski);
        for (int k = 0; k < 9; k++) kutuAni[k] = oyun.KutuTamam(k) ? Eski : Kapali;
        InvalidateVisual();
    }

    // Tahta değiştikten sonra çağrılır: yeni tamamlanan çinileri açar, bozulanları kapatır. Açılan kutu sayısını verir.
    public int Yenile()
    {
        int acilan = 0;
        for (int k = 0; k < 9; k++)
        {
            bool tamam = Oyun!.KutuTamam(k);
            if (tamam && double.IsPositiveInfinity(kutuAni[k])) { kutuAni[k] = Simdi; acilan++; Oynat(1); }
            else if (!tamam) kutuAni[k] = Kapali;
        }
        InvalidateVisual();
        return acilan;
    }

    public void YazildiGoster(int hucre, bool dogru)
    {
        (dogru ? yazmaAni : hataAni)[hucre] = Simdi;
        if (dogru)
            foreach (int b in new[] { Izgara.Satir(hucre), 9 + Izgara.Sutun(hucre) })
                if (Oyun!.BirimTamam(b))
                    foreach (int h in Izgara.Birimler[b])
                        dalgaAni[h] = Simdi + 0.04 * (Math.Abs(Izgara.Satir(h) - Izgara.Satir(hucre)) + Math.Abs(Izgara.Sutun(h) - Izgara.Sutun(hucre)));
        Oynat(1);
    }

    public void ZaferGoster()
    {
        zaferAni = Simdi + (Animasyon ? 0.7 : 0); // önce son çini açılsın
        Oynat(3);
    }

    protected override Size MeasureOverride(Size alan)
    {
        double b = Math.Min(alan.Width, alan.Height);
        return double.IsInfinity(b) ? new Size(400, 400) : new Size(b, b);
    }

    double Boy => Math.Min(Bounds.Width, Bounds.Height);

    public int HucreBul(Point p)
    {
        double k = Cerceve.Kalinlik(Boy), h = (Boy - 2 * k) / 9;
        int satir = (int)Math.Floor((p.Y - k) / h), sutun = (int)Math.Floor((p.X - k) / h);
        return satir is >= 0 and < 9 && sutun is >= 0 and < 9 ? satir * 9 + sutun : -1;
    }

    public Point HucreMerkezi(int hucre)
    {
        double k = Cerceve.Kalinlik(Boy), h = (Boy - 2 * k) / 9;
        return new Point(k + (Izgara.Sutun(hucre) + 0.5) * h, k + (Izgara.Satir(hucre) + 0.5) * h);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        int h = HucreBul(e.GetPosition(this));
        if (h >= 0 && !Gizli) HucreSecildi?.Invoke(h);
    }

    public override void Render(DrawingContext ctx)
    {
        double boy = Boy;
        if (boy < 50) return;
        double olcekEkran = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        object surum = (boy, olcekEkran, koyu, Oyun?.Bulmaca.Seviye);
        onbellek.Ciz(ctx, -1, surum, new Rect(0, 0, boy, boy), olcekEkran, c => Cerceve.Ciz(c, boy, koyu));
        double kenar = Cerceve.Kalinlik(boy), h = (boy - 2 * kenar) / 9;
        var alan = new Rect(kenar, kenar, 9 * h, 9 * h);
        ctx.FillRectangle(F(renk.Sir), alan);

        if (Oyun == null || Gizli)
        {
            Cizgiler(ctx, kenar, h, 1);
            return;
        }

        bool zafer = !double.IsPositiveInfinity(zaferAni);
        Ciniler(ctx, kenar, h, zafer, surum, olcekEkran);
        if (!zafer) Vurgular(ctx, kenar, h);
        Cizgiler(ctx, kenar, h, zafer ? 1 - Oran(zaferAni, 1.2) : 1);
        for (int i = 0; i < 81; i++) Hucre(ctx, i, HucreAlani(i, kenar, h), zafer);
        if (!zafer) Secim(ctx, HucreAlani(Secili, kenar, h));
    }

    static Rect HucreAlani(int i, double kenar, double h) =>
        new(kenar + Izgara.Sutun(i) * h, kenar + Izgara.Satir(i) * h, h, h);

    void Ciniler(DrawingContext ctx, double kenar, double h, bool zafer, object surum, double olcekEkran)
    {
        Seviye seviye = Oyun!.Bulmaca.Seviye;
        CiniBoya boya = Motif.Boya(seviye, koyu);
        var birim = new Rect(0, 0, 3 * h, 3 * h);
        for (int k = 0; k < 9; k++)
        {
            if (double.IsPositiveInfinity(kutuAni[k])) continue;
            double acilis = Oran(kutuAni[k], 0.9);
            // Yeni açılan çini önce canlı parlar, sonra sayılar okunsun diye sırın altına çekilir
            double canli = koyu ? 0.34 : 0.27;
            double opaklik = canli + (1 - canli) * Math.Sin(Math.Min(1, acilis) * Math.PI) * 0.8;
            if (zafer) opaklik = Math.Max(opaklik, canli + (1 - canli) * Oran(zaferAni, 1.2, 0.05 * k));
            double buyume = 0.6 + 0.4 * Yumusak(acilis);
            int kutu = k;
            using (ctx.PushOpacity(opaklik))
            using (ctx.PushTransform(Matrix.CreateTranslation(-1.5 * h, -1.5 * h) * Matrix.CreateScale(buyume, buyume)
                                     * Matrix.CreateTranslation(kenar + (k % 3 * 3 + 1.5) * h, kenar + (k / 3 * 3 + 1.5) * h)))
                onbellek.Ciz(ctx, k, surum, birim, olcekEkran, c => Motif.Kutu(c, birim, kutu, seviye, boya));
        }
    }

    void Vurgular(DrawingContext ctx, double kenar, double h)
    {
        for (int i = 0; i < 81; i++)
        {
            Rect r = HucreAlani(i, kenar, h);
            if (Ipucu != null)
            {
                if (Ipucu[IpucuAdim].Kanit.Contains(i)) ctx.FillRectangle(F(renk.Ipucu), r);
                continue;
            }
            if (VurguSayi != 0 && Oyun!.Tablo[i] == VurguSayi) ctx.FillRectangle(F(renk.Ayni), r);
            else if (i == Secili || Izgara.Komsu(i, Secili)) ctx.FillRectangle(F(renk.Komsu), r);

            double dalga = Oran(dalgaAni[i], 0.5);
            if (dalga is > 0 and < 1)
                ctx.FillRectangle(new SolidColorBrush(renk.Senin, 0.45 * Math.Sin(dalga * Math.PI)), r);
        }
    }

    void Cizgiler(DrawingContext ctx, double kenar, double h, double opaklik)
    {
        if (opaklik <= 0) return;
        using var _ = ctx.PushOpacity(opaklik);
        var ince = new Pen(F(renk.Ince), 1);
        var kalin = new Pen(F(renk.Kalin), Math.Max(2, h / 24));
        foreach (bool kutuCizgisi in new[] { false, true }) // kalınlar üstte kalsın
            for (int i = 1; i < 9; i++)
            {
                if (i % 3 == 0 != kutuCizgisi) continue;
                double p = kenar + i * h;
                ctx.DrawLine(kutuCizgisi ? kalin : ince, new Point(p, kenar), new Point(p, kenar + 9 * h));
                ctx.DrawLine(kutuCizgisi ? kalin : ince, new Point(kenar, p), new Point(kenar + 9 * h, p));
            }
    }

    void Hucre(DrawingContext ctx, int i, Rect r, bool zafer)
    {
        int sayi = Oyun!.Tablo[i];
        if (sayi == 0) { Notlar(ctx, i, r); return; }

        bool yanlis = Oyun.Yanlis(i);
        Color c = Oyun.Verili(i) ? renk.Verili : yanlis ? renk.Yanlis : renk.Senin;
        double opaklik = zafer ? 1 - Oran(zaferAni, 0.5, 0.06 * (Izgara.Satir(i) + Izgara.Sutun(i))) : 1;
        if (opaklik <= 0) return;

        double pop = Oran(yazmaAni[i], 0.28), titre = Oran(hataAni[i], 0.4);
        double olcek = pop < 1 ? 1 + 0.35 * Math.Sin(pop * Math.PI) : 1;
        double kay = titre < 1 ? Math.Sin(titre * Math.PI * 6) * (1 - titre) * r.Width * 0.12 : 0;

        using var _ = ctx.PushOpacity(opaklik);
        Yazi(ctx, sayi.ToString(), Rakam, r.Width * 0.62 * olcek, c, r.Center + new Vector(kay, 0));
        // Yanlışı yalnız renkle değil, üstü çizili de göster
        if (yanlis)
            ctx.DrawLine(new Pen(F(renk.Yanlis), Math.Max(2, r.Width / 22), lineCap: PenLineCap.Round),
                r.Center + new Vector(-r.Width * 0.3 + kay, r.Height * 0.3), r.Center + new Vector(r.Width * 0.3 + kay, -r.Height * 0.3));
    }

    void Notlar(DrawingContext ctx, int i, Rect r)
    {
        // İpucunun hedefinde notlar yerine gelecek sayı soluk görünür
        if (Ipucu?[IpucuAdim] is { } son && son.Hucre == i)
        {
            using (ctx.PushOpacity(0.5)) Yazi(ctx, son.Sayi.ToString(), Rakam, r.Width * 0.62, renk.Senin, r.Center);
            return;
        }
        int maske = Oyun!.Notlar[i];
        for (int s = 1; s <= 9; s++)
        {
            bool elenen = Ipucu != null && Ipucu.Take(IpucuAdim + 1).Any(a => a.Elenen.Contains((i, s)));
            bool var = (maske & (1 << (s - 1))) != 0;
            if (!var && !elenen) continue;

            var p = new Point(r.X + r.Width * (0.2 + (s - 1) % 3 * 0.3), r.Y + r.Height * (0.2 + (s - 1) / 3 * 0.3));
            bool vurgulu = s == VurguSayi && Ipucu == null;
            if (vurgulu) ctx.DrawEllipse(F(renk.Ayni), null, p, r.Width * 0.15, r.Width * 0.15);
            Yazi(ctx, s.ToString(), NotRakam, r.Width * 0.27, elenen ? renk.Elenen : vurgulu ? renk.Verili : renk.Not, p);
            if (elenen)
                ctx.DrawLine(new Pen(F(renk.Elenen), 1.5), p + new Vector(-r.Width * 0.1, r.Width * 0.1), p + new Vector(r.Width * 0.1, -r.Width * 0.1));
        }
    }

    void Secim(DrawingContext ctx, Rect r)
    {
        double k = Math.Max(2.5, r.Width / 17);
        ctx.DrawRectangle(null, new Pen(F(renk.Secim), k), r.Deflate(k / 2), 3, 3);
    }

    static void Yazi(DrawingContext ctx, string metin, Typeface tip, double boy, Color c, Point merkez)
    {
        var y = new FormattedText(metin, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tip, boy, F(c));
        ctx.DrawText(y, new Point(merkez.X - y.Width / 2, merkez.Y - y.Height / 2));
    }

    static readonly Dictionary<Color, IBrush> fircalar = [];
    static IBrush F(Color c) => fircalar.TryGetValue(c, out var f) ? f : fircalar[c] = new SolidColorBrush(c).ToImmutable();
}
