using Microsoft.Maui.ApplicationModel.DataTransfer;
namespace PdfYar.Services;
public static class Files {
 public static string Output(string ext) { var dir=Path.Combine(FileSystem.AppDataDirectory,"exports"); Directory.CreateDirectory(dir); return Path.Combine(dir,$"PDFYar_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}"[..31]+ext); }
 public static string Cache(string ext) => Path.Combine(FileSystem.CacheDirectory,Guid.NewGuid().ToString("N")+ext);
 public static async Task<string?> Pick(bool image=false) { var r=await FilePicker.Default.PickAsync(new PickOptions{PickerTitle=image?"انتخاب تصویر":"انتخاب PDF",FileTypes=image?FilePickerFileType.Images:new FilePickerFileType(new Dictionary<DevicePlatform,IEnumerable<string>>{{DevicePlatform.Android,new[]{"application/pdf"}}})}); return r==null?null:await Copy(r,image?".jpg":".pdf"); }
 public sealed record RecentEntry(string Path,string Name);
 public static List<RecentEntry> Recent(){try{return (System.Text.Json.JsonSerializer.Deserialize<List<RecentEntry>>(Preferences.Default.Get("recent_pdf","[]"))??new()).Where(x=>File.Exists(x.Path)).ToList();}catch{return new();}}
 public static void ClearRecent()=>Preferences.Default.Remove("recent_pdf");
 public static void RemoveRecent(string path)=>Preferences.Default.Set("recent_pdf",System.Text.Json.JsonSerializer.Serialize(Recent().Where(x=>x.Path!=path).ToList()));
 public static async Task<string?> PickRecent(){var r=await FilePicker.Default.PickAsync(new PickOptions{PickerTitle="انتخاب PDF",FileTypes=new FilePickerFileType(new Dictionary<DevicePlatform,IEnumerable<string>>{{DevicePlatform.Android,new[]{"application/pdf"}}})});if(r==null)return null;var p=await Copy(r,".pdf");var entries=Recent();entries.Insert(0,new RecentEntry(p,r.FileName));Preferences.Default.Set("recent_pdf",System.Text.Json.JsonSerializer.Serialize(entries.Take(20)));return p;}
 public static async Task<string> Copy(FileResult r,string ext) { var p=Cache(ext); await using var input=await r.OpenReadAsync(); await using var output=File.Create(p); await input.CopyToAsync(output); return p; }
 public static async Task Share(string path) { if(!BazaarBilling.IsPro)throw new InvalidOperationException("اشتراک‌گذاری فقط در نسخه حرفه‌ای در دسترس است."); var dir=Path.Combine(FileSystem.CacheDirectory,"sharing-root");Directory.CreateDirectory(dir);var copy=Path.Combine(dir,Path.GetFileName(path));File.Copy(path,copy,true);await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareFileRequest{Title="ذخیره یا ارسال فایل",File=new ShareFile(copy)}); }
}
