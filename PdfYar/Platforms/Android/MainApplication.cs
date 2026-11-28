using Android.App;
using Android.Runtime;
namespace PdfYar;
[Android.App.ApplicationAttribute]
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership) { protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp(); }
