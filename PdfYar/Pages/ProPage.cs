using PdfYar.Services;
namespace PdfYar.Pages;
public sealed class ProPage:ContentPage {
 readonly Label status=new(){TextColor=Color.FromArgb("#093F39"),HorizontalTextAlignment=TextAlignment.Center,FontSize=16};
 readonly Label price=new(){TextColor=Color.FromArgb("#006E61"),FontSize=24,FontAttributes=FontAttributes.Bold,HorizontalTextAlignment=TextAlignment.Center};
 readonly Button buy=new(){Text="خرید دائمی از کافه‌بازار",BackgroundColor=Color.FromArgb("#006E61"),TextColor=Colors.White,CornerRadius=16};
 readonly Button restore=new(){Text="بازیابی خرید قبلی",BackgroundColor=Colors.White,TextColor=Color.FromArgb("#006E61"),CornerRadius=16};
 readonly ActivityIndicator busy=new(){Color=Color.FromArgb("#006E61")};bool running;bool loaded;
 public ProPage(){Title="PDF یار حرفه‌ای";FlowDirection=FlowDirection.RightToLeft;BackgroundColor=Color.FromArgb("#F3F9F8");
  var stack=new VerticalStackLayout{Padding=24,Spacing=18,Children={new Image{Source="brand.png",WidthRequest=96,HeightRequest=96},new Label{Text="PDF یار PRO",FontSize=30,FontAttributes=FontAttributes.Bold,TextColor=Color.FromArgb("#093F39"),HorizontalTextAlignment=TextAlignment.Center},new Label{Text="با خرید دائمی، ابزارهای حرفه‌ای فعال می‌شوند و فایل‌های جدید بدون نشان PDF یار ساخته می‌شوند.",TextColor=Color.FromArgb("#093F39"),FontSize=17,HorizontalTextAlignment=TextAlignment.Center},new Label{Text="✓ ذخیره و اشتراک PDF بدون واترمارک\n✓ ثبت نهایی امضا، قلم و ویرایش متن\n✓ کاهش حجم، ادغام و رمزگذاری\n✓ مدیریت صفحات\n✓ تبدیل عکس و اسکن به PDF\n✓ تغییر فونت، اندازه و رنگ متن\n✓ پرداخت فقط یک بار\n✓ بازیابی خرید با حساب بازار",TextColor=Color.FromArgb("#093F39"),FontSize=16},price,status,buy,restore,busy,new Label{Text="خرید، نشان ثبت‌شده در فایل‌های قدیمی را حذف نمی‌کند. فایل را از نسخه اصلی دوباره بسازید.",TextColor=Color.FromArgb("#55716C"),FontSize=13}}};
  Content=new ScrollView{Content=stack};buy.Clicked+=async(_,_)=>await Run(async()=>{if(await BazaarBilling.BuyAsync())await DisplayAlertAsync("خرید تأیید شد","خروجی‌های جدید بدون نشان ساخته می‌شوند.","باشه");else await DisplayAlertAsync("خرید تکمیل نشد","اگر پرداخت انجام شده، بازیابی خرید را امتحان کنید.","باشه");});
  restore.Clicked+=async(_,_)=>await Run(async()=>{var found=await BazaarBilling.RestoreAsync();await DisplayAlertAsync("بازیابی خرید",found?"نسخه حرفه‌ای فعال شد.":"خرید معتبری برای این حساب پیدا نشد.","باشه");});Refresh();
 }
 void Refresh(){status.Text=BazaarBilling.IsPro?"نسخه حرفه‌ای فعال است":BazaarBilling.Configured?"نسخه رایگان • پیش‌نمایش ویرایش، بدون ذخیره و اشتراک":"پرداخت بازار هنوز توسط توسعه‌دهنده تنظیم نشده است.";buy.IsEnabled=!running&&BazaarBilling.Configured&&!BazaarBilling.IsPro;restore.IsEnabled=!running&&BazaarBilling.Configured;busy.IsRunning=running;busy.IsVisible=running;}
 async Task Run(Func<Task> action){if(running)return;running=true;Refresh();try{await action();}catch(Exception e){await DisplayAlertAsync("پرداخت بازار",e.Message,"باشه");}finally{running=false;Refresh();}}
 protected override async void OnAppearing(){base.OnAppearing();Refresh();if(loaded||!BazaarBilling.Configured)return;loaded=true;await Run(async()=>{try{await BazaarBilling.RestoreAsync();}catch{/* Keep a previously verified receipt when store is offline. */}try{price.Text=await BazaarBilling.PriceAsync();}catch{price.Text="قیمت در صفحه پرداخت بازار";}});}
}
