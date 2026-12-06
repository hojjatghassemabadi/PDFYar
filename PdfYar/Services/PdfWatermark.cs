using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Android.Graphics;
using Bitmap=Android.Graphics.Bitmap;
using Canvas=Android.Graphics.Canvas;
using Paint=Android.Graphics.Paint;
using AColor=Android.Graphics.Color;
namespace PdfYar.Services;
internal static class PdfWatermark {
 internal static void Apply(PdfDocument doc){
  using var bitmap=Bitmap.CreateBitmap(720,160,Bitmap.Config.Argb8888!)!;
  using var canvas=new Canvas(bitmap);
  using var face=Typeface.Create("sans-serif",TypefaceStyle.Bold);
  // Android layout shapes the Persian text; no PDF font resolver is required.
  using var tp=new Android.Text.TextPaint(PaintFlags.AntiAlias){Color=new AColor(0,100,88,160),TextSize=86};
  tp.SetTypeface(face);
  const string label="PDF یار";
  using var layout=Android.Text.StaticLayout.Builder.Obtain(label,0,label.Length,tp,720).SetAlignment(Android.Text.Layout.Alignment.AlignCenter!).SetIncludePad(false).Build();
  canvas.Translate(0,(160-layout.Height)/2f);layout.Draw(canvas);
  using var stream=new MemoryStream();bitmap.Compress(Bitmap.CompressFormat.Png!,100,stream);stream.Position=0;
  using var image=XImage.FromStream(stream);
  foreach(var page in doc.Pages){using var g=XGraphics.FromPdfPage(page,XGraphicsPdfPageOptions.Append);double w=page.Width.Point,h=page.Height.Point;double width=Math.Min(110,w*.28),height=width*160/720;double margin=Math.Min(12,h*.025);g.DrawImage(image,Math.Max(0,w-width-margin),Math.Max(0,h-height-margin),width,height);}
 }
}
