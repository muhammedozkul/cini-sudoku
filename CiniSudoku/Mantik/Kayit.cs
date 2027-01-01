using System.Text.Json;

namespace CiniSudoku.Mantik;

public class OyunKaydi
{
    public int[] Verilen { get; set; } = [];
    public int[] Cozum { get; set; } = [];
    public int[] Tablo { get; set; } = [];
    public int[] Notlar { get; set; } = [];
    public Seviye Seviye { get; set; }
    public string? GunlukTarih { get; set; }
    public bool HataSinirli { get; set; }
    public int Hata { get; set; }
    public int IpucuSayisi { get; set; }
    public bool IkinciSans { get; set; }
    public double Saniye { get; set; }

    public bool Gecerli =>
        new[] { Verilen, Cozum, Tablo, Notlar }.All(d => d is { Length: 81 })
        && Cozum.All(s => s is >= 1 and <= 9) && Tablo.All(s => s is >= 0 and <= 9)
        && Enum.IsDefined(Seviye)
        && Enumerable.Range(0, 81).All(h => Verilen[h] == 0 || (Verilen[h] == Cozum[h] && Tablo[h] == Cozum[h]));
}

public class SeviyeOzeti
{
    public int Tamamlanan { get; set; }
    public double? EnIyiSaniye { get; set; }
}

// Diskte tutulan her şey: yarım oyun, rekorlar, ayarlar.
public class Kayit
{
    public OyunKaydi? YarimOyun { get; set; }
    public Dictionary<Seviye, SeviyeOzeti> Ozetler { get; set; } = [];
    public List<string> BitenGunler { get; set; } = [];
    public bool HataSinirli { get; set; } = true;
    public bool NotTemizle { get; set; } = true;
    public bool Animasyon { get; set; } = true;
    public string Tema { get; set; } = "sistem"; // sistem, acik, koyu

    string dosya = "";

    public static string VarsayilanDosya => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CiniSudoku", "kayit.json");

    public static Kayit Ac(string dosya)
    {
        Kayit? k = null;
        try
        {
            if (File.Exists(dosya)) k = JsonSerializer.Deserialize<Kayit>(File.ReadAllText(dosya));
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // Bozuk kayıt oyunu açılmaz yapmasın: kenara koy, temiz başla
            try { File.Move(dosya, dosya + ".bozuk", overwrite: true); } catch (Exception) { }
        }
        k ??= new Kayit();
        k.dosya = dosya;
        k.Ozetler ??= [];
        k.BitenGunler ??= [];
        if (k.YarimOyun is { Gecerli: false }) k.YarimOyun = null;
        return k;
    }

    public SeviyeOzeti Ozet(Seviye s)
    {
        if (!Ozetler.TryGetValue(s, out var o)) Ozetler[s] = o = new SeviyeOzeti();
        return o;
    }

    // Biten oyunu işler; yeni rekorsa true
    public bool Bitir(Oyun oyun)
    {
        YarimOyun = null;
        if (oyun.GunlukTarih is { } gun && !BitenGunler.Contains(gun)) BitenGunler.Add(gun);

        SeviyeOzeti o = Ozet(oyun.Bulmaca.Seviye);
        o.Tamamlanan++;
        double sn = oyun.Sure.TotalSeconds;
        bool rekor = oyun.RekoraUygun && (o.EnIyiSaniye == null || sn < o.EnIyiSaniye);
        if (rekor) o.EnIyiSaniye = sn;
        Yaz();
        return rekor;
    }

    // Önce geçici dosyaya yazar ki yarıda kesilirse eski kayıt bozulmasın. Yazılamazsa oyun sürer.
    public bool Yaz()
    {
        if (dosya == "") return false; // yalnız bellekte tutulan kayıt
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
            File.WriteAllText(dosya + ".gecici", JsonSerializer.Serialize(this));
            File.Move(dosya + ".gecici", dosya, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Günün panosu: aynı gün herkese aynı bulmaca. Hafta başı kolay, pazar uzman.
    public static Seviye GununSeviyesi(DateTime gun) => gun.DayOfWeek switch
    {
        DayOfWeek.Monday or DayOfWeek.Tuesday => Seviye.Kolay,
        DayOfWeek.Wednesday or DayOfWeek.Thursday => Seviye.Orta,
        DayOfWeek.Friday or DayOfWeek.Saturday => Seviye.Zor,
        _ => Seviye.Uzman
    };

    public static Bulmaca GununBulmacasi(DateTime gun) =>
        new Uretici(new Random(gun.Year * 10000 + gun.Month * 100 + gun.Day)).Uret(GununSeviyesi(gun));
}
