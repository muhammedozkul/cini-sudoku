# Sudoku (C# konsol)

Terminalde oynanan sudoku. Her oyunda rastgele, tek çözümlü yeni bir bulmaca üretilir.

## Çalıştırma
```bash
cd ~/Projeler/sudoku
dotnet run --project Sudoku
```
Ya da `Sudoku.sln` dosyasını Visual Studio / VS Code ile aç ve çalıştır.

## Tuşlar
- Oklar: hücreler arasında gez
- 1-9: sayı yaz · 0 / Backspace / Delete: temizle
- Q: menüye dön (menüdeyken çıkış)

## Kurallar
- Zorluk: Kolay 36, Orta 46, Zor 54 boş hücre.
- Yanlış sayı kırmızı görünür ve hata sayılır; 3 hatada oyun biter.
- Gri sayılar bulmacanın kendisidir, değiştirilemez; senin yazdıkların camgöbeği.

## Dosyalar
- `Sudoku/Program.cs`: menü, oyun döngüsü, ekrana çizim
- `Sudoku/SudokuUretici.cs`: bulmaca üretme (geri izleme + tek çözüm kontrolü)
