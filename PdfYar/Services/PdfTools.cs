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
 static PdfRenderer Renderer(string path) => new(ParcelFileDescriptor.Open(new Java.IO.File(path),ParcelFileMode.ReadOnly)!);
 public static int Count(string path) { using var r=Renderer(path); return r.PageCount; }
 static Bitmap Render(PdfRenderer r,int index,int max) { using var p=r.OpenPage(index); double s=(double)max/Math.Max(p.Width,p.Height); var b=Bitmap.CreateBitmap(Math.Max(1,(int)(p.Width*s)),Math.Max(1,(int)(p.Height*s)),Bitmap.Config.Argb8888!)!; b.EraseColor(AColor.White); p.Render(b,null,null,PdfRenderMode.ForDisplay); return b; }
 public static byte[] Preview(string path,int index,int max=1500) { using var r=Renderer(path); using var b=Render(r,index,max); using var m=new MemoryStream(); b.Compress(Bitmap.CompressFormat.Png!,100,m); return m.ToArray(); }
 public static string Merge(IReadOnlyList<string> paths) { using var output=new Doc(); var inputs=new List<Doc>(); try { foreach(var path in paths){var d=PdfReader.Open(path,PdfDocumentOpenMode.Import);inputs.Add(d); foreach(var p in d.Pages) output.AddPage(p); } return Save(output); } finally { foreach(var d in inputs)d.Dispose(); } }
 public static string Reorder(string path,IEnumerable<int> indices) { using var input=PdfReader.Open(path,PdfDocumentOpenMode.Import); using var output=new Doc(); foreach(var n in indices) output.AddPage(input.Pages[n]); return Save(output); }
 static string Save(Doc d) { if(d.PageCount==0) throw new InvalidOperationException("هیچ صفحه‌ای انتخاب نشده است."); var p=Files.Output(".pdf"); d.Save(p); return p; }
 public static string Images(IEnumerable<string> paths) { using var output=new Doc(); foreach(var path in paths) { var options=new BitmapFactory.Options{InJustDecodeBounds=true}; BitmapFactory.DecodeFile(path,options); int sample=1; while(Math.Max(options.OutWidth,options.OutHeight)/sample>2400)sample*=2; options.InJustDecodeBounds=false;options.InSampleSize=sample;using var b=BitmapFactory.DecodeFile(path,options)??throw new InvalidOperationException("تصویر نامعتبر است."); AddImage(output,b,85,595,595.0*b.Height/b.Width); } return Save(output); }
 static void AddImage(Doc doc,Bitmap b,int quality,double width,double height) { var p=doc.AddPage();p.Width=XUnit.FromPoint(width);p.Height=XUnit.FromPoint(height);using var m=new MemoryStream();b.Compress(Bitmap.CompressFormat.Jpeg!,quality,m);m.Position=0;using var image=XImage.FromStream(m);using var g=XGraphics.FromPdfPage(p);g.DrawImage(image,0,0,width,height); }
 public static string Compress(string path,int max,int quality) { using var r=Renderer(path);using var output=new Doc();for(int i=0;i<r.PageCount;i++){int w,h;using(var p=r.OpenPage(i)){w=p.Width;h=p.Height;}using var b=Render(r,i,max);AddImage(output,b,quality,w,h);}var result=Save(output);if(new FileInfo(result).Length>=new FileInfo(path).Length){File.Delete(result);throw new InvalidOperationException("این تنظیمات حجم فایل را کاهش نداد.");}return result; }
 public static string Protect(string path,string password) { using var d=PdfReader.Open(path,PdfDocumentOpenMode.Modify);d.SecuritySettings.UserPassword=password;d.SecuritySettings.OwnerPassword=Guid.NewGuid().ToString("N");d.SecurityHandler.SetEncryptionToV4UsingAES();return Save(d); }
 public static string Extract(string path) { using var d=Pig.Open(path);return string.Join("\n\n",d.GetPages().Select(p=>UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(p))); }
 public static string TextFile(string text) {var p=Files.Output(".txt");File.WriteAllText(p,text);return p;}
 public static string Word(string text) {var p=Files.Output(".docx");using var zip=ZipFile.Open(p,ZipArchiveMode.Create);void Put(string n,string s){using var writer=new StreamWriter(zip.CreateEntry(n).Open());writer.Write(s);}Put("[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");Put("_rels/.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";var body=new XElement(w+"body",text.Split('\n').Select(line=>new XElement(w+"p",new XElement(w+"r",new XElement(w+"t",new XAttribute(XNamespace.Xml+"space","preserve"),new string(line.Where(c=>System.Xml.XmlConvert.IsXmlChar(c)).ToArray()))))));Put("word/document.xml",new XElement(w+"document",new XAttribute(XNamespace.Xmlns+"w",w),body).ToString());return p; }
 public static string Overlay(string path,int page,byte[] png) {using var d=PdfReader.Open(path,PdfDocumentOpenMode.Modify);var p=d.Pages[page];using(var m=new MemoryStream(png))using(var img=XImage.FromStream(m))using(var g=XGraphics.FromPdfPage(p,XGraphicsPdfPageOptions.Append)){g.DrawImage(img,0,0,p.Width.Point,p.Height.Point);}return Save(d);}
 public static byte[] TextOverlay(string text,float x,float y,int width,int height) {using var b=Bitmap.CreateBitmap(width,height,Bitmap.Config.Argb8888!)!;using var c=new Canvas(b);using var paint=new Android.Text.TextPaint( PaintFlags.AntiAlias){Color=AColor.Black,TextSize=Math.Max(18,width/25f)};var layout=Android.Text.StaticLayout.Builder.Obtain(text,0,text.Length,paint,Math.Max(1,(int)(width*(1-x)))).SetAlignment(Android.Text.Layout.Alignment.AlignNormal!).Build();c.Translate(x*width,y*height);layout.Draw(c);using var m=new MemoryStream();b.Compress(Bitmap.CompressFormat.Png!,100,m);return m.ToArray();}
}
