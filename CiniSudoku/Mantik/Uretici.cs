using System.Numerics;

namespace CiniSudoku.Mantik;

public enum Seviye { Kolay, Orta, Zor, Uzman }

public record Bulmaca(int[] Verilen, int[] Cozum, Seviye Seviye);

// Tek çözümlü bulmaca üretir ve zorluğunu boş hücre sayısıyla değil,
// çözmek için gereken teknikle ayarlar.
public class Uretici(Random rastgele)
{
    const int EnCokDeneme = 400;

    public Bulmaca Uret(Seviye seviye)
    {
        Bulmaca? yedek = null;
        for (int i = 0; i < EnCokDeneme; i++)
        {
            int[] cozum = DoluTablo();
            int[] verilen = HucreSil(cozum, BosHucre(seviye));
            Teknik? teknik = Cozucu.Zorluk(verilen);
            if (teknik == null) continue; // tahmin gerektiriyor, ipucu da açıklayamaz

            var bulmaca = new Bulmaca(verilen, cozum, seviye);
            if (Uyuyor(seviye, teknik.Value)) return bulmaca;
            yedek = bulmaca;
        }
        return yedek ?? throw new InvalidOperationException("Bulmaca üretilemedi.");
    }

    static int BosHucre(Seviye seviye) => seviye switch
    {
        Seviye.Kolay => 40,
        Seviye.Orta => 48,
        Seviye.Zor => 54,
        _ => 57
    };

    public static bool Uyuyor(Seviye seviye, Teknik teknik) => seviye switch
    {
        Seviye.Kolay => teknik == Teknik.KutudaTekYer,
        Seviye.Orta => teknik is Teknik.HattaTekYer or Teknik.TekAday,
        Seviye.Zor => teknik is Teknik.Hizali or Teknik.AcikIkili or Teknik.GizliIkili,
        _ => teknik >= Teknik.AcikUclu
    };

    int[] DoluTablo()
    {
        int[] tablo = new int[81];
        Ara(tablo, 1, karisik: true);
        return tablo;
    }

    int[] HucreSil(int[] cozum, int hedef)
    {
        int[] tablo = (int[])cozum.Clone();
        int[] sira = Enumerable.Range(0, 81).ToArray();
        rastgele.Shuffle(sira);
        int silinen = 0;
        foreach (int h in sira)
        {
            if (silinen == hedef) break;
            int eski = tablo[h];
            tablo[h] = 0;
            if (CozumSayisi(tablo, 2) == 1) silinen++;
            else tablo[h] = eski; // ikinci bir çözüm çıktı, geri koy
        }
        return tablo;
    }

    // Çözümleri "sinir"a kadar sayar; 1 dönerse bulmaca tek çözümlüdür.
    public static int CozumSayisi(int[] tablo, int sinir) =>
        new Uretici(new Random(0)).Ara((int[])tablo.Clone(), sinir, karisik: false);

    // Geri izleme: her adımda en az adayı kalan hücreyi dener. Karışık modda ilk çözümü tabloda bırakır.
    int Ara(int[] tablo, int sinir, bool karisik)
    {
        int[] satir = new int[9], sutun = new int[9], kutu = new int[9];
        for (int h = 0; h < 81; h++)
        {
            if (tablo[h] == 0) continue;
            int bit = 1 << (tablo[h] - 1);
            satir[Izgara.Satir(h)] |= bit;
            sutun[Izgara.Sutun(h)] |= bit;
            kutu[Izgara.Kutu(h)] |= bit;
        }
        return Dene(0);

        int Dene(int bulunan)
        {
            int enIyi = -1, enAz = 10, maske = 0;
            for (int h = 0; h < 81; h++)
            {
                if (tablo[h] != 0) continue;
                int m = 0b111111111 & ~(satir[Izgara.Satir(h)] | sutun[Izgara.Sutun(h)] | kutu[Izgara.Kutu(h)]);
                int adet = BitOperations.PopCount((uint)m);
                if (adet >= enAz) continue;
                (enIyi, enAz, maske) = (h, adet, m);
                if (adet <= 1) break;
            }
            if (enIyi < 0) return bulunan + 1; // tablo dolu: bir çözüm

            int[] sayilar = Enumerable.Range(1, 9).Where(s => (maske & (1 << (s - 1))) != 0).ToArray();
            if (karisik) rastgele.Shuffle(sayilar);
            int r = Izgara.Satir(enIyi), c = Izgara.Sutun(enIyi), k = Izgara.Kutu(enIyi);
            foreach (int s in sayilar)
            {
                int bit = 1 << (s - 1);
                tablo[enIyi] = s;
                satir[r] |= bit; sutun[c] |= bit; kutu[k] |= bit;
                bulunan = Dene(bulunan);
                if (bulunan >= sinir) return bulunan;
                tablo[enIyi] = 0;
                satir[r] &= ~bit; sutun[c] &= ~bit; kutu[k] &= ~bit;
            }
            return bulunan;
        }
    }
}
