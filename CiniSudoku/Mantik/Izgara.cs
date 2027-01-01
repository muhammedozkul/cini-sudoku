namespace CiniSudoku.Mantik;

// Tahtanın geometrisi. Hücreler 0..80 arası tek sayıyla anılır: satır * 9 + sütun.
public static class Izgara
{
    // 27 birim: 0-8 satırlar, 9-17 sütunlar, 18-26 kutular. Her birimde 9 hücre var.
    public static readonly int[][] Birimler = BirimleriKur();

    // Her hücrenin aynı satır, sütun ya da kutuyu paylaştığı 20 hücre.
    public static readonly int[][] Komsular = Enumerable.Range(0, 81)
        .Select(h => Birimler.Where(b => b.Contains(h)).SelectMany(b => b).Where(x => x != h).Distinct().ToArray())
        .ToArray();

    public static int Satir(int hucre) => hucre / 9;
    public static int Sutun(int hucre) => hucre % 9;
    public static int Kutu(int hucre) => hucre / 27 * 3 + hucre % 9 / 3;

    public static bool Komsu(int a, int b) =>
        a != b && (Satir(a) == Satir(b) || Sutun(a) == Sutun(b) || Kutu(a) == Kutu(b));

    // "4. satır", "7. sütun", "orta sağ kutu"
    public static string BirimAdi(int birim)
    {
        if (birim < 9) return $"{birim + 1}. satır";
        if (birim < 18) return $"{birim - 8}. sütun";
        return KutuAdlari[birim - 18] + " kutu";
    }

    // "4. satırda", "7. sütunda", "orta sağ kutuda"
    public static string BirimdeAdi(int birim) => BirimAdi(birim) + "da";

    static readonly string[] KutuAdlari =
    {
        "sol üst", "üst orta", "sağ üst",
        "sol orta", "tam orta", "sağ orta",
        "sol alt", "alt orta", "sağ alt"
    };

    static int[][] BirimleriKur()
    {
        var birimler = new int[27][];
        for (int i = 0; i < 9; i++)
        {
            int n = i;
            birimler[i] = Enumerable.Range(0, 9).Select(k => n * 9 + k).ToArray();
            birimler[9 + i] = Enumerable.Range(0, 9).Select(k => k * 9 + n).ToArray();
            birimler[18 + i] = Enumerable.Range(0, 9)
                .Select(k => (n / 3 * 3 + k / 3) * 9 + n % 3 * 3 + k % 3).ToArray();
        }
        return birimler;
    }
}
