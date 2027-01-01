[English](README.md) | **Türkçe**

# Çini Sudoku (C#)

Her 3×3 kutuyu çözdükçe bir çini açılır; bulmaca bitince dokuz karodan tam bir pano çıkar.
C# ve [Avalonia](https://avaloniaui.net) ile yazılmış masaüstü oyunu; macOS, Windows ve Linux'ta derlenir.

![Bitmiş pano](docs/ekran/bitmis-pano.png)

| Menü | Oyun ortası | Koyu tema |
|---|---|---|
| ![Menü](docs/ekran/menu.png) | ![Oyun ortası](docs/ekran/oyun.png) | ![Koyu tema](docs/ekran/koyu-tema.png) |

## Çalıştırma
```bash
dotnet run --project CiniSudoku
```
Ya da VS Code'da F5 → "Çini Sudoku (pencere)".

## Tuşlar
| Tuş | İş |
|---|---|
| Oklar / fare | hücre seç |
| 1-9 | sayı yaz |
| Shift + 1-9 | not yaz |
| N | not modunu aç/kapat |
| D | bütün olası notları doldur |
| H | ipucu: her basış gerekçenin bir adımını anlatır, sonuncusu sayıyı yerleştirir |
| Sil, Backspace, 0 | hücreyi temizle |
| Ctrl/⌘ + Z, Ctrl/⌘ + Y | geri al, yinele |
| P ya da Boşluk | duraklat |
| Esc | menü (oyun kaydedilir) |

## Kurallar
- Zorluk boş hücre sayısıyla değil, çözmek için gereken teknikle belirlenir:
  Kolay (kutuda tek yer), Orta (satır/sütunda tek yer, tek aday), Zor (hizalı adaylar, ikililer),
  Uzman (üçlüler, X ve XY kanadı). Her bulmacanın tek çözümü vardır ve tahmin gerektirmez.
- Üç hatada oyun biter; istersen "rekorsuz devam et". Hata sınırı menüden kapatılabilir.
- İpucu ya da ikinci şans kullanılan oyun rekora yazılmaz.
- Günün panosu aynı gün herkese aynıdır; pazartesi kolay başlar, pazar uzman olur.

## Dosyalar
- `CiniSudoku/Mantik/`: oyunun kuralları, ekrandan bağımsız (`Uretici`, `Cozucu`, `Oyun`, `Kayit`)
- `CiniSudoku/Gorunum/`: çizimler (`Motif` çiniler, `Tahta`, `Cerceve`)
- `CiniSudoku/Ekranlar/`: menü ve oyun ekranı
- `CiniSudoku/Stiller.axaml`: renkler, yazılar, düğmeler (açık ve koyu tema)
- `CiniSudoku.Testler/`: mantık testleri ve pencereyi klavye/fareyle oynayan ekran testleri (`dotnet test CiniSudoku.Testler`)
- `Sudoku/`: ilk sürüm, terminalde oynanan konsol sudoku (`dotnet run --project Sudoku`)

Kayıt ve rekorlar macOS'ta `~/Library/Application Support/CiniSudoku/kayit.json` dosyasındadır.
Yazı tipleri: Philosopher ve Alegreya Sans (SIL Open Font License, lisansları `Varliklar/Yazi` içinde).
