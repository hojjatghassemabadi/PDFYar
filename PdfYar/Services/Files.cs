using Microsoft.Maui.ApplicationModel.DataTransfer;
namespace PdfYar.Services;
public static class Files {
 public static string Output(string ext) { var dir=Path.Combine(FileSystem.AppDataDirectory,"exports"); Directory.CreateDirectory(dir); return Path.Combine(dir,$"PDFYar_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}"[..31]+ext); }
 public static string Cache(string ext) => Path.Combine(FileSystem.CacheDirectory,Guid.NewGuid().ToString("N")+ext);
 public static async Task<string?> Pick(bool image=false) { var r=await FilePicker.Default.PickAsync(new PickOptions{PickerTitle=image?"انتخاب تصویر":"انتخاب PDF",FileTypes=image?FilePickerFileType.Images:new FilePickerFileType(new Dictionary<DevicePlatform,IEnumerable<string>>{{DevicePlatform.Android,new[]{"application/pdf"}}})}); return r==null?null:await Copy(r,image?".jpg":".pdf"); }
 public static async Task<string> Copy(FileResult r,string ext) { var p=Cache(ext); await using var input=await r.OpenReadAsync(); await using var output=File.Create(p); await input.CopyToAsync(output); return p; }
 public static async Task Share(string path) { var dir=Path.Combine(FileSystem.CacheDirectory,"sharing-root");Directory.CreateDirectory(dir);var copy=Path.Combine(dir,Path.GetFileName(path));File.Copy(path,copy,true);await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareFileRequest{Title="ذخیره یا ارسال فایل",File=new ShareFile(copy)}); }
}
