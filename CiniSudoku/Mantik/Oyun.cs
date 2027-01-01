using System.Diagnostics;

namespace CiniSudoku.Mantik;

public enum Hamle { Yok, VeriliHucre, Dogru, Yanlis }

// Oynanan tek bir bulmacanın durumu. Ekranla ilgili hiçbir şey bilmez.
public class Oyun
{
    public const int HataHakki = 3;

    public Bulmaca Bulmaca { get; }
    public string? GunlukTarih { get; }          // günün panosuysa "2027-01-01"
    public int[] Tablo { get; }
    public int[] Notlar { get; }                 // her hücrede 9 bitlik maske
    public bool HataSinirli { get; }
    public bool NotTemizle { get; set; } = true; // doğru sayı yazılınca komşu notlardan silinsin mi
    public int Hata { get; private set; }
    public int IpucuSayisi { get; private set; }
    public bool IkinciSans { get; private set; }

    readonly Stack<Durum> geri = new(), ileri = new();
    readonly Stopwatch saat = new();
    readonly TimeSpan oncekiSure;

    record Durum(int[] Tablo, int[] Notlar, int Hucre);

    public Oyun(Bulmaca bulmaca, bool hataSinirli, string? gunlukTarih = null)
    {
        Bulmaca = bulmaca;
        HataSinirli = hataSinirli;
        GunlukTarih = gunlukTarih;
        Tablo = (int[])bulmaca.Verilen.Clone();
        Notlar = new int[81];
    }

    // Kaydedilmiş oyunu kaldığı yerden açar
    public Oyun(OyunKaydi k) : this(new Bulmaca(k.Verilen, k.Cozum, k.Seviye), k.HataSinirli, k.GunlukTarih)
    {
        k.Tablo.CopyTo(Tablo, 0);
        k.Notlar.CopyTo(Notlar, 0);
        Hata = k.Hata;
        IpucuSayisi = k.IpucuSayisi;
        IkinciSans = k.IkinciSans;
        oncekiSure = TimeSpan.FromSeconds(k.Saniye);
    }

    public OyunKaydi Kaydet() => new()
    {
        Verilen = Bulmaca.Verilen, Cozum = Bulmaca.Cozum, Seviye = Bulmaca.Seviye,
        GunlukTarih = GunlukTarih, Tablo = (int[])Tablo.Clone(), Notlar = (int[])Notlar.Clone(),
        HataSinirli = HataSinirli, Hata = Hata, IpucuSayisi = IpucuSayisi, IkinciSans = IkinciSans,
        Saniye = Sure.TotalSeconds
    };

    public TimeSpan Sure => oncekiSure + saat.Elapsed;
    public void SaatiBaslat() => saat.Start();
    public void SaatiDurdur() => saat.Stop();

    public bool Verili(int h) => Bulmaca.Verilen[h] != 0;
    public bool Yanlis(int h) => Tablo[h] != 0 && Tablo[h] != Bulmaca.Cozum[h];
    public bool Bitti => Tablo.AsSpan().SequenceEqual(Bulmaca.Cozum);
    public bool Kaybetti => HataSinirli && !IkinciSans && Hata >= HataHakki;
    public bool GeriAlinir => geri.Count > 0;
    public bool Yinelenir => ileri.Count > 0;
    public bool RekoraUygun => IpucuSayisi == 0 && !IkinciSans;

    public bool BirimTamam(int birim) => Izgara.Birimler[birim].All(h => Tablo[h] == Bulmaca.Cozum[h]);
    public bool KutuTamam(int kutu) => BirimTamam(18 + kutu);

    // Bu sayıdan tahtaya daha kaç tane doğru yerleşecek
    public int Kalan(int sayi) =>
        9 - Enumerable.Range(0, 81).Count(h => Tablo[h] == sayi && Bulmaca.Cozum[h] == sayi);

    public Hamle Yaz(int h, int sayi)
    {
        if (Verili(h)) return Hamle.VeriliHucre;
        if (Tablo[h] == sayi) return Hamle.Yok; // aynı sayıyı tekrar yazmak hata sayılmasın

        Hatirla(h);
        Tablo[h] = sayi;
        Notlar[h] = 0;
        if (sayi != Bulmaca.Cozum[h])
        {
            Hata++;
            return Hamle.Yanlis;
        }
        if (NotTemizle)
            foreach (int k in Izgara.Komsular[h])
                Notlar[k] &= ~(1 << (sayi - 1));
        return Hamle.Dogru;
    }

    public bool NotDegistir(int h, int sayi)
    {
        if (Tablo[h] != 0) return false;
        Hatirla(h);
        Notlar[h] ^= 1 << (sayi - 1);
        return true;
    }

    public bool Sil(int h)
    {
        if (Verili(h) || (Tablo[h] == 0 && Notlar[h] == 0)) return false;
        Hatirla(h);
        Tablo[h] = 0;
        Notlar[h] = 0;
        return true;
    }

    // Boş hücrelere, şu an kurallara uyan bütün sayıları not olarak yazar
    public void NotlariDoldur(int seciliHucre)
    {
        Hatirla(seciliHucre);
        var c = new Cozucu(DogruTablo());
        for (int h = 0; h < 81; h++)
            Notlar[h] = Tablo[h] == 0 ? c.AdayMaskesi(h) : 0;
    }

    // Geri alınca imlecin döneceği hücreyi verir; geri alınacak bir şey yoksa -1. Hata sayısı geri gelmez.
    public int GeriAl() => Tasi(geri, ileri);
    public int Yinele() => Tasi(ileri, geri);

    public void DevamEt() => IkinciSans = true;

    public List<Adim>? IpucuIste()
    {
        IpucuSayisi++;
        return Cozucu.Ipucu(DogruTablo());
    }

    // Yanlış yazılmış sayılar çözücüyü şaşırtmasın
    int[] DogruTablo() => Enumerable.Range(0, 81).Select(h => Yanlis(h) ? 0 : Tablo[h]).ToArray();

    void Hatirla(int hucre)
    {
        geri.Push(new Durum((int[])Tablo.Clone(), (int[])Notlar.Clone(), hucre));
        ileri.Clear();
    }

    int Tasi(Stack<Durum> kaynak, Stack<Durum> hedef)
    {
        if (kaynak.Count == 0) return -1;
        Durum d = kaynak.Pop();
        hedef.Push(new Durum((int[])Tablo.Clone(), (int[])Notlar.Clone(), d.Hucre));
        d.Tablo.CopyTo(Tablo, 0);
        d.Notlar.CopyTo(Notlar, 0);
        return d.Hucre;
    }
}
