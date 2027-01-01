using System.Numerics;

namespace CiniSudoku.Mantik;

// İnsan gibi çözmenin yöntemleri, kolaydan zora.
public enum Teknik
{
    KutudaTekYer,   // sayı kutuda yalnız bir hücreye gelebiliyor
    HattaTekYer,    // sayı satırda/sütunda yalnız bir hücreye gelebiliyor
    TekAday,        // hücreye yalnız bir sayı gelebiliyor
    Hizali,         // sayının kutudaki yerleri tek hat üzerinde
    AcikIkili,
    GizliIkili,
    AcikUclu,
    GizliUclu,
    XKanadi,
    XYKanadi
}

// Çözümün bir adımı: ya bir sayı yerleştirir ya da bazı adayları eler.
public class Adim
{
    public required Teknik Teknik { get; init; }
    public required string Aciklama { get; init; }

    // Yerleştirme adımıysa hedef hücre ve sayı; eleme adımıysa Hucre = -1
    public int Hucre { get; init; } = -1;
    public int Sayi { get; init; }

    public int[] Kanit { get; init; } = [];                        // ekranda gösterilecek hücreler
    public List<(int hucre, int sayi)> Elenen { get; init; } = []; // bu adımın sildiği adaylar

    // Adımın doğru olması için önceden elenmiş olması gereken adaylar.
    // İpucunda yalnız gerekli adımları göstermek için kullanılır.
    public List<(int hucre, int sayi)> Gerekli { get; init; } = [];

    public bool Yerlestirir => Hucre >= 0;
}

// Aday listeleriyle çalışan, teknik tabanlı çözücü. Hem zorluğu ölçer hem ipucu üretir.
public class Cozucu
{
    const int Hepsi = 0b111111111;

    readonly int[] tablo = new int[81];
    readonly int[] aday = new int[81]; // bit 0 = 1 sayısı, bit 8 = 9 sayısı

    public Cozucu(int[] baslangic)
    {
        Array.Fill(aday, Hepsi);
        for (int h = 0; h < 81; h++)
            if (baslangic[h] != 0)
                Yerlestir(h, baslangic[h]);
    }

    public bool Bitti => Array.IndexOf(tablo, 0) < 0;

    public int AdayMaskesi(int hucre) => aday[hucre];

    void Yerlestir(int hucre, int sayi)
    {
        tablo[hucre] = sayi;
        aday[hucre] = 0;
        foreach (int k in Izgara.Komsular[hucre])
            aday[k] &= ~Bit(sayi);
    }

    void Uygula(Adim adim)
    {
        if (adim.Yerlestirir) Yerlestir(adim.Hucre, adim.Sayi);
        foreach (var (h, s) in adim.Elenen) aday[h] &= ~Bit(s);
    }

    // Bulmacayı baştan sona çözer; gereken en zor tekniği döndürür. Teknikler yetmezse null.
    public static Teknik? Zorluk(int[] bulmaca)
    {
        var c = new Cozucu(bulmaca);
        Teknik enZor = Teknik.KutudaTekYer;
        while (!c.Bitti)
        {
            Adim? adim = c.SonrakiAdim();
            if (adim == null) return null;
            if (adim.Teknik > enZor) enZor = adim.Teknik;
            c.Uygula(adim);
        }
        return enZor;
    }

    // Sıradaki yerleştirmeye götüren en kısa gerekçe: (varsa) elemeler + son adım yerleştirme.
    public static List<Adim>? Ipucu(int[] tablo)
    {
        var c = new Cozucu(tablo);
        var adimlar = new List<Adim>();
        while (true)
        {
            Adim? adim = c.SonrakiAdim();
            if (adim == null) return null;
            adimlar.Add(adim);
            if (adim.Yerlestirir) break;
            c.Uygula(adim);
        }

        // Sondan başa yürü: yalnız sonraki adımların işine yarayan elemeleri tut
        var gerekli = new HashSet<(int, int)>(adimlar[^1].Gerekli);
        var sonuc = new List<Adim> { adimlar[^1] };
        for (int i = adimlar.Count - 2; i >= 0; i--)
        {
            if (!adimlar[i].Elenen.Any(gerekli.Contains)) continue;
            sonuc.Insert(0, adimlar[i]);
            gerekli.UnionWith(adimlar[i].Gerekli);
        }
        return sonuc;
    }

    public Adim? SonrakiAdim() =>
        TekYer(18, 27, Teknik.KutudaTekYer)
        ?? TekYer(0, 18, Teknik.HattaTekYer)
        ?? TekAday()
        ?? Hizali()
        ?? AcikGrup(2, Teknik.AcikIkili)
        ?? GizliGrup(2, Teknik.GizliIkili)
        ?? AcikGrup(3, Teknik.AcikUclu)
        ?? GizliGrup(3, Teknik.GizliUclu)
        ?? XKanadi()
        ?? XYKanadi();

    Adim? TekYer(int ilk, int son, Teknik teknik)
    {
        for (int b = ilk; b < son; b++)
        {
            int[] birim = Izgara.Birimler[b];
            for (int s = 1; s <= 9; s++)
            {
                int yer = -1, adet = 0;
                foreach (int h in birim)
                    if ((aday[h] & Bit(s)) != 0) { yer = h; adet++; }
                if (adet != 1) continue;

                return new Adim
                {
                    Teknik = teknik, Hucre = yer, Sayi = s, Kanit = birim,
                    Aciklama = $"{Bas(Izgara.BirimdeAdi(b))} {s} sayısı yalnız bu hücreye gelebilir.",
                    Gerekli = birim.Where(h => h != yer).Select(h => (h, s)).ToList()
                };
            }
        }
        return null;
    }

    Adim? TekAday()
    {
        for (int h = 0; h < 81; h++)
        {
            if (BitOperations.PopCount((uint)aday[h]) != 1) continue;
            int s = BitOperations.TrailingZeroCount(aday[h]) + 1;
            return new Adim
            {
                Teknik = Teknik.TekAday, Hucre = h, Sayi = s, Kanit = [h],
                Aciklama = $"Bu hücreye {s} dışında hiçbir sayı gelemez.",
                Gerekli = Enumerable.Range(1, 9).Where(x => x != s).Select(x => (h, x)).ToList()
            };
        }
        return null;
    }

    // Bir sayının A birimindeki bütün yerleri B biriminin de içindeyse, B'nin kalanında o sayı olamaz.
    Adim? Hizali()
    {
        for (int a = 0; a < 27; a++)
        {
            for (int s = 1; s <= 9; s++)
            {
                int[] yerler = Yerler(a, s);
                if (yerler.Length is < 2 or > 3) continue;

                for (int b = 0; b < 27; b++)
                {
                    if (a == b || (a < 18) == (b < 18)) continue; // biri kutu, diğeri hat olmalı
                    int[] birimB = Izgara.Birimler[b];
                    if (!yerler.All(birimB.Contains)) continue;

                    var elenen = birimB.Where(h => !yerler.Contains(h) && (aday[h] & Bit(s)) != 0)
                        .Select(h => (h, s)).ToList();
                    if (elenen.Count == 0) continue;

                    return new Adim
                    {
                        Teknik = Teknik.Hizali, Kanit = yerler, Elenen = elenen,
                        Aciklama = $"{Bas(Izgara.BirimdeAdi(a))} {s} yalnız işaretli hücrelere gelebilir. " +
                                   $"Öyleyse {Izgara.BirimAdi(b)} içindeki diğer hücrelerden {s} elenir.",
                        Gerekli = Izgara.Birimler[a].Where(h => !yerler.Contains(h)).Select(h => (h, s)).ToList()
                    };
                }
            }
        }
        return null;
    }

    // n hücreye toplam n aday kalmışsa o sayılar bu hücrelerindir; birimin kalanından elenir.
    Adim? AcikGrup(int n, Teknik teknik)
    {
        for (int b = 0; b < 27; b++)
        {
            int[] bos = Izgara.Birimler[b].Where(h => aday[h] != 0).ToArray();
            if (bos.Length <= n) continue;

            foreach (int[] grup in Secimler(bos, n))
            {
                int maske = grup.Aggregate(0, (m, h) => m | aday[h]);
                if (BitOperations.PopCount((uint)maske) != n) continue;

                var elenen = bos.Where(h => !grup.Contains(h))
                    .SelectMany(h => Sayilar(aday[h] & maske).Select(s => (h, s))).ToList();
                if (elenen.Count == 0) continue;

                return new Adim
                {
                    Teknik = teknik, Kanit = grup, Elenen = elenen,
                    Aciklama = $"{Bas(Izgara.BirimdeAdi(b))} işaretli {n} hücreye yalnız {Liste(maske)} gelebilir. " +
                               "Bu sayılar aynı birimin diğer hücrelerinden elenir.",
                    Gerekli = grup.SelectMany(h => Sayilar(Hepsi & ~maske).Select(s => (h, s))).ToList()
                };
            }
        }
        return null;
    }

    // n sayı bir birimde yalnız n hücreye gelebiliyorsa o hücrelerde başka sayı olamaz.
    Adim? GizliGrup(int n, Teknik teknik)
    {
        for (int b = 0; b < 27; b++)
        {
            int[] birim = Izgara.Birimler[b];
            int[] sayilar = Enumerable.Range(1, 9).Where(s => Yerler(b, s).Length is > 0 and var k && k <= n).ToArray();

            foreach (int[] grup in Secimler(sayilar, n))
            {
                int maske = grup.Aggregate(0, (m, s) => m | Bit(s));
                int[] yerler = birim.Where(h => (aday[h] & maske) != 0).ToArray();
                if (yerler.Length != n) continue;

                var elenen = yerler.SelectMany(h => Sayilar(aday[h] & ~maske).Select(s => (h, s))).ToList();
                if (elenen.Count == 0) continue;

                return new Adim
                {
                    Teknik = teknik, Kanit = yerler, Elenen = elenen,
                    Aciklama = $"{Bas(Izgara.BirimdeAdi(b))} {Liste(maske)} yalnız işaretli {n} hücreye gelebilir. " +
                               "Bu hücrelerden diğer adaylar elenir.",
                    Gerekli = birim.Where(h => !yerler.Contains(h))
                        .SelectMany(h => grup.Select(s => (h, s))).ToList()
                };
            }
        }
        return null;
    }

    // Bir sayı iki satırda da aynı iki sütuna sıkışmışsa, o sütunların kalanından elenir (ve tersi).
    Adim? XKanadi()
    {
        foreach (bool satirdan in new[] { true, false })
        {
            int ilk = satirdan ? 0 : 9;
            for (int s = 1; s <= 9; s++)
            {
                for (int i = 0; i < 9; i++)
                {
                    int[] y1 = Yerler(ilk + i, s);
                    if (y1.Length != 2) continue;
                    for (int j = i + 1; j < 9; j++)
                    {
                        int[] y2 = Yerler(ilk + j, s);
                        if (y2.Length != 2) continue;
                        Func<int, int> capraz = satirdan ? Izgara.Sutun : Izgara.Satir;
                        if (capraz(y1[0]) != capraz(y2[0]) || capraz(y1[1]) != capraz(y2[1])) continue;

                        int[] kose = [.. y1, .. y2];
                        var elenen = Enumerable.Range(0, 81)
                            .Where(h => !kose.Contains(h) && (aday[h] & Bit(s)) != 0
                                        && (capraz(h) == capraz(y1[0]) || capraz(h) == capraz(y1[1])))
                            .Select(h => (h, s)).ToList();
                        if (elenen.Count == 0) continue;

                        string hat = satirdan ? "satırda" : "sütunda", karsi = satirdan ? "sütunların" : "satırların";
                        return new Adim
                        {
                            Teknik = Teknik.XKanadi, Kanit = kose, Elenen = elenen,
                            Aciklama = $"{i + 1}. ve {j + 1}. {hat} {s} yalnız işaretli dört köşeye gelebilir. " +
                                       $"Bu {karsi} diğer hücrelerinden {s} elenir.",
                            Gerekli = Izgara.Birimler[ilk + i].Concat(Izgara.Birimler[ilk + j])
                                .Where(h => !kose.Contains(h)).Select(h => (h, s)).ToList()
                        };
                    }
                }
            }
        }
        return null;
    }

    // Mil hücrede XY, kanatlarda XZ ve YZ varsa, iki kanadı da gören hücrede Z olamaz.
    Adim? XYKanadi()
    {
        for (int mil = 0; mil < 81; mil++)
        {
            if (BitOperations.PopCount((uint)aday[mil]) != 2) continue;
            int[] kanatlar = Izgara.Komsular[mil]
                .Where(k => BitOperations.PopCount((uint)aday[k]) == 2
                            && BitOperations.PopCount((uint)(aday[k] & aday[mil])) == 1).ToArray();

            foreach (int[] cift in Secimler(kanatlar, 2))
            {
                int k1 = cift[0], k2 = cift[1];
                int z = aday[k1] & aday[k2] & ~aday[mil];
                if (z == 0 || (aday[k1] & aday[mil]) == (aday[k2] & aday[mil])) continue;

                int s = BitOperations.TrailingZeroCount(z) + 1;
                var elenen = Izgara.Komsular[k1]
                    .Where(h => h != mil && (aday[h] & z) != 0 && Izgara.Komsu(h, k2)).Select(h => (h, s)).ToList();
                if (elenen.Count == 0) continue;

                int[] uc = [mil, k1, k2];
                return new Adim
                {
                    Teknik = Teknik.XYKanadi, Kanit = uc, Elenen = elenen,
                    Aciklama = $"İşaretli üç hücrenin her dağılımında kanatlardan birine {s} gelir. " +
                               $"İki kanadı da gören hücrelerden {s} elenir.",
                    Gerekli = uc.SelectMany(h => Sayilar(Hepsi & ~aday[h]).Select(x => (h, x))).ToList()
                };
            }
        }
        return null;
    }

    int[] Yerler(int birim, int sayi) =>
        Izgara.Birimler[birim].Where(h => (aday[h] & Bit(sayi)) != 0).ToArray();

    static int Bit(int sayi) => 1 << (sayi - 1);

    static IEnumerable<int> Sayilar(int maske)
    {
        for (int s = 1; s <= 9; s++)
            if ((maske & Bit(s)) != 0) yield return s;
    }

    static IEnumerable<int[]> Secimler(int[] dizi, int n)
    {
        for (int i = 0; i < dizi.Length; i++)
            for (int j = i + 1; j < dizi.Length; j++)
            {
                if (n == 2) { yield return [dizi[i], dizi[j]]; continue; }
                for (int k = j + 1; k < dizi.Length; k++)
                    yield return [dizi[i], dizi[j], dizi[k]];
            }
    }

    // "2 ve 7", "2, 5 ve 7"
    static string Liste(int maske)
    {
        var s = Sayilar(maske).Select(x => x.ToString()).ToArray();
        return string.Join(", ", s[..^1]) + " ve " + s[^1];
    }

    // Cümle başı: "sol üst kutuda" -> "Sol üst kutuda"
    static string Bas(string metin) => char.ToUpper(metin[0], Turkce) + metin[1..];
    static readonly System.Globalization.CultureInfo Turkce = new("tr-TR");
}
