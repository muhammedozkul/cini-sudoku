using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CiniSudoku.Ekranlar;
using CiniSudoku.Gorunum;
using CiniSudoku.Mantik;

namespace CiniSudoku.Testler;

// Gerçek pencereyi klavye ve fareyle oynar.
public class EkranTestleri : IDisposable
{
    readonly string klasor = Directory.CreateTempSubdirectory("cini-ekran-").FullName;
    string Dosya => System.IO.Path.Combine(klasor, "kayit.json");
    public void Dispose() => Directory.Delete(klasor, true);

    AnaPencere Ac(double en = 1120, double boy = 760, bool koyu = false, bool animasyon = false)
    {
        Kayit k = Kayit.Ac(Dosya);
        k.Animasyon = animasyon;
        k.Tema = koyu ? "koyu" : "acik";
        var w = new AnaPencere(k) { Width = en, Height = boy };
        w.Show();
        w.Activate();
        return w;
    }

    static T Bul<T>(Visual kok, string ad) where T : Control =>
        kok.GetVisualDescendants().OfType<T>().First(c => c.Name == ad);

    static OyunEkrani Ekran(AnaPencere w) => Bul<OyunEkrani>(w, "Oyun");
    static Tahta TahtaAl(AnaPencere w) => Bul<Tahta>(Ekran(w), "Tahta");
    static string Mesaj(AnaPencere w) => Bul<TextBlock>(w, "MesajBaslik").Text ?? "";
    static void Tikla(Button d) => d.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    static void Bas(AnaPencere w, Key k, RawInputModifiers m = RawInputModifiers.None)
    {
        w.KeyPress(k, m, PhysicalKey.None, null);
        w.KeyRelease(k, m, PhysicalKey.None, null);
    }

    static async Task<Oyun> Baslat(AnaPencere w, int seviye)
    {
        Tikla((Button)Bul<Avalonia.Controls.Primitives.UniformGrid>(w, "Seviyeler").Children[seviye]);
        w.UpdateLayout(); // gizli ekranın içi ilk yerleşimde kurulur
        for (int i = 0; i < 200 && (TahtaAl(w).Gizli || TahtaAl(w).Oyun == null); i++) await Task.Delay(20);
        return TahtaAl(w).Oyun!;
    }

    static void HucreTikla(AnaPencere w, int h)
    {
        Tahta t = TahtaAl(w);
        Point p = t.TranslatePoint(t.HucreMerkezi(h), w)!.Value;
        w.MouseDown(p, MouseButton.Left);
        w.MouseUp(p, MouseButton.Left);
    }

    static void Yaz(AnaPencere w, int h, int sayi)
    {
        HucreTikla(w, h);
        Bas(w, Key.D0 + sayi);
    }

    static int[] Boslar(Oyun o) => Enumerable.Range(0, 81).Where(h => o.Tablo[h] == 0).ToArray();

    [Fact]
    public Task Bastan_sona_oynanir_ve_rekor_yazilir() => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac();
        Oyun o = await Baslat(w, 0);
        foreach (int h in Boslar(o)) Yaz(w, h, o.Bulmaca.Cozum[h]);
        Assert.True(o.Bitti);
        Assert.Equal(0, o.Hata);
        Assert.True(Bul<Border>(w, "SonKart").IsVisible);
        Assert.Contains("rekor", Bul<TextBlock>(w, "SonBaslik").Text);
        Bas(w, Key.Escape);
        Assert.True(Bul<MenuEkrani>(w, "Menu").IsVisible);
        Assert.False(Bul<Button>(w, "Devam").IsVisible);
        Assert.Equal(1, Kayit.Ac(Dosya).Ozet(Seviye.Kolay).Tamamlanan);
        w.Close();
    });

    [Fact]
    public Task Uc_hata_ikinci_sans_ve_yeniden_acinca_devam() => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac();
        Oyun o = await Baslat(w, 1);
        int h = Boslar(o)[0], d = o.Bulmaca.Cozum[h];
        Yaz(w, h, d % 9 + 1);
        Assert.StartsWith("Buraya", Mesaj(w));
        Yaz(w, h, (d + 1) % 9 + 1);
        Bas(w, Key.H); // yanlış varken ipucu yerine uyarı
        Assert.Equal("Önce bunu düzelt", Mesaj(w));
        Assert.Equal(0, o.IpucuSayisi);
        Yaz(w, h, (d + 2) % 9 + 1);
        Assert.True(o.Kaybetti);
        Assert.True(Bul<Border>(w, "SonKart").IsVisible);
        Yaz(w, Boslar(o)[0], 1); // son ekranda tahta kilitli
        Assert.Equal(3, o.Hata);

        // Kapat aç: kaybedilmiş oyun yine son ekranla gelmeli
        w.Close();
        w = Ac();
        Tikla(Bul<Button>(w, "Devam"));
        w.UpdateLayout();
        Assert.True(Bul<Border>(w, "SonKart").IsVisible);
        Tikla(Bul<Button>(w, "IkinciSans"));
        o = TahtaAl(w).Oyun!;
        Yaz(w, h, d);
        Assert.Equal(d, o.Tablo[h]);
        Assert.True(Ekran(w).IsVisible);
        w.Close();
    });

    [Fact]
    public Task Not_geri_alma_ipucu_duraklatma_tuslari() => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac();
        Oyun o = await Baslat(w, 3);
        int h = Boslar(o)[0];
        HucreTikla(w, h);
        Assert.Equal(h, TahtaAl(w).Secili);
        Bas(w, Key.D3, RawInputModifiers.Shift);
        Bas(w, Key.N);
        Bas(w, Key.D5);
        Assert.Equal(0b10100, o.Notlar[h]);
        Bas(w, Key.N);
        Bas(w, Key.Z, RawInputModifiers.Meta);
        Assert.Equal(0b100, o.Notlar[h]);
        Bas(w, Key.Z, RawInputModifiers.Meta | RawInputModifiers.Shift);
        Assert.Equal(0b10100, o.Notlar[h]);
        Bas(w, Key.Back);
        Assert.Equal(0, o.Notlar[h]);

        Bas(w, Key.H);
        int hedef = TahtaAl(w).Ipucu![^1].Hucre, adet = TahtaAl(w).Ipucu!.Count;
        for (int i = 0; i < adet; i++)
        {
            Assert.Equal(0, o.Tablo[hedef]); // son adıma kadar sayı yazılmaz
            Bas(w, Key.H);
        }
        Assert.Equal(o.Bulmaca.Cozum[hedef], o.Tablo[hedef]);
        Assert.Equal(1, o.IpucuSayisi);

        // Duraklatınca tahta gizlenir, sayı yazılamaz, saat durur
        Bas(w, Key.P);
        Assert.True(TahtaAl(w).Gizli);
        TimeSpan sure = o.Sure;
        int[] once = (int[])o.Tablo.Clone();
        for (int s = 1; s <= 9; s++) Bas(w, Key.D0 + s);
        Bas(w, Key.H);
        await Task.Delay(30);
        Assert.Equal(once, o.Tablo);
        Assert.Equal(sure, o.Sure);
        Bas(w, Key.P);
        await Task.Delay(30);
        Assert.True(o.Sure > sure);

        // Ok tuşları kenardan karşıya geçer
        HucreTikla(w, 0);
        Bas(w, Key.Left);
        Assert.Equal(8, TahtaAl(w).Secili);
        Bas(w, Key.Up);
        Assert.Equal(80, TahtaAl(w).Secili);

        // Menüde yarım oyun görünür, yeni oyun önce onay ister
        Bas(w, Key.Escape);
        Assert.True(Bul<Button>(w, "Devam").IsVisible);
        Tikla((Button)Bul<Avalonia.Controls.Primitives.UniformGrid>(w, "Seviyeler").Children[0]);
        Assert.True(Bul<Border>(w, "Onay").IsVisible);
        Tikla(Bul<Button>(w, "OnayHayir"));
        Tikla(Bul<Button>(w, "Devam"));
        w.UpdateLayout();
        Assert.Equal(once, TahtaAl(w).Oyun!.Tablo);
        w.Close();
    });

    // Bakmak için: seyrek görülen durumlar
    [Theory]
    [InlineData(1120, 760)]
    [InlineData(420, 700)]
    public Task Seyrek_durumlar(double en, double boy) => Goruntu.Calistir(async () =>
    {
        // Birkaç elemeli bir ipucuna denk gelen uzman bulmacasını bul
        Oyun uzun = Enumerable.Range(0, 200).Select(t => new Uretici(new Random(t)).Uret(Seviye.Uzman)).Select(b =>
        {
            var o = new Oyun(b, true);
            while (!o.Bitti)
            {
                List<Adim> ipucu = Cozucu.Ipucu(o.Tablo)!;
                if (ipucu.Count >= 3) return o;
                o.Yaz(ipucu[^1].Hucre, ipucu[^1].Sayi);
            }
            return null;
        }).First(o => o != null)!;
        uzun.NotlariDoldur(0);
        Kayit k = Kayit.Ac(Dosya);
        k.YarimOyun = uzun.Kaydet();
        k.Ozetler[Seviye.Kolay] = new SeviyeOzeti { Tamamlanan = 128, EnIyiSaniye = 4005 };
        k.Ozetler[Seviye.Zor] = new SeviyeOzeti { Tamamlanan = 3 };
        k.BitenGunler.Add(MenuEkrani.GunAnahtari(DateTime.Today));
        k.Yaz();

        AnaPencere w = Ac(en, boy);
        w.Kaydet($"dolu-menu-{en}");
        Tikla((Button)Bul<Avalonia.Controls.Primitives.UniformGrid>(w, "Seviyeler").Children[3]);
        w.Kaydet($"onay-{en}");
        Tikla(Bul<Button>(w, "OnayHayir"));
        Tikla(Bul<Button>(w, "Devam"));
        w.UpdateLayout();
        Oyun o = TahtaAl(w).Oyun!;
        Bas(w, Key.H);
        int adim = TahtaAl(w).Ipucu!.Count;
        Assert.True(adim >= 3);
        for (int i = 1; i <= adim; i++)
        {
            w.Kaydet($"ipucu-{i}-{en}");
            var kaydirma = Bul<TextBlock>(w, "Mesaj").FindAncestorOfType<ScrollViewer>()!;
            Assert.True(kaydirma.Extent.Height <= kaydirma.Viewport.Height + 24, $"adım {i} sığmıyor: {kaydirma.Extent.Height:0} / {kaydirma.Viewport.Height:0}");
            if (i < adim) Bas(w, Key.H);
        }
        Assert.Equal(1, o.IpucuSayisi);
        for (int i = 0; i < 3; i++) { int h = Boslar(o)[0]; Yaz(w, h, o.Bulmaca.Cozum[h] % 9 + 1); }
        w.Kaydet($"kayip-{en}");
        w.Close();
        await Task.CompletedTask;
    });

    // Animasyon açıkken: çini açılışının ortası ve sonrasında kare istemenin durması
    [Fact]
    public Task Animasyon_acilir_ve_durur() => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac(animasyon: true);
        Oyun o = await Baslat(w, 1);
        foreach (int h in Boslar(o).Where(h => Izgara.Kutu(h) == 4)) Yaz(w, h, o.Bulmaca.Cozum[h]);
        await Task.Delay(300);
        w.Kaydet("animasyon");
        await Task.Delay(1500);
        w.Kaydet("animasyon-sonu");
        Assert.True(o.KutuTamam(4));
        w.Close();
    });

    // Ekrandaki bir noktanın rengi; yer, kontrolün kendi koordinatında
    static void RenkOl(Avalonia.Media.Imaging.WriteableBitmap resim, AnaPencere w, Control c, double olcek, string ad, Point yer, string beklenen)
    {
        Point p = c.TranslatePoint(yer, w)!.Value * olcek;
        using var kilit = resim.Lock();
        var b = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(kilit.Address + (int)p.Y * kilit.RowBytes + (int)p.X * 4, b, 0, 4);
        bool bgra = kilit.Format == Avalonia.Platform.PixelFormat.Bgra8888;
        var renk = Avalonia.Media.Color.FromRgb(bgra ? b[2] : b[0], b[1], bgra ? b[0] : b[2]);
        var x = Avalonia.Media.Color.Parse(beklenen);
        Assert.True(Math.Abs(renk.R - x.R) + Math.Abs(renk.G - x.G) + Math.Abs(renk.B - x.B) < 30, $"ölçek {olcek}, {ad}: {renk}, beklenen {x}");
    }

    // Açılış animasyonu pencereye bağlanmadan istenince boşa düşüyor, pano yarım kalıyordu
    [Fact]
    public Task Menu_panosu_acilista_tamamlanir() => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac(animasyon: true);
        for (int i = 0; i < 14; i++) { await Task.Delay(100); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
        var pano = Bul<PanoGorunum>(w, "Pano");
        double boy = pano.Bounds.Width, k = Cerceve.Kalinlik(boy);
        using var resim = w.CaptureRenderedFrame()!;
        RenkOl(resim, w, pano, 1, "sol üst köşe karosu", new Point(k + 6, k + 6), "#DB4630");
        RenkOl(resim, w, pano, 1, "sağ alt köşe karosu", new Point(boy - k - 6, boy - k - 6), "#DB4630");
        w.Close();
    });

    // Retina ekranda (ölçek 2) önbellekteki çizimler büyüyüp kırpılıyordu: aynı noktalar her ölçekte aynı renkte olmalı
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public Task Cini_ve_bordur_her_ekran_olceginde_yerinde(double olcek) => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac();
        w.SetRenderScaling(olcek);
        Oyun o = await Baslat(w, 0);
        foreach (int h in Boslar(o)) Yaz(w, h, o.Bulmaca.Cozum[h]);
        Assert.True(o.Bitti);

        Tahta t = TahtaAl(w);
        double boy = t.Bounds.Width, kose = Cerceve.Kalinlik(boy) / 2;
        using var resim = w.CaptureRenderedFrame()!;
        Assert.Equal((int)(1120 * olcek), resim.PixelSize.Width);
        RenkOl(resim, w, t, olcek, "sol üst köşe çiçeği", new Point(kose, kose), "#E2553E");
        RenkOl(resim, w, t, olcek, "sağ alt köşe çiçeği", new Point(boy - kose, boy - kose), "#E2553E");
        RenkOl(resim, w, t, olcek, "şemsenin gözü", new Point(boy / 2, boy / 2), "#FBFDFD");
        RenkOl(resim, w, t, olcek, "üst lalenin yaprağı", t.HucreMerkezi(4), "#DB4630");
        w.Close();
    });

    // Görünür hiçbir kontrol pencerenin dışına taşmamalı
    [Theory]
    [InlineData(420, 700)]
    [InlineData(768, 1000)]
    [InlineData(900, 700)]
    [InlineData(1120, 760)]
    [InlineData(1680, 1000)]
    public Task Tasma_yok(double en, double boy) => Goruntu.Calistir(async () =>
    {
        AnaPencere w = Ac(en, boy);
        Denetle(w, "menü");
        w.Kaydet($"menu-{en}");
        await Baslat(w, 3);
        Bas(w, Key.D);
        Bas(w, Key.H);
        w.Kaydet($"oyun-{en}");
        Denetle(w, "oyun");
        w.Close();

        static void Denetle(AnaPencere w, string ekran)
        {
            w.UpdateLayout();
            foreach (Control c in w.GetVisualDescendants().OfType<Control>())
            {
                if (!c.IsEffectivelyVisible || c is not (Button or TextBlock or Tahta or PanoGorunum or CheckBox)) continue;
                if (c.FindAncestorOfType<ScrollViewer>() != null && ekran == "oyun") continue;
                Point p = c.TranslatePoint(default, w)!.Value;
                Assert.True(p.X >= -1 && p.X + c.Bounds.Width <= w.Width + 1,
                    $"{ekran}: {c.Name ?? c.GetType().Name} yana taşıyor ({p.X:0}..{p.X + c.Bounds.Width:0} / {w.Width})");
                if (ekran == "oyun")
                    Assert.True(p.Y >= -1 && p.Y + c.Bounds.Height <= w.Height + 1, $"{ekran}: {c.Name ?? c.GetType().Name} alta taşıyor");
            }
            if (ekran == "oyun") Assert.True(TahtaAl(w).Bounds.Width > 340, $"tahta küçük: {TahtaAl(w).Bounds.Width}");
        }
    });

    // Bakmak için: aydınlık/karanlık, oyun ortası, zafer
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Ekran_goruntuleri(bool koyu) => Goruntu.Calistir(async () =>
    {
        string ek = koyu ? "-koyu" : "";
        AnaPencere w = Ac(koyu: koyu);
        w.Kaydet("menu" + ek);
        Oyun o = await Baslat(w, koyu ? 2 : 0);
        foreach (int h in Boslar(o).Where(h => Izgara.Kutu(h) is 0 or 1 or 4 or 5)) Yaz(w, h, o.Bulmaca.Cozum[h]);
        Bas(w, Key.D);
        int y = Boslar(o)[3];
        Yaz(w, y, o.Bulmaca.Cozum[y] % 9 + 1);
        w.Kaydet("orta" + ek);
        Bas(w, Key.P);
        w.Kaydet("durak" + ek);
        Bas(w, Key.P);
        foreach (int h in Enumerable.Range(0, 81).Where(h => o.Tablo[h] != o.Bulmaca.Cozum[h])) Yaz(w, h, o.Bulmaca.Cozum[h]);
        w.Kaydet("zafer" + ek);
        w.Close();
    });
}
