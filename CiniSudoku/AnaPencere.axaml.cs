using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using CiniSudoku.Mantik;

namespace CiniSudoku;

// İki ekranı (menü, oyun) yönetir; tema, tuşlar ve kaydetme buradan geçer.
public partial class AnaPencere : Window
{
    readonly Kayit kayit;

    public AnaPencere() : this(new Kayit()) { }

    public AnaPencere(Kayit kayit)
    {
        this.kayit = kayit;
        InitializeComponent();

        Menu.Kur(kayit);
        Oyun.Kur(kayit);
        Menu.Baslat += (seviye, gun) =>
        {
            EkranGoster(oyunMu: true);
            _ = Oyun.YeniOyun(seviye, gun);
        };
        Menu.DevamEt += () =>
        {
            EkranGoster(oyunMu: true); // önce ekran açılsın ki saat işlesin
            Oyun.Ac(new Oyun(kayit.YarimOyun!));
        };
        Menu.TemaDegisti += TemaUygula;
        Oyun.MenuyeDon += () => EkranGoster(oyunMu: false);

        ActualThemeVariantChanged += (_, _) => TemaBildir();
        TemaUygula();

        // Odak hangi düğmede olursa olsun oyun tuşları çalışsın diye tuşlar önce buraya gelir
        AddHandler(KeyDownEvent, (_, e) => { if (Oyun.IsVisible) Oyun.Tus(e); }, RoutingStrategies.Tunnel);
        Activated += (_, _) => Oyun.OdakDegisti(true);
        Deactivated += (_, _) => Oyun.OdakDegisti(false);
        Closing += (_, _) => Oyun.Sakla();
    }

    void EkranGoster(bool oyunMu)
    {
        Oyun.IsVisible = oyunMu;
        Menu.IsVisible = !oyunMu;
        if (!oyunMu) Menu.Yenile();
    }

    void TemaUygula()
    {
        RequestedThemeVariant = kayit.Tema switch
        {
            "acik" => ThemeVariant.Light,
            "koyu" => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
        TemaBildir();
    }

    void TemaBildir()
    {
        bool koyu = ActualThemeVariant == ThemeVariant.Dark;
        Menu.KoyuYap(koyu);
        Oyun.KoyuYap(koyu);
    }
}
