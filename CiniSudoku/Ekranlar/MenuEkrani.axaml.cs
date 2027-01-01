using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using CiniSudoku.Gorunum;
using CiniSudoku.Mantik;

namespace CiniSudoku.Ekranlar;

public partial class MenuEkrani : UserControl
{
    Kayit kayit = new();
    (Seviye seviye, DateTime? gun) bekleyen;
    bool koyu;

    public event Action<Seviye, DateTime?>? Baslat;
    public event Action? DevamEt;
    public event Action? TemaDegisti;

    public MenuEkrani()
    {
        InitializeComponent();
        SizeChanged += (_, e) => Yerlestir(e.NewSize);
        AttachedToVisualTree += (_, _) => Pano.Ac();
        Devam.Click += (_, _) => DevamEt?.Invoke();
        Gunluk.Click += (_, _) => Sec(Kayit.GununSeviyesi(DateTime.Today), DateTime.Today);
        Gunluk.PointerEntered += (_, _) => Pano.Goster(Kayit.GununSeviyesi(DateTime.Today));
        OnayHayir.Click += (_, _) => Onay.IsVisible = false;
        OnayEvet.Click += (_, _) =>
        {
            Onay.IsVisible = false;
            Baslat?.Invoke(bekleyen.seviye, bekleyen.gun);
        };
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || !Onay.IsVisible) return;
            Onay.IsVisible = false;
            e.Handled = true;
        };
    }

    public void Kur(Kayit kayit)
    {
        this.kayit = kayit;
        HataKutu.IsChecked = kayit.HataSinirli;
        NotKutu.IsChecked = kayit.NotTemizle;
        AnimasyonKutu.IsChecked = kayit.Animasyon;
        HataKutu.IsCheckedChanged += (_, _) => { kayit.HataSinirli = HataKutu.IsChecked == true; kayit.Yaz(); };
        NotKutu.IsCheckedChanged += (_, _) => { kayit.NotTemizle = NotKutu.IsChecked == true; kayit.Yaz(); };
        AnimasyonKutu.IsCheckedChanged += (_, _) =>
        {
            kayit.Animasyon = Pano.Animasyon = AnimasyonKutu.IsChecked == true;
            kayit.Yaz();
        };
        KoyuKutu.IsCheckedChanged += (_, _) =>
        {
            if ((KoyuKutu.IsChecked == true) == koyu) return; // tema dışarıdan değişti, seçim değil
            kayit.Tema = KoyuKutu.IsChecked == true ? "koyu" : "acik";
            kayit.Yaz();
            TemaDegisti?.Invoke();
        };
        Pano.Animasyon = kayit.Animasyon;
        Yenile();
    }

    public void KoyuYap(bool koyu)
    {
        this.koyu = koyu;
        KoyuKutu.IsChecked = koyu;
        Pano.Koyu = koyu;
        Pano.InvalidateVisual();
        SeviyeleriKur();
    }

    // Menüye her dönüşte: yarım oyun, rekorlar ve günün panosu güncellenir
    public void Yenile()
    {
        Devam.IsVisible = kayit.YarimOyun != null;
        if (kayit.YarimOyun is { } y)
        {
            int dolu = Enumerable.Range(0, 81).Count(h => y.Tablo[h] == y.Cozum[h]);
            DevamAyrinti.Text = $"{(y.GunlukTarih != null ? "Günün panosu" : y.Seviye)}, {81 - dolu} hücre kaldı, {SureYaz(y.Saniye)}";
        }

        DateTime gun = DateTime.Today;
        bool bitti = kayit.BitenGunler.Contains(GunAnahtari(gun));
        GunlukAyrinti.Text = gun.ToString("d MMMM dddd", new System.Globalization.CultureInfo("tr-TR"))
                             + (bitti ? ", tamamlandı" : $", {Kayit.GununSeviyesi(gun)}");
        GunlukSayi.Text = kayit.BitenGunler.Count > 0 ? $"{kayit.BitenGunler.Count} gün bitti" : "";
        SeviyeleriKur();
    }

    public static string GunAnahtari(DateTime gun) => gun.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public static string SureYaz(double saniye)
    {
        var t = TimeSpan.FromSeconds(saniye);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t:mm\\:ss}" : $"{t:mm\\:ss}";
    }

    void SeviyeleriKur()
    {
        GunlukKaro.Seviye = Kayit.GununSeviyesi(DateTime.Today);
        GunlukKaro.Koyu = koyu;
        GunlukKaro.InvalidateVisual();
        Seviyeler.Children.Clear();
        foreach (Seviye s in Enum.GetValues<Seviye>())
        {
            SeviyeOzeti o = kayit.Ozet(s);
            string altyazi = o.Tamamlanan == 0 ? Tanim(s)
                : o.EnIyiSaniye is { } sn ? $"{o.Tamamlanan} pano, rekor {SureYaz(sn)}" : $"{o.Tamamlanan} pano";

            var metin = new StackPanel { VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) };
            metin.Children.Add(new TextBlock { Classes = { "baslik" }, Text = s.ToString(), FontSize = 22 });
            metin.Children.Add(new TextBlock { Classes = { "soluk" }, Text = altyazi, FontSize = 14, TextWrapping = TextWrapping.Wrap });

            var ic = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            ic.Children.Add(new KaroGorunum { Seviye = s, Koyu = koyu, Width = 76, Height = 76, Margin = new Thickness(8) });
            Grid.SetColumn(metin, 1);
            ic.Children.Add(metin);

            var dugme = new Button { Classes = { "seviye" }, Content = ic };
            AutomationProperties.SetName(dugme, $"{s}, {altyazi}");
            dugme.Click += (_, _) => Sec(s, null);
            dugme.PointerEntered += (_, _) => Pano.Goster(s);
            dugme.GotFocus += (_, _) => Pano.Goster(s);
            Seviyeler.Children.Add(dugme);
        }
    }

    static string Tanim(Seviye s) => s switch
    {
        Seviye.Kolay => "Kutulara bakarak çözülür",
        Seviye.Orta => "Satır ve sütun da gerekir",
        Seviye.Zor => "Not tutmadan zor",
        _ => "Üçlüler ve kanatlar"
    };

    void Sec(Seviye seviye, DateTime? gun)
    {
        if (kayit.YarimOyun == null) { Baslat?.Invoke(seviye, gun); return; }
        bekleyen = (seviye, gun);
        OnayMetin.Text = $"Devam eden oyunun ({DevamAyrinti.Text}) kaydı kaybolur.";
        Onay.IsVisible = true;
        OnayHayir.Focus();
    }

    // Dar pencerede büyük pano yerine yalnız düğmeler
    void Yerlestir(Size boy)
    {
        bool genis = boy.Width >= 900;
        Pano.IsVisible = genis;
        Duzen.ColumnDefinitions = new ColumnDefinitions(genis ? "*,460" : "*");
        Grid.SetColumn(Sag, genis ? 1 : 0);
        Duzen.Margin = new Thickness(boy.Width < 520 ? 16 : 32);
        Sag.MaxWidth = genis ? double.PositiveInfinity : 520;
    }
}
