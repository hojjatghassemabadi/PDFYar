using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Drawing;
using Android.Graphics;
using Bitmap=Android.Graphics.Bitmap;
using Paint=Android.Graphics.Paint;
using Canvas=Android.Graphics.Canvas;
using Android.Graphics.Pdf;
using ParcelFileDescriptor=Android.OS.ParcelFileDescriptor;
using ParcelFileMode=Android.OS.ParcelFileMode;
using System.IO.Compression;
using System.Xml.Linq;
using Pig=UglyToad.PdfPig.PdfDocument;
using Doc=PdfSharp.Pdf.PdfDocument;
using AColor=Android.Graphics.Color;
namespace PdfYar.Services;
public static class PdfTools {
 static void RequirePro(){if(!BazaarBilling.IsPro)throw new InvalidOperationException("این ابزار فقط در نسخه حرفه‌ای در دسترس است.");}
 static PdfRenderer Renderer(string path) => new(ParcelFileDescriptor.Open(new Java.IO.File(path),ParcelFileMode.ReadOnly)!);
 public static int Count(string path) { using var r=Renderer(path); return r.PageCount; }
 static Bitmap Render(PdfRenderer r,int index,int max) { using var p=r.OpenPage(index); double s=(double)max/Math.Max(p.Width,p.Height); var b=Bitmap.CreateBitmap(Math.Max(1,(int)(p.Width*s)),Math.Max(1,(int)(p.Height*s)),Bitmap.Config.Argb8888!)!; b.EraseColor(AColor.White); p.Render(b,null,null,PdfRenderMode.ForDisplay); return b; }
 public static byte[] Preview(string path,int index,int max=1500) { using var r=Renderer(path); using var b=Render(r,index,max); using var m=new MemoryStream(); b.Compress(Bitmap.CompressFormat.Png!,100,m); return m.ToArray(); }
 public static string Merge(IReadOnlyList<string> paths) { RequirePro(); using var output=new Doc(); var inputs=new List<Doc>(); try { foreach(var path in paths){var d=PdfReader.Open(path,PdfDocumentOpenMode.Import);inputs.Add(d); foreach(var p in d.Pages) output.AddPage(p); } return Save(output); } finally { foreach(var d in inputs)d.Dispose(); } }
 public static string Reorder(string path,IEnumerable<int> indices) { RequirePro(); using var input=PdfReader.Open(path,PdfDocumentOpenMode.Import); using var output=new Doc(); foreach(var n in indices) output.AddPage(input.Pages[n]); return Save(output); }
 static string Save(Doc d,bool working=false) {
  if(d.PageCount==0) throw new InvalidOperationException("هیچ صفحه‌ای انتخاب نشده است.");
  var pro=BazaarBilling.IsPro;
  if(working){var clean=Files.Cache(".pdf");try{d.Save(clean);return clean;}catch{File.Delete(clean);throw;}}
  if(!pro)PdfWatermark.Apply(d);var p=Files.Output(".pdf");try{d.Save(p);return p;}catch{if(File.Exists(p))File.Delete(p);throw;}
 }
 public static string ExportWorking(string path){RequirePro();var p=Files.Output(".pdf");try{File.Copy(path,p);return p;}catch{if(File.Exists(p))File.Delete(p);throw;}}
 public static string Images(IEnumerable<string> paths) { RequirePro(); using var output=new Doc(); foreach(var path in paths) { var options=new BitmapFactory.Options{InJustDecodeBounds=true}; BitmapFactory.DecodeFile(path,options); int sample=1; while(Math.Max(options.OutWidth,options.OutHeight)/sample>2400)sample*=2; options.InJustDecodeBounds=false;options.InSampleSize=sample;using var b=BitmapFactory.DecodeFile(path,options)??throw new InvalidOperationException("تصویر نامعتبر است."); AddImage(output,b,85,595,595.0*b.Height/b.Width); } return Save(output); }
 static void AddImage(Doc doc,Bitmap b,int quality,double width,double height) { var p=doc.AddPage();p.Width=XUnit.FromPoint(width);p.Height=XUnit.FromPoint(height);using var m=new MemoryStream();b.Compress(Bitmap.CompressFormat.Jpeg!,quality,m);m.Position=0;using var image=XImage.FromStream(m);using var g=XGraphics.FromPdfPage(p);g.DrawImage(image,0,0,width,height); }
 public static string Compress(string path,int max,int quality) { RequirePro(); using var r=Renderer(path);using var output=new Doc();for(int i=0;i<r.PageCount;i++){int w,h;using(var p=r.OpenPage(i)){w=p.Width;h=p.Height;}using var b=Render(r,i,max);AddImage(output,b,quality,w,h);}var result=Save(output);if(new FileInfo(result).Length>=new FileInfo(path).Length){File.Delete(result);throw new InvalidOperationException("این تنظیمات حجم فایل را کاهش نداد.");}return result; }
 public sealed record TextStyle(string Family, float Size, string Color, bool Bold=false, bool Italic=false);
 public static (int Width,int Height)[] PageSizes(string path){using var renderer=Renderer(path);var sizes=new (int Width,int Height)[renderer.PageCount];for(int i=0;i<sizes.Length;i++){using var p=renderer.OpenPage(i);sizes[i]=(p.Width,p.Height);}return sizes;}
 public static (int Width,int Height) PageSize(string path,int index){using var renderer=Renderer(path);using var p=renderer.OpenPage(index);return(p.Width,p.Height);}
 public sealed record SelectedFormat(string Text,TextStyle Style,string FontName,bool Mixed,Microsoft.Maui.Graphics.RectF? Bounds=null);
 public static SelectedFormat ReadSelectedFormat(string path,int index,float x,float y,float width,float height){
  using var doc=Pig.Open(path);var p=doc.GetPage(index+1);double w=p.Width,h=p.Height;
  // Select glyphs by intersection, rather than selecting whole words by their centers.
  bool Intersects(UglyToad.PdfPig.Content.Letter letter){
   var q=letter.GlyphRectangle;
   return q.Right/w>x && q.Left/w<x+width && 1-q.Bottom/h>y && 1-q.Top/h<y+height;
  }
  var words=p.GetWords().Select(word=>new { Word=word, Letters=word.Letters.Where(l=>!string.IsNullOrWhiteSpace(l.Value)&&Intersects(l)).ToList() })
   .Where(item=>item.Letters.Count>0).OrderByDescending(item=>item.Word.BoundingBox.Top).ToList();
  var letters=words.SelectMany(item=>item.Letters).ToList();
  Microsoft.Maui.Graphics.RectF? bounds=null;
  if(letters.Count>0){
   // Snap both horizontal edges to the selected glyphs; preserve complete glyph height.
   float left=(float)Math.Clamp(letters.Min(l=>l.GlyphRectangle.Left)/w,0,1);
   float right=(float)Math.Clamp(letters.Max(l=>l.GlyphRectangle.Right)/w,0,1);
   float top=(float)Math.Clamp(1-letters.Max(l=>l.GlyphRectangle.Top)/h,0,1);
   float bottom=(float)Math.Clamp(1-letters.Min(l=>l.GlyphRectangle.Bottom)/h,0,1);
   if(right>left&&bottom>top)bounds=new Microsoft.Maui.Graphics.RectF(left,top,right-left,bottom-top);
  }
  var lines=new List<List<(UglyToad.PdfPig.Content.Word Word,string Text)>>();
  foreach(var item in words){var q=item.Word.BoundingBox;var line=lines.FirstOrDefault(l=>Math.Abs(l[0].Word.BoundingBox.Bottom-q.Bottom)<=Math.Max(2,q.Height*.5));if(line==null){line=new();lines.Add(line);}line.Add((item.Word,string.Concat(item.Letters.Select(l=>l.Value))));}
  string text=string.Join("\n",lines.Select(line=>{bool rtl=line.SelectMany(item=>item.Text).Any(c=>c>=0x590&&c<=0x8ff);return string.Join(" ",(rtl?line.OrderByDescending(item=>item.Word.BoundingBox.Left):line.OrderBy(item=>item.Word.BoundingBox.Left)).Select(item=>item.Text));}));
  if(letters.Count==0)return new(text,new("sans-serif",12,"#202124"),"",false);
  string Hex(UglyToad.PdfPig.Content.Letter l){try{var (r,g,b)=l.Color.ToRGBValues();int Byte(double v)=>(int)Math.Round(Math.Clamp(v,0,1)*255);return $"#{Byte(r):X2}{Byte(g):X2}{Byte(b):X2}";}catch{return "#202124";}}
  var groups=letters.GroupBy(l=>new {Name=l.FontName??"",Size=Math.Round(l.PointSize,1),Color=Hex(l)}).OrderByDescending(g=>g.Count()).ToList();var key=groups[0].Key;
  var name=key.Name;var n=name.ToLowerInvariant();bool bold=n.Contains("bold")||n.Contains("black")||n.Contains("heavy");bool italic=n.Contains("italic")||n.Contains("oblique");
  var family=n.Contains("courier")||n.Contains("mono")?"monospace":n.Contains("times")||n.Contains("serif")&&!n.Contains("sans")||n.Contains("garamond")||n.Contains("georgia")?"serif":"sans-serif";
  return new(text,new(family,(float)Math.Clamp(double.IsFinite(key.Size)&&key.Size>0?key.Size:12,1,300),key.Color,bold,italic),name,groups.Count>1,bounds);
 }
 public static Microsoft.Maui.Graphics.RectF? WordAt(string path,int index,float x,float y){
  using var doc=Pig.Open(path);var p=doc.GetPage(index+1);double w=p.Width,h=p.Height;
  var candidates=p.GetWords().Select(word=>word.BoundingBox).Where(q=>q.Width>0&&q.Height>0).Select(q=>new Microsoft.Maui.Graphics.RectF((float)(q.Left/w),(float)(1-q.Top/h),(float)(q.Width/w),(float)(q.Height/h))).Where(q=>x>=q.Left&&x<=q.Right&&y>=q.Top&&y<=q.Bottom).OrderBy(q=>q.Width*q.Height).ToList();
  return candidates.Count==0?null:candidates[0];
 }
 public static string SelectedText(string path,int index,float x,float y,float width,float height)=>ReadSelectedFormat(path,index,x,y,width,height).Text;
 public sealed class TextHeightException : InvalidOperationException {
  public float RequiredHeightNormalized { get; }
  public TextHeightException(float required):base("ارتفاع کادر کافی نیست."){RequiredHeightNormalized=required;}
 }
 // Sample the dominant nearby background, never assume the paper is white.
 // This restores flat colored backgrounds; textured/photo backgrounds cannot be reconstructed exactly.
 static AColor SampleBackground(Bitmap source,int left,int top,int right,int bottom){
  var bins=new Dictionary<int,(int Count,long R,long G,long B)>();
  void Sample(int x,int y){
   if(x<0||x>=source.Width||y<0||y>=source.Height)return;
   int c=source.GetPixel(x,y);int r=(c>>16)&0xFF,g=(c>>8)&0xFF,b=c&0xFF;
   int key=((r>>4)<<8)|((g>>4)<<4)|(b>>4);
   bins.TryGetValue(key,out var n);bins[key]=(n.Count+1,n.R+r,n.G+g,n.B+b);
  }
  int stepX=Math.Max(1,(right-left)/160),stepY=Math.Max(1,(bottom-top)/100);
  // Prefer samples just inside the original selection: useful when a colored cell has white outside.
  for(int x=left;x<right;x+=stepX){Sample(x,top);Sample(x,bottom-1);}
  for(int y=top;y<bottom;y+=stepY){Sample(left,y);Sample(right-1,y);}
  // Add a sparse interior grid to detect the background between glyphs.
  for(int y=top;y<bottom;y+=Math.Max(1,(bottom-top)/24))
   for(int x=left;x<right;x+=Math.Max(1,(right-left)/48))Sample(x,y);
  if(bins.Count==0){int pixel=source.GetPixel(Math.Clamp(left,0,source.Width-1),Math.Clamp(top,0,source.Height-1));return AColor.Rgb((pixel>>16)&0xFF,(pixel>>8)&0xFF,pixel&0xFF);}
  var best=bins.Values.OrderByDescending(v=>v.Count).First();
  return AColor.Rgb((int)(best.R/best.Count),(int)(best.G/best.Count),(int)(best.B/best.Count));
 }
 public static byte[] StyledPreview(byte[] original,int pageWidth,float x,float y,float width,float height,string replacement,TextStyle style,Microsoft.Maui.Graphics.RectF? destination=null){
  using var source=BitmapFactory.DecodeByteArray(original,0,original.Length)??throw new InvalidOperationException("تصویر نامعتبر است.");
  using var bitmap=source.Copy(Bitmap.Config.Argb8888!,true)!;using var canvas=new Canvas(bitmap);
  float l=Math.Clamp(x,0,1)*bitmap.Width,t=Math.Clamp(y,0,1)*bitmap.Height,r=Math.Clamp(x+width,0,1)*bitmap.Width,b=Math.Clamp(y+height,0,1)*bitmap.Height;
  if(width>0&&height>0){
  int eraseLeft=Math.Clamp((int)Math.Floor(l),0,bitmap.Width-1),eraseTop=Math.Clamp((int)Math.Floor(t),0,bitmap.Height-1);
  int eraseRight=Math.Clamp((int)Math.Ceiling(r),eraseLeft+1,bitmap.Width),eraseBottom=Math.Clamp((int)Math.Ceiling(b),eraseTop+1,bitmap.Height);
  using var background=new Paint{Color=SampleBackground(source,eraseLeft,eraseTop,eraseRight,eraseBottom)};
  canvas.DrawRect(eraseLeft,eraseTop,eraseRight,eraseBottom,background);
  }
  if(destination is { } d){l=d.X*bitmap.Width;t=d.Y*bitmap.Height;r=(d.X+d.Width)*bitmap.Width;b=(d.Y+d.Height)*bitmap.Height;}
  if(!string.IsNullOrWhiteSpace(replacement)){
   int available=Math.Max(1,(int)Math.Floor(r-l));var face=style.Bold?(style.Italic?TypefaceStyle.BoldItalic:TypefaceStyle.Bold):(style.Italic?TypefaceStyle.Italic:TypefaceStyle.Normal);
   using var typeface=Typeface.Create(style.Family,face);using var paint=new Android.Text.TextPaint(PaintFlags.AntiAlias){Color=AColor.ParseColor(style.Color),TextSize=style.Size*bitmap.Width/pageWidth};paint.SetTypeface(typeface);
   using var layout=Android.Text.StaticLayout.Builder.Obtain(replacement,0,replacement.Length,paint,available).SetAlignment(Android.Text.Layout.Alignment.AlignNormal!).SetIncludePad(false).Build();
   // Measure visible ink rather than the font's full line box. Keep the requested font size.
   int layoutHeight=Math.Max(1,layout.Height);
   if((long)available*layoutHeight>16000000)throw new InvalidOperationException("متن بیش از حد طولانی است؛ اندازه یا طول متن را کاهش دهید.");
   using var ink=Bitmap.CreateBitmap(available,layoutHeight,Bitmap.Config.Argb8888!)!;
   using(var inkCanvas=new Canvas(ink)){layout.Draw(inkCanvas);}
   int first=layoutHeight,last=-1;var pixels=new int[available];
   for(int row=0;row<layoutHeight;row++){
    ink.GetPixels(pixels,0,available,0,row,available,1);
    if(Array.Exists(pixels,p=>(p & unchecked((int)0xFF000000))!=0)){first=Math.Min(first,row);last=row;}
   }
   if(last>=first){
    int visibleHeight=last-first+1;
    // Do not resize the font or destination: the user controls the height.
    if(visibleHeight>b-t+0.01f)throw new TextHeightException((visibleHeight+1f)/bitmap.Height);
    canvas.Save();canvas.ClipRect(l,t,r,b);
    canvas.DrawBitmap(ink,l,t-first,null);canvas.Restore();
   }
  }
  using var stream=new MemoryStream();bitmap.Compress(Bitmap.CompressFormat.Png!,100,stream);return stream.ToArray();
 }
 // Crop only for the editor display. The full-resolution image is saved separately.
 public readonly record struct CropBounds(int Left,int Top,int PixelWidth,int PixelHeight,int SourceWidth,int SourceHeight);
 public static CropBounds SelectionBounds(byte[] png,float x,float y,float width,float height){
  using var options=new BitmapFactory.Options{InJustDecodeBounds=true};BitmapFactory.DecodeByteArray(png,0,png.Length,options);return Bounds(options.OutWidth,options.OutHeight,x,y,width,height);
 }
 static CropBounds Bounds(int sw,int sh,float x,float y,float width,float height){
  float l=Math.Clamp(x,0,1)*sw,t=Math.Clamp(y,0,1)*sh;
  float r=Math.Clamp(x+width,0,1)*sw,b=Math.Clamp(y+height,0,1)*sh;
  float w=Math.Min(sw,Math.Max((r-l)*1.18f,sw*.25f));
  float h=Math.Min(sh,Math.Max((b-t)*1.35f,w*.40f));
  int cw=Math.Clamp((int)Math.Ceiling(w),1,sw),ch=Math.Clamp((int)Math.Ceiling(h),1,sh);
  int left=Math.Clamp((int)Math.Floor((l+r-cw)/2),0,sw-cw),top=Math.Clamp((int)Math.Floor((t+b-ch)/2),0,sh-ch);
  return new(left,top,cw,ch,sw,sh);
 }
 public static byte[] SelectionPreview(byte[] png,float x,float y,float width,float height){
  using var source=BitmapFactory.DecodeByteArray(png,0,png.Length)??throw new InvalidOperationException("تصویر نامعتبر است.");
  var bounds=Bounds(source.Width,source.Height,x,y,width,height);int left=bounds.Left,top=bounds.Top,cw=bounds.PixelWidth,ch=bounds.PixelHeight;
  float l=x*source.Width,t=y*source.Height,r=(x+width)*source.Width,b=(y+height)*source.Height;
  using var bitmap=Bitmap.CreateBitmap(cw,ch,Bitmap.Config.Argb8888!)!;
  using var canvas=new Canvas(bitmap);canvas.DrawBitmap(source,-left,-top,null);
  using var outline=new Paint(PaintFlags.AntiAlias){Color=AColor.ParseColor("#008577"),StrokeWidth=Math.Max(2,cw*.003f)};
  outline.SetStyle(Paint.Style.Stroke);canvas.DrawRect(l-left,t-top,r-left,b-top,outline);
  using var stream=new MemoryStream();bitmap.Compress(Bitmap.CompressFormat.Png!,100,stream);return stream.ToArray();
 }
 public static string SaveStyledPage(string path,int index,byte[] png){
  using var input=PdfReader.Open(path,PdfDocumentOpenMode.Import);using var output=new Doc();var (pw,ph)=PageSize(path,index);
  for(int i=0;i<input.PageCount;i++){if(i!=index){output.AddPage(input.Pages[i]);continue;}var page=output.AddPage();page.Width=XUnit.FromPoint(pw);page.Height=XUnit.FromPoint(ph);using var stream=new MemoryStream(png);using var img=XImage.FromStream(stream);using var graphics=XGraphics.FromPdfPage(page);graphics.DrawImage(img,0,0,pw,ph);}
  return Save(output,true);
 }
 public static string Protect(string path,string password) { RequirePro(); using var d=PdfReader.Open(path,PdfDocumentOpenMode.Modify);d.SecuritySettings.UserPassword=password;d.SecuritySettings.OwnerPassword=Guid.NewGuid().ToString("N");d.SecurityHandler.SetEncryptionToV4UsingAES();return Save(d); }
 public static string Extract(string path) { using var d=Pig.Open(path);return string.Join("\n\n",d.GetPages().Select(p=>UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(p))); }
 public static string TextFile(string text) {RequirePro();var p=Files.Output(".txt");File.WriteAllText(p,text);return p;}
 public static string Word(string text) {RequirePro();var p=Files.Output(".docx");using var zip=ZipFile.Open(p,ZipArchiveMode.Create);void Put(string n,string s){using var writer=new StreamWriter(zip.CreateEntry(n).Open());writer.Write(s);}Put("[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");Put("_rels/.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";var body=new XElement(w+"body",text.Split('\n').Select(line=>new XElement(w+"p",new XElement(w+"r",new XElement(w+"t",new XAttribute(XNamespace.Xml+"space","preserve"),new string(line.Where(c=>System.Xml.XmlConvert.IsXmlChar(c)).ToArray()))))));Put("word/document.xml",new XElement(w+"document",new XAttribute(XNamespace.Xmlns+"w",w),body).ToString());return p; }
 public static string Overlay(string path,int page,byte[] png) {using var d=PdfReader.Open(path,PdfDocumentOpenMode.Modify);var p=d.Pages[page];using(var m=new MemoryStream(png))using(var img=XImage.FromStream(m))using(var g=XGraphics.FromPdfPage(p,XGraphicsPdfPageOptions.Append)){g.DrawImage(img,0,0,p.Width.Point,p.Height.Point);}return Save(d,true);}
 public static byte[] TextOverlay(string text,float x,float y,int width,int height) {using var b=Bitmap.CreateBitmap(width,height,Bitmap.Config.Argb8888!)!;using var c=new Canvas(b);using var paint=new Android.Text.TextPaint( PaintFlags.AntiAlias){Color=AColor.Black,TextSize=Math.Max(18,width/25f)};var layout=Android.Text.StaticLayout.Builder.Obtain(text,0,text.Length,paint,Math.Max(1,(int)(width*(1-x)))).SetAlignment(Android.Text.Layout.Alignment.AlignNormal!).Build();c.Translate(x*width,y*height);layout.Draw(c);using var m=new MemoryStream();b.Compress(Bitmap.CompressFormat.Png!,100,m);return m.ToArray();}
}
