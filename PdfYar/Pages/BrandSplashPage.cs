namespace PdfYar.Pages;
public sealed class BrandSplashPage : ContentPage {
 bool started;
 public BrandSplashPage(){NavigationPage.SetHasNavigationBar(this,false);BackgroundColor=Color.FromArgb("#E8F7F5");Content=new Image{Source="splash_art.png",Aspect=Aspect.AspectFit};}
 protected override async void OnAppearing(){base.OnAppearing();if(started)return;started=true;await Task.Delay(850);var home=new HomePage();Navigation.InsertPageBefore(home,this);await Navigation.PopAsync(false);}
}
