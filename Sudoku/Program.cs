using System.Diagnostics;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

const int HataHakki = 3;

while (true)
{
    int silinecek = ZorlukSec();
    if (silinecek == 0)
        break;

    Console.Clear();
    Console.WriteLine("Bulmaca hazırlanıyor...");
    var (bulmaca, cozum) = new SudokuUretici().Uret(silinecek);

    bool tekrar = Oyna(bulmaca, cozum);
    if (!tekrar)
        break;
}

Console.CursorVisible = true;
Console.Clear();
Console.WriteLine("Görüşürüz!");

// Menü: silinecek hücre sayısını döndürür, çıkışta 0
static int ZorlukSec()
{
    Console.CursorVisible = true;
    Console.Clear();
    Console.WriteLine("=== SUDOKU ===");
    Console.WriteLine();
    Console.WriteLine("1) Kolay");
    Console.WriteLine("2) Orta");
    Console.WriteLine("3) Zor");
    Console.WriteLine("Q) Çıkış");
    Console.WriteLine();
    Console.Write("Seçimin: ");

    while (true)
    {
        ConsoleKey tus = Console.ReadKey(true).Key;
        switch (tus)
        {
            case ConsoleKey.D1: case ConsoleKey.NumPad1: return 36;
            case ConsoleKey.D2: case ConsoleKey.NumPad2: return 46;
            case ConsoleKey.D3: case ConsoleKey.NumPad3: return 54;
            case ConsoleKey.Q: case ConsoleKey.Escape: return 0;
        }
    }
}

// Bir oyunu oynatır; menüye/yeni oyuna dönülecekse true, programdan çıkılacaksa false
static bool Oyna(int[,] bulmaca, int[,] cozum)
{
    int[,] tablo = (int[,])bulmaca.Clone();
    int imlecSatir = 0, imlecSutun = 0;
    int hata = 0;
    string mesaj = "";
    Stopwatch sure = Stopwatch.StartNew();

    Console.CursorVisible = false;
    Console.Clear();

    while (true)
    {
        Ciz(bulmaca, tablo, cozum, imlecSatir, imlecSutun, hata, mesaj);
        mesaj = "";

        if (Bitti(tablo, cozum))
        {
            sure.Stop();
            return SonEkran($"Tebrikler, çözdün! Süre: {sure.Elapsed:mm\\:ss}");
        }
        if (hata >= HataHakki)
        {
            sure.Stop();
            return SonEkran("Hata hakkın bitti, kaybettin.");
        }

        ConsoleKeyInfo bilgi = Console.ReadKey(true);
        switch (bilgi.Key)
        {
            case ConsoleKey.UpArrow: imlecSatir = (imlecSatir + 8) % 9; break;
            case ConsoleKey.DownArrow: imlecSatir = (imlecSatir + 1) % 9; break;
            case ConsoleKey.LeftArrow: imlecSutun = (imlecSutun + 8) % 9; break;
            case ConsoleKey.RightArrow: imlecSutun = (imlecSutun + 1) % 9; break;

            case ConsoleKey.Backspace:
            case ConsoleKey.Delete:
            case ConsoleKey.D0:
            case ConsoleKey.NumPad0:
                if (bulmaca[imlecSatir, imlecSutun] == 0)
                    tablo[imlecSatir, imlecSutun] = 0;
                break;

            case ConsoleKey.Q:
            case ConsoleKey.Escape:
                return true; // menüye dön

            default:
                if (char.IsDigit(bilgi.KeyChar) && bilgi.KeyChar != '0')
                {
                    if (bulmaca[imlecSatir, imlecSutun] != 0)
                    {
                        mesaj = "Bu hücre bulmacanın kendi sayısı, değiştirilemez.";
                        break;
                    }

                    int sayi = bilgi.KeyChar - '0';
                    if (tablo[imlecSatir, imlecSutun] == sayi)
                        break; // aynı sayıyı tekrar yazmak hata sayılmasın

                    tablo[imlecSatir, imlecSutun] = sayi;
                    if (sayi != cozum[imlecSatir, imlecSutun])
                    {
                        hata++;
                        mesaj = "Yanlış sayı!";
                    }
                }
                break;
        }
    }
}

static void Ciz(int[,] bulmaca, int[,] tablo, int[,] cozum, int imlecSatir, int imlecSutun, int hata, string mesaj)
{
    // Clear yerine başa dönüp üstüne yazıyoruz, böylece ekran titremiyor
    Console.SetCursorPosition(0, 0);
    Console.WriteLine("=== SUDOKU ===            ");
    Console.WriteLine($"Hata: {hata}/{HataHakki}     ");
    Console.WriteLine();

    for (int satir = 0; satir < 9; satir++)
    {
        if (satir % 3 == 0)
            Console.WriteLine("+-------+-------+-------+");

        for (int sutun = 0; sutun < 9; sutun++)
        {
            if (sutun % 3 == 0)
                Console.Write("| ");

            int sayi = tablo[satir, sutun];
            bool imlecBurada = satir == imlecSatir && sutun == imlecSutun;

            if (imlecBurada)
            {
                Console.BackgroundColor = ConsoleColor.DarkCyan;
                Console.ForegroundColor = ConsoleColor.White;
            }
            else if (bulmaca[satir, sutun] != 0)
                Console.ForegroundColor = ConsoleColor.Gray;      // bulmacanın sayısı
            else if (sayi != 0 && sayi != cozum[satir, sutun])
                Console.ForegroundColor = ConsoleColor.Red;       // yanlış
            else
                Console.ForegroundColor = ConsoleColor.Cyan;      // senin yazdığın

            Console.Write(sayi == 0 ? "." : sayi.ToString());
            Console.ResetColor();
            Console.Write(" ");
        }
        Console.WriteLine("|");
    }
    Console.WriteLine("+-------+-------+-------+");
    Console.WriteLine();
    Console.WriteLine("Oklar: gez   1-9: yaz   0/Sil: temizle   Q: menü");
    Console.WriteLine(mesaj.PadRight(55));
}

static bool Bitti(int[,] tablo, int[,] cozum)
{
    for (int satir = 0; satir < 9; satir++)
    {
        for (int sutun = 0; sutun < 9; sutun++)
        {
            if (tablo[satir, sutun] != cozum[satir, sutun])
                return false;
        }
    }
    return true;
}

// Oyun sonu: Y yeni oyun (true), Q çıkış (false)
static bool SonEkran(string mesaj)
{
    Console.WriteLine();
    Console.WriteLine(mesaj);
    Console.WriteLine("Y: yeni oyun   Q: çıkış");
    while (true)
    {
        ConsoleKey tus = Console.ReadKey(true).Key;
        if (tus == ConsoleKey.Y)
            return true;
        if (tus == ConsoleKey.Q || tus == ConsoleKey.Escape)
            return false;
    }
}
