// Rastgele, tek çözümlü sudoku bulmacası üretir.
// 1) Boş tabloyu geri izleme (backtracking) ile rastgele doldurur -> çözüm.
// 2) Çözümden hücre siler; her silmede bulmacanın hâlâ tek çözümü olduğunu kontrol eder.
class SudokuUretici
{
    readonly Random rastgele = new Random();

    public (int[,] bulmaca, int[,] cozum) Uret(int silinecekHucre)
    {
        int[,] cozum = new int[9, 9];
        Doldur(cozum);

        int[,] bulmaca = (int[,])cozum.Clone();

        // Hücreleri karışık sırayla dolaş, silebildiğin kadar sil
        List<int> hucreler = Enumerable.Range(0, 81).OrderBy(_ => rastgele.Next()).ToList();
        int silinen = 0;
        foreach (int hucre in hucreler)
        {
            if (silinen >= silinecekHucre)
                break;

            int satir = hucre / 9;
            int sutun = hucre % 9;
            int eski = bulmaca[satir, sutun];
            bulmaca[satir, sutun] = 0;

            if (CozumSay(bulmaca, 2) != 1)
                bulmaca[satir, sutun] = eski; // tek çözüm bozuldu, geri koy
            else
                silinen++;
        }

        return (bulmaca, cozum);
    }

    // Sayı bu hücreye kurallara göre konabilir mi? (satır, sütun ve 3x3 kutu)
    public static bool Uygun(int[,] tablo, int satir, int sutun, int sayi)
    {
        for (int i = 0; i < 9; i++)
        {
            if (tablo[satir, i] == sayi || tablo[i, sutun] == sayi)
                return false;
        }

        int kutuSatir = satir / 3 * 3;
        int kutuSutun = sutun / 3 * 3;
        for (int s = kutuSatir; s < kutuSatir + 3; s++)
        {
            for (int k = kutuSutun; k < kutuSutun + 3; k++)
            {
                if (tablo[s, k] == sayi)
                    return false;
            }
        }
        return true;
    }

    bool Doldur(int[,] tablo)
    {
        for (int hucre = 0; hucre < 81; hucre++)
        {
            int satir = hucre / 9;
            int sutun = hucre % 9;
            if (tablo[satir, sutun] != 0)
                continue;

            foreach (int sayi in Enumerable.Range(1, 9).OrderBy(_ => rastgele.Next()))
            {
                if (Uygun(tablo, satir, sutun, sayi))
                {
                    tablo[satir, sutun] = sayi;
                    if (Doldur(tablo))
                        return true;
                    tablo[satir, sutun] = 0;
                }
            }
            return false; // hiçbir sayı olmadı, geri dön
        }
        return true; // boş hücre kalmadı
    }

    // Çözüm sayısını "sinir"e ulaşınca saymayı bırakır (tek mi değil mi bilmek yeterli)
    int CozumSay(int[,] tablo, int sinir)
    {
        for (int hucre = 0; hucre < 81; hucre++)
        {
            int satir = hucre / 9;
            int sutun = hucre % 9;
            if (tablo[satir, sutun] != 0)
                continue;

            int toplam = 0;
            for (int sayi = 1; sayi <= 9 && toplam < sinir; sayi++)
            {
                if (Uygun(tablo, satir, sutun, sayi))
                {
                    tablo[satir, sutun] = sayi;
                    toplam += CozumSay(tablo, sinir - toplam);
                    tablo[satir, sutun] = 0;
                }
            }
            return toplam;
        }
        return 1; // tablo dolu: bir çözüm bulundu
    }
}
