using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CiniSudoku.Gorunum;
using CiniSudoku.Mantik;

namespace CiniSudoku.Testler;

public class Galeri
{
    class Pano : Control
    {
        public override void Render(DrawingContext ctx)
        {
            for (int s = 0; s < 4; s++)
            {
                bool koyu = s == 3;
                CiniBoya b = Motif.Boya((Seviye)s, koyu);
                ctx.FillRectangle(new SolidColorBrush(b.Sir), new Rect(s * 400, 0, 390, 390));
                for (int k = 0; k < 9; k++)
                    Motif.Kutu(ctx, new Rect(s * 400 + k % 3 * 130, k / 3 * 130, 130, 130), k, (Seviye)s, b);
            }
            int y = 400;
            foreach (string f in new[] { "Philosopher", "Alegreya Sans" })
            {
                var yazi = new FormattedText("1234567890  Çini Sudoku Günün Panosu ğşıİ", new("tr-TR"), FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("avares://CiniSudoku/Varliklar/Yazi#" + f), weight: FontWeight.Bold), 60, Brushes.Navy);
                ctx.DrawText(yazi, new Point(10, y));
                y += 80;
            }
        }
    }

    [Fact]
    public Task Motifler() => Goruntu.Calistir(async () =>
    {
        var w = new Window { Width = 1600, Height = 650, Background = Brushes.White, Content = new Pano() };
        w.Show();
        await Task.Delay(50);
        w.Kaydet("motifler");
        w.Close();
    });
}
