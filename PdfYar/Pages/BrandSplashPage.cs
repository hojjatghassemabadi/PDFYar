namespace PdfYar.Pages;
public sealed class BrandSplashPage : ContentPage {
 bool started;
 public BrandSplashPage(){NavigationPage.SetHasNavigationBar(this,false);BackgroundColor=Ui.Mint;var stack=new VerticalStackLayout{Spacing=14,Padding=28,VerticalOptions=LayoutOptions.Center,HorizontalOptions=LayoutOptions.Fill};stack.Children.Add(new Image{Source="hero.png",HeightRequest=240,Aspect=Aspect.AspectFit});stack.Children.Add(new Label{Text=Ui.Title,FlowDirection=FlowDirection.LeftToRight,HorizontalTextAlignment=TextAlignment.Center,TextColor=Ui.Dark,FontSize=34,FontAttributes=FontAttributes.Bold});stack.Children.Add(new Label{Text="خواندن، ویرایش و امضای PDF",TextColor=Ui.Dark,HorizontalTextAlignment=TextAlignment.Center,FontSize=16});stack.Children.Add(new Label{Text=$"نسخه {AppInfo.Current.VersionString}",TextColor=Ui.Muted,HorizontalTextAlignment=TextAlignment.Center,FontSize=14});Content=stack;}
 protected override async void OnAppearing(){base.OnAppearing();if(started)return;started=true;await Task.Delay(2000);var home=new HomePage();Navigation.InsertPageBefore(home,this);await Navigation.PopAsync(false);}
}
