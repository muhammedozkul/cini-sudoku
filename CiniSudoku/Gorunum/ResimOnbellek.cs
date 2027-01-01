using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace CiniSudoku.Gorunum;

// Yüzlerce şekilden oluşan çizimleri bir kez resme döker, sonra hep o resmi kullanır.
// Boy, ekran ölçeği ya da tema değişince hepsi yeniden çizilir.
public class ResimOnbellek
{
    readonly Dictionary<int, RenderTargetBitmap> resimler = [];
    object? surum;

    public void Ciz(DrawingContext ctx, int ad, object yeniSurum, Rect alan, double olcek, Action<DrawingContext> cizim)
    {
        if (!yeniSurum.Equals(surum)) { Bosalt(); surum = yeniSurum; }
        if (!resimler.TryGetValue(ad, out RenderTargetBitmap? r))
        {
            var boy = new PixelSize(Math.Max(1, (int)Math.Ceiling(alan.Width * olcek)), Math.Max(1, (int)Math.Ceiling(alan.Height * olcek)));
            resimler[ad] = r = new RenderTargetBitmap(boy, new Vector(96 * olcek, 96 * olcek));
            using DrawingContext c = r.CreateDrawingContext();
            cizim(c);
        }
        // Kaynak dikdörtgen piksel cinsindendir; hedef, ekran ölçeğinden bağımsız birimdedir
        ctx.DrawImage(r, new Rect(0, 0, r.PixelSize.Width, r.PixelSize.Height), new Rect(alan.Position, r.Size));
    }

    void Bosalt()
    {
        foreach (RenderTargetBitmap r in resimler.Values) r.Dispose();
        resimler.Clear();
    }
}
