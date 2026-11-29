namespace PdfYar;
public static class MauiProgram { public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build(); }
public sealed class App : Application { protected override Window CreateWindow(IActivationState? state) => new(new NavigationPage(new Pages.BrandSplashPage()){BarBackgroundColor=Color.FromArgb("#006E61"),BarTextColor=Colors.White}); }
