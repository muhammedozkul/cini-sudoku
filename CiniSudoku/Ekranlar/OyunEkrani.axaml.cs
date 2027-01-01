using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using CiniSudoku.Mantik;
using Path = Avalonia.Controls.Shapes.Path;

namespace CiniSudoku.Ekranlar;

// Oyun ekranı: girdiyi Oyun'a iletir, sonucu tahtada ve yan panelde gösterir.
public partial class OyunEkrani : UserControl
{
    readonly Button[] sayiDugme = new Button[10];
    readonly TextBlock[] sayiKalan = new TextBlock[10], sayiRakam = new TextBlock[10];
    readonly Button geriDugme, yineleDugme, notDugme;
    readonly DispatcherTimer zaman = new() { Interval = TimeSpan.FromMilliseconds(250) };

    Kayit kayit = new();
    Oyun? oyun;
    bool notModu, duraklatildi, hazirlaniyor, sonlandi, pencereOnde = true;

    public event Action? MenuyeDon;

    public OyunEkrani()
    {
        InitializeComponent();

        // Menü gizlenince odak boşta kalmasın, tuşlar bu ekrana gelsin
        Focusable = true;
        FocusAdorner = null;

        geriDugme = Arac("Geri al", "SimgeGeri", "Geri al (Ctrl/⌘ + Z)", GeriAl);
        yineleDugme = Arac("Yinele", "SimgeYinele", "Yinele (Ctrl/⌘ + Y)", Yinele);
        Arac("Sil", "SimgeSilgi", "Hücreyi temizle (Sil ya da 0)", Sil);
        notDugme = Arac("Not", "SimgeKalem", "Not modu (N). Shift + sayı her zaman not yazar.", NotModuDegistir);
        Arac("Not doldur", "SimgeNotlar", "Bütün olası sayıları not olarak yaz (D)", NotDoldur);
        Arac("İpucu", "SimgeLamba", "İpucu (H)", IpucuVer);
        for (int s = 1; s <= 9; s++) SayiEkle(s);

        Tahta.HucreSecildi += h => { if (Oynanir) Sec(h); };
        MenuDugme.Click += (_, _) => Cik();
        SonMenu.Click += (_, _) => Cik();
        DurdurDugme.Click += (_, _) => Duraklat(!duraklatildi);
        SurdurDugme.Click += (_, _) => Duraklat(false);
        YerlestirDugme.Click += (_, _) => IpucuVer();
        YeniDugme.Click += (_, _) => _ = YeniOyun(oyun!.Bulmaca.Seviye, null);
        IkinciSans.Click += (_, _) =>
        {
            oyun!.DevamEt();
            Ac(oyun);
            MesajYaz("İkinci şans", "Devam ediyorsun. Bu oyun rekorlara yazılmayacak.");
        };

        zaman.Tick += (_, _) => { if (oyun != null) SureYazi.Text = MenuEkrani.SureYaz(oyun.Sure.TotalSeconds); };
        SizeChanged += (_, e) => Yerlestir(e.NewSize);
    }

    bool Oynanir => oyun != null && !duraklatildi && !hazirlaniyor && !sonlandi;

    public void Kur(Kayit kayit) => this.kayit = kayit;

    public void KoyuYap(bool koyu) => Tahta.Koyu = koyu;

    public async Task YeniOyun(Seviye seviye, DateTime? gun)
    {
        if (hazirlaniyor) return;
        hazirlaniyor = true;
        oyun = null;
        sonlandi = duraklatildi = false;
        SonKart.IsVisible = false;
        Kumanda.IsVisible = true;
        SeviyeYazi.Text = gun != null ? "Günün panosu" : seviye.ToString();
        SureYazi.Text = "00:00";
        HataYazi.Text = "";
        Tahta.Gizli = true;
        Tahta.InvalidateVisual();
        MesajYaz("Pano hazırlanıyor", "Tek çözümlü yeni bir bulmaca kuruluyor.");

        // Üretim arka planda yapılır ki pencere donmasın
        Bulmaca b = await Task.Run(() => gun is { } g ? Kayit.GununBulmacasi(g) : new Uretici(new Random()).Uret(seviye));
        hazirlaniyor = false;
        Ac(new Oyun(b, kayit.HataSinirli, gun is { } t ? MenuEkrani.GunAnahtari(t) : null));
    }

    public void Ac(Oyun yeni)
    {
        oyun = yeni;
        oyun.NotTemizle = kayit.NotTemizle;
        sonlandi = duraklatildi = false;
        SonKart.IsVisible = false;
        Kumanda.IsVisible = true;
        SeviyeYazi.Text = oyun.GunlukTarih != null ? "Günün panosu" : oyun.Bulmaca.Seviye.ToString();

        Tahta.Animasyon = kayit.Animasyon;
        Tahta.Ac(oyun);
        NotModu(false);
        Sec(Array.IndexOf(oyun.Tablo, 0) is var ilk and >= 0 ? ilk : 40);
        Duraklat(false);
        Focus();
        MesajYaz("Bir hücre seç", "Sayıyı klavyeden ya da aşağıdan yaz. Takılırsan ipucu nedenini de anlatır.");
        Guncelle();
        // Kayıt, son hatayla kaybedilmiş hâldeyken kapatılmış olabilir
        if (oyun.Kaybetti) Kaybet();
    }

    // Yarım oyunu kaydeder; pencere kapanırken ve her hamleden sonra çağrılır
    public void Sakla()
    {
        if (oyun == null || oyun.Bitti) return;
        kayit.YarimOyun = oyun.Kaydet();
        kayit.Yaz();
    }

    public void OdakDegisti(bool onde)
    {
        pencereOnde = onde;
        SaatiAyarla();
        if (!onde) Sakla();
    }

    void SaatiAyarla()
    {
        if (oyun == null) return;
        if (Oynanir && pencereOnde && IsVisible) { oyun.SaatiBaslat(); zaman.Start(); }
        else { oyun.SaatiDurdur(); zaman.Stop(); }
    }

    void Cik()
    {
        if (hazirlaniyor) return;
        Sakla();
        oyun?.SaatiDurdur();
        zaman.Stop();
        oyun = null;
        MenuyeDon?.Invoke();
    }

    // --- Girdi ---

    public void Tus(KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Cik(); e.Handled = true; return; }
        if (sonlandi || hazirlaniyor || oyun == null) return; // son ekranda düğmeler normal çalışsın
        bool komut = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta);
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        if (komut)
        {
            if (e.Key == Key.Z && !shift) GeriAl();
            else if (e.Key == Key.Y || (e.Key == Key.Z && shift)) Yinele();
            else return;
            e.Handled = true;
            return;
        }

        int sayi = e.Key switch
        {
            >= Key.D1 and <= Key.D9 => e.Key - Key.D0,
            >= Key.NumPad1 and <= Key.NumPad9 => e.Key - Key.NumPad0,
            _ => e.KeySymbol is [>= '1' and <= '9'] k ? k[0] - '0' : 0
        };
        int satir = Izgara.Satir(Tahta.Secili), sutun = Izgara.Sutun(Tahta.Secili);

        e.Handled = true;
        if (sayi > 0) SayiBas(sayi, notMu: notModu || shift);
        else switch (e.Key)
        {
            case Key.Up: Git((satir + 8) % 9, sutun); break;
            case Key.Down: Git((satir + 1) % 9, sutun); break;
            case Key.Left: Git(satir, (sutun + 8) % 9); break;
            case Key.Right: Git(satir, (sutun + 1) % 9); break;
            case Key.Back or Key.Delete or Key.D0 or Key.NumPad0: Sil(); break;
            case Key.N: NotModuDegistir(); break;
            case Key.D: NotDoldur(); break;
            case Key.H: IpucuVer(); break;
            case Key.P or Key.Space: Duraklat(!duraklatildi); break;
            default: e.Handled = false; break;
        }
    }

    void Git(int satir, int sutun) { if (Oynanir) Sec(satir * 9 + sutun); }

    void Sec(int hucre)
    {
        Tahta.Secili = hucre;
        Tahta.VurguSayi = oyun!.Tablo[hucre];
        IpucuKapat();
        Tahta.InvalidateVisual();
    }

    void SayiBas(int sayi, bool notMu)
    {
        if (!Oynanir) return;
        int h = Tahta.Secili;
        IpucuKapat();

        if (oyun!.Verili(h))
        {
            // Dolu hücredeyken sayı tuşu: o sayıyı tahtada göster
            Tahta.VurguSayi = sayi;
            Tahta.InvalidateVisual();
            MesajYaz($"Tahtadaki bütün {sayi} sayıları", "Bulmacanın kendi sayısı değişmez. Yazmak için boş bir hücre seç.");
            return;
        }
        if (notMu)
        {
            if (!oyun.NotDegistir(h, sayi)) MesajYaz("Hücre dolu", "Not almak için önce içindeki sayıyı sil.");
            HamleSonu();
            return;
        }

        Hamle sonuc = oyun.Yaz(h, sayi);
        if (sonuc == Hamle.Yok) return;
        Tahta.VurguSayi = sayi;
        Tahta.YazildiGoster(h, sonuc == Hamle.Dogru);
        int acilan = Tahta.Yenile();

        if (sonuc == Hamle.Yanlis)
            MesajYaz($"Buraya {sayi} gelmez", oyun.HataSinirli && !oyun.IkinciSans
                ? $"{Math.Max(0, Oyun.HataHakki - oyun.Hata)} hata hakkın kaldı." : "Silip yeniden deneyebilirsin.");
        else if (acilan > 0)
            MesajYaz("Çini açıldı", $"{Enumerable.Range(0, 9).Count(oyun.KutuTamam)} / 9 kutu tamam.");
        else if (oyun.Kalan(sayi) == 0)
            MesajYaz($"{sayi} sayıları bitti", "Dokuzunu da yerleştirdin.");
        else
            MesajYaz("Güzel", $"{sayi} sayısından {oyun.Kalan(sayi)} tane kaldı.");

        HamleSonu();
        if (oyun.Bitti) Kazan();
        else if (oyun.Kaybetti) Kaybet();
    }

    void Sil()
    {
        if (!Oynanir) return;
        IpucuKapat();
        if (oyun!.Sil(Tahta.Secili)) HamleSonu();
    }

    void GeriAl() { if (Oynanir) Tasi(oyun!.GeriAl()); }
    void Yinele() { if (Oynanir) Tasi(oyun!.Yinele()); }

    void Tasi(int hucre)
    {
        if (hucre < 0) return;
        IpucuKapat();
        Tahta.Secili = hucre;
        HamleSonu();
    }

    void HamleSonu()
    {
        Tahta.VurguSayi = oyun!.Tablo[Tahta.Secili];
        Tahta.Yenile();
        Guncelle();
        if (!oyun.Bitti) Sakla();
    }

    void NotModuDegistir() { if (Oynanir) NotModu(!notModu); }

    void NotModu(bool acik)
    {
        notModu = acik;
        notDugme.Classes.Set("acik", acik);
        for (int s = 1; s <= 9; s++) sayiDugme[s].Classes.Set("acik", acik);
    }

    void NotDoldur()
    {
        if (!Oynanir) return;
        IpucuKapat();
        oyun!.NotlariDoldur(Tahta.Secili);
        HamleSonu();
        MesajYaz("Notlar yazıldı", "Her boş hücreye şu an gelebilecek sayılar kondu.");
    }

    // --- İpucu: her basışta gerekçenin bir adımını anlatır, sonuncuda sayıyı yerleştirir ---

    void IpucuVer()
    {
        if (!Oynanir) return;
        if (Tahta.Ipucu is { } gosterilen)
        {
            if (Tahta.IpucuAdim < gosterilen.Count - 1)
            {
                Tahta.IpucuAdim++;
                IpucuGoster();
                return;
            }
            Adim hedef = gosterilen[^1];
            IpucuKapat();
            Tahta.Secili = hedef.Hucre;
            SayiBas(hedef.Sayi, notMu: false);
            return;
        }

        int yanlis = Enumerable.Range(0, 81).FirstOrDefault(oyun!.Yanlis, -1);
        if (yanlis >= 0)
        {
            Sec(yanlis);
            MesajYaz("Önce bunu düzelt", "Üstü çizili sayı yanlış. Silince ipucu verebilirim.");
            return;
        }

        List<Adim>? ipucu = oyun.IpucuIste();
        if (ipucu == null)
        {
            MesajYaz("İpucu bulunamadı", "Bu durumda bildiğim teknikler yetmiyor.");
            return;
        }
        Tahta.Ipucu = ipucu;
        Tahta.IpucuAdim = 0;
        IpucuGoster();
        Sakla();
    }

    void IpucuGoster()
    {
        int sira = Tahta.IpucuAdim, adet = Tahta.Ipucu!.Count;
        Adim adim = Tahta.Ipucu[sira];
        if (adim.Yerlestirir) Tahta.Secili = adim.Hucre;
        MesajYaz(TeknikAdi(adim.Teknik) + (adet > 1 ? $" ({sira + 1}/{adet})" : ""), adim.Aciklama);
        YerlestirDugme.Content = adim.Yerlestirir ? $"{adim.Sayi} yerleştir" : "Sonraki adım";
        YerlestirDugme.IsVisible = true;
        Tahta.InvalidateVisual();
    }

    void IpucuKapat()
    {
        if (Tahta.Ipucu == null) return;
        Tahta.Ipucu = null;
        YerlestirDugme.IsVisible = false;
        MesajYaz("Sıra sende", "");
    }

    static string TeknikAdi(Teknik t) => t switch
    {
        Teknik.KutudaTekYer or Teknik.HattaTekYer => "Tek yer",
        Teknik.TekAday => "Tek aday",
        Teknik.Hizali => "Hizalı adaylar",
        Teknik.AcikIkili => "Açık ikili",
        Teknik.GizliIkili => "Gizli ikili",
        Teknik.AcikUclu => "Açık üçlü",
        Teknik.GizliUclu => "Gizli üçlü",
        Teknik.XKanadi => "X kanadı",
        _ => "XY kanadı"
    };

    // --- Durumlar ---

    void Duraklat(bool dur)
    {
        if (oyun == null || sonlandi || hazirlaniyor) return;
        duraklatildi = dur;
        Tahta.Gizli = dur;
        DuraklatPerde.IsVisible = dur;
        PerdeBaslik.Text = "Duraklatıldı";
        DurdurSimge.Data = (Geometry)this.FindResource(dur ? "SimgeOynat" : "SimgeDurdur")!;
        Tahta.InvalidateVisual();
        Kumanda.IsEnabled = !dur;
        SaatiAyarla();
    }

    void Kazan()
    {
        sonlandi = true;
        SaatiAyarla();
        bool rekor = kayit.Bitir(oyun!);
        Tahta.ZaferGoster();

        string sure = MenuEkrani.SureYaz(oyun!.Sure.TotalSeconds);
        double? enIyi = kayit.Ozet(oyun.Bulmaca.Seviye).EnIyiSaniye;
        string ek = rekor ? "Bu seviyedeki en iyi süren."
            : !oyun.RekoraUygun ? (oyun.IkinciSans ? "İkinci şansla bitirdiğin için rekora yazılmadı." : "İpucu kullandığın için rekora yazılmadı.")
            : enIyi is { } e ? $"En iyi süren {MenuEkrani.SureYaz(e)}." : "";
        SonGoster(rekor ? "Yeni rekor, pano tamam" : "Pano tamam",
            $"{oyun.Bulmaca.Seviye} seviyesini {sure} sürede, {oyun.Hata} hatayla bitirdin. {ek}", ikinciSans: false);
    }

    void Kaybet()
    {
        sonlandi = true;
        SaatiAyarla();
        SonGoster("Hata hakkın doldu",
            $"{Enumerable.Range(0, 9).Count(oyun!.KutuTamam)} / 9 çini açmıştın. İstersen kaldığın yerden sürdür, yalnız rekora yazılmaz.", ikinciSans: true);
    }

    void SonGoster(string baslik, string metin, bool ikinciSans)
    {
        SonBaslik.Text = baslik;
        SonMetin.Text = metin;
        IkinciSans.IsVisible = ikinciSans;
        YeniDugme.Classes.Set("ana", !ikinciSans);
        Kumanda.IsVisible = false;
        SonKart.IsVisible = true;
        (ikinciSans ? IkinciSans : YeniDugme).Focus();
    }

    void Guncelle()
    {
        SureYazi.Text = MenuEkrani.SureYaz(oyun!.Sure.TotalSeconds);
        HataYazi.Text = oyun.HataSinirli && !oyun.IkinciSans ? $"{oyun.Hata}/{Oyun.HataHakki} hata" : $"{oyun.Hata} hata";
        geriDugme.IsEnabled = oyun.GeriAlinir;
        yineleDugme.IsEnabled = oyun.Yinelenir;
        for (int s = 1; s <= 9; s++)
        {
            int kalan = oyun.Kalan(s);
            sayiKalan[s].Text = kalan.ToString();
            sayiDugme[s].IsEnabled = kalan > 0;
            AutomationProperties.SetName(sayiDugme[s], $"{s}, {kalan} tane kaldı");
        }
    }

    void MesajYaz(string baslik, string metin)
    {
        MesajBaslik.Text = baslik;
        Mesaj.Text = metin;
    }

    // --- Kurulum ---

    Button Arac(string ad, string simge, string ipucu, Action tikla)
    {
        var ic = new StackPanel { Spacing = 2 };
        ic.Children.Add(new Path { Classes = { "simge" }, Data = (Geometry)Application.Current!.FindResource(simge)! });
        ic.Children.Add(new TextBlock { Text = ad, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center });
        var d = new Button { Classes = { "arac" }, Content = ic, Focusable = false };
        ToolTip.SetTip(d, ipucu);
        AutomationProperties.SetName(d, ad);
        d.Click += (_, _) => tikla();
        Araclar.Children.Add(d);
        return d;
    }

    void SayiEkle(int s)
    {
        var ic = new StackPanel();
        sayiRakam[s] = new TextBlock { Classes = { "baslik" }, Text = s.ToString(), FontSize = 26, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
        ic.Children.Add(sayiRakam[s]);
        sayiKalan[s] = new TextBlock { Classes = { "sayac" }, FontSize = 13, Margin = new Thickness(0, -3, 0, 0), HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
        ic.Children.Add(sayiKalan[s]);
        sayiDugme[s] = new Button { Classes = { "sayi" }, Content = ic, Focusable = false };
        sayiDugme[s].Click += (_, _) => SayiBas(s, notModu);
        Sayilar.Children.Add(sayiDugme[s]);
    }

    // Geniş pencerede panel sağda, dar pencerede altta
    void Yerlestir(Size boy)
    {
        bool yatay = boy.Width > boy.Height * 1.1;
        Duzen.Margin = new Thickness(yatay ? 28 : 12);
        Duzen.ColumnDefinitions = new ColumnDefinitions(yatay ? "*,320" : "*");
        Duzen.RowDefinitions = new RowDefinitions(yatay ? "Auto,*" : "Auto,*,Auto");
        Duzen.ColumnSpacing = 28;
        Duzen.RowSpacing = yatay ? 16 : 10;

        Yer(Ust, 0, yatay ? 1 : 0);
        Yer(TahtaYeri, yatay ? 0 : 1, 0);
        Grid.SetRowSpan(TahtaYeri, yatay ? 2 : 1);
        Yer(Yan, yatay ? 1 : 2, yatay ? 1 : 0);

        Araclar.Columns = yatay ? 3 : 6;
        Sayilar.Columns = yatay ? 3 : 9;
        foreach (TextBlock t in sayiRakam.Skip(1)) t.FontSize = yatay ? 32 : 26;
        Kumanda.RowSpacing = yatay ? 12 : 6;
        Kumanda.RowDefinitions = new RowDefinitions(yatay ? "*,Auto,1.3*" : boy.Height > 850 ? "140,Auto,Auto" : "104,Auto,Auto");
        Kumanda.RowDefinitions[2].MaxHeight = yatay ? 340 : double.PositiveInfinity;
        MesajKart.Padding = new Thickness(yatay ? 16 : 10);

        // İpucunun "yerleştir" düğmesi geniş ekranda yazının altında, darda yanında durur
        MesajIc.RowDefinitions = new RowDefinitions(yatay ? "Auto,*,Auto" : "Auto,*");
        MesajIc.ColumnDefinitions = new ColumnDefinitions(yatay ? "*" : "*,Auto");
        Yer(YerlestirDugme, yatay ? 2 : 0, yatay ? 0 : 1);
        Grid.SetRowSpan(YerlestirDugme, yatay ? 1 : 2);
        YerlestirDugme.Margin = yatay ? new Thickness(0, 8, 0, 0) : new Thickness(10, 0, 0, 0);
    }

    static void Yer(Control c, int satir, int sutun) { Grid.SetRow(c, satir); Grid.SetColumn(c, sutun); }
}
