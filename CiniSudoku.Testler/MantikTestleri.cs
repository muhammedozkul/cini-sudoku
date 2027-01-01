using System.Diagnostics;
using CiniSudoku.Mantik;
using Xunit.Abstractions;

namespace CiniSudoku.Testler;

public class MantikTestleri(ITestOutputHelper cikti)
{
    // Her seviye ayrı test: xUnit sonuçları ayrı gösterir
    [Theory]
    [InlineData(Seviye.Kolay, 60)]
    [InlineData(Seviye.Orta, 60)]
    [InlineData(Seviye.Zor, 60)]
    [InlineData(Seviye.Uzman, 25)]
    public void Uretilen_bulmaca_tek_cozumlu_ve_seviyesine_uygun(Seviye seviye, int adet)
    {
        var sureler = new double[adet];
        var bos = new int[adet];
        Parallel.For(0, adet, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var saat = Stopwatch.StartNew();
            Bulmaca b = new Uretici(new Random(i)).Uret(seviye);
            sureler[i] = saat.Elapsed.TotalMilliseconds;
            bos[i] = b.Verilen.Count(s => s == 0);

            Assert.Equal(1, Uretici.CozumSayisi(b.Verilen, 2));
            foreach (int[] birim in Izgara.Birimler)
                Assert.Equal(9, birim.Select(h => b.Cozum[h]).Distinct().Count());
            Assert.True(Enumerable.Range(0, 81).All(h => b.Verilen[h] == 0 || b.Verilen[h] == b.Cozum[h]));
            Teknik? t = Cozucu.Zorluk(b.Verilen);
            Assert.NotNull(t);
            Assert.True(Uretici.Uyuyor(seviye, t.Value), $"tohum {i}: {t}");
        });
        cikti.WriteLine($"{seviye}: ort {sureler.Average():0} ms, en uzun {sureler.Max():0} ms, boş {bos.Min()}-{bos.Max()}");
    }

    // Yalnız ipuçlarını izleyerek bütün bulmacalar çözülmeli; hiçbir eleme doğru sayıyı silmemeli
    [Theory]
    [InlineData(Seviye.Kolay)]
    [InlineData(Seviye.Orta)]
    [InlineData(Seviye.Zor)]
    [InlineData(Seviye.Uzman)]
    public void Ipuclari_dogru_ve_sonuna_kadar_goturur(Seviye seviye)
    {
        int enUzun = 0;
        var gorulen = new HashSet<Teknik>();
        for (int tohum = 100; tohum < 112; tohum++)
        {
            Bulmaca b = new Uretici(new Random(tohum)).Uret(seviye);
            int[] tablo = (int[])b.Verilen.Clone();
            while (tablo.Contains(0))
            {
                List<Adim>? ipucu = Cozucu.Ipucu(tablo);
                Assert.NotNull(ipucu);
                enUzun = Math.Max(enUzun, ipucu.Count);
                foreach (Adim a in ipucu)
                {
                    gorulen.Add(a.Teknik);
                    Assert.All(a.Elenen, e => Assert.NotEqual(b.Cozum[e.hucre], e.sayi));
                }
                Adim son = ipucu[^1];
                Assert.True(son.Yerlestirir);
                Assert.Equal(b.Cozum[son.Hucre], son.Sayi);
                tablo[son.Hucre] = son.Sayi;
            }
        }
        cikti.WriteLine($"{seviye}: en uzun gerekçe {enUzun} adım; {string.Join(", ", gorulen.Order())}");
    }

    static Oyun YeniOyun(bool sinirli = true) => new(new Uretici(new Random(1)).Uret(Seviye.Kolay), sinirli);
    static int Bos(Oyun o, int atla = 0) => Enumerable.Range(0, 81).Where(h => o.Tablo[h] == 0).ElementAt(atla);

    [Fact]
    public void Yazma_hata_geri_alma_ve_yineleme()
    {
        Oyun o = YeniOyun();
        int h = Bos(o), dogru = o.Bulmaca.Cozum[h], yanlis = dogru % 9 + 1;

        Assert.Equal(Hamle.VeriliHucre, o.Yaz(Enumerable.Range(0, 81).First(o.Verili), 5));
        Assert.Equal(Hamle.Yanlis, o.Yaz(h, yanlis));
        Assert.Equal(Hamle.Yok, o.Yaz(h, yanlis));
        Assert.Equal(1, o.Hata);
        Assert.True(o.Yanlis(h));
        Assert.Equal(h, o.GeriAl());
        Assert.Equal(0, o.Tablo[h]);
        Assert.Equal(1, o.Hata); // geri almak hatayı silmez
        Assert.Equal(h, o.Yinele());
        Assert.Equal(yanlis, o.Tablo[h]);
        o.GeriAl();
        Assert.Equal(Hamle.Dogru, o.Yaz(h, dogru));
        Assert.False(o.Yinelenir);
    }

    [Fact]
    public void Notlar_dogru_sayida_komsulardan_silinir_yanlista_kalir()
    {
        Oyun o = YeniOyun();
        int h = Bos(o), dogru = o.Bulmaca.Cozum[h];
        int k = Izgara.Komsular[h].First(x => o.Tablo[x] == 0);
        o.NotDegistir(k, dogru);
        o.Yaz(h, dogru % 9 + 1);
        Assert.NotEqual(0, o.Notlar[k]);
        o.Yaz(h, dogru);
        Assert.Equal(0, o.Notlar[k]);
        o.GeriAl();
        Assert.NotEqual(0, o.Notlar[k]);
    }

    [Fact]
    public void Otomatik_not_dogru_sayiyi_hep_icerir()
    {
        Oyun o = YeniOyun();
        o.Yaz(Bos(o), o.Bulmaca.Cozum[Bos(o)] % 9 + 1); // tahtada yanlış varken bile
        o.NotlariDoldur(0);
        for (int h = 0; h < 81; h++)
            if (o.Tablo[h] == 0) Assert.NotEqual(0, o.Notlar[h] & (1 << (o.Bulmaca.Cozum[h] - 1)));
            else Assert.Equal(0, o.Notlar[h]);
    }

    [Fact]
    public void Uc_hata_kaybettirir_ikinci_sans_surdurur_ama_rekor_saymaz()
    {
        Oyun o = YeniOyun();
        for (int i = 0; i < 3; i++) o.Yaz(Bos(o), o.Bulmaca.Cozum[Bos(o)] % 9 + 1);
        Assert.True(o.Kaybetti);
        o.DevamEt();
        Assert.False(o.Kaybetti);
        Assert.False(o.RekoraUygun);

        Oyun rahat = YeniOyun(sinirli: false);
        for (int i = 0; i < 5; i++) rahat.Yaz(Bos(rahat), rahat.Bulmaca.Cozum[Bos(rahat)] % 9 + 1);
        Assert.False(rahat.Kaybetti);
    }

    [Fact]
    public void Kayit_yarim_oyunu_ve_rekoru_geri_getirir_bozuk_dosyada_cokmez()
    {
        string klasor = Directory.CreateTempSubdirectory("cini-").FullName;
        string dosya = Path.Combine(klasor, "alt", "kayit.json");
        try
        {
            Oyun o = YeniOyun();
            o.NotDegistir(Bos(o), 4);
            o.Yaz(Bos(o, 1), o.Bulmaca.Cozum[Bos(o, 1)]);
            Kayit k = Kayit.Ac(dosya);
            k.YarimOyun = o.Kaydet();
            Assert.True(k.Yaz());

            Oyun o2 = new(Kayit.Ac(dosya).YarimOyun!);
            Assert.Equal(o.Tablo, o2.Tablo);
            Assert.Equal(o.Notlar, o2.Notlar);

            for (int h = 0; h < 81; h++) if (!o2.Verili(h)) o2.Yaz(h, o2.Bulmaca.Cozum[h]);
            Assert.True(o2.Bitti);
            Assert.True(k.Bitir(o2));
            Kayit k2 = Kayit.Ac(dosya);
            Assert.Null(k2.YarimOyun);
            Assert.Equal(1, k2.Ozet(Seviye.Kolay).Tamamlanan);
            Assert.NotNull(k2.Ozet(Seviye.Kolay).EnIyiSaniye);

            File.WriteAllText(dosya, "{ bozuk");
            Assert.Null(Kayit.Ac(dosya).YarimOyun);
            Assert.True(File.Exists(dosya + ".bozuk"));
            File.WriteAllText(dosya, """{"YarimOyun":{"Verilen":[1,2]}}""");
            Assert.Null(Kayit.Ac(dosya).YarimOyun);
        }
        finally { Directory.Delete(klasor, true); }
    }

    [Fact]
    public void Gunun_panosu_ayni_gun_ayni_bulmacadir()
    {
        var gun = new DateTime(2027, 1, 1);
        Assert.Equal(Kayit.GununBulmacasi(gun).Verilen, Kayit.GununBulmacasi(gun).Verilen);
        Assert.NotEqual(Kayit.GununBulmacasi(gun).Verilen, Kayit.GununBulmacasi(gun.AddDays(1)).Verilen);
    }
}
