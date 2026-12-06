using PdfYar.Services;
using Microsoft.Maui.Graphics;
namespace PdfYar.Pages;
// Inline controls; all coordinates are normalized to the PDF page, not the viewport.
sealed class InlineTextPanel : ContentView {
 readonly byte[] original; readonly int pw,ph; readonly RectF source; RectF target;
 readonly Editor text; readonly Picker font; readonly Entry size; readonly Switch bold,italic; readonly Button apply,colorButton; readonly Label status;
 readonly Button upgrade; readonly PdfTools.SelectedFormat? initial; string color; int revision; bool stopped; byte[]? rendered;
 public event Action<byte[],RectF>? PreviewChanged; public event Action<byte[]>? Accepted; public event Action? Cancelled; public event Action? PositionRequested;
 static readonly Color Ink=Color.FromArgb("#203833"), Accent=Color.FromArgb("#007E70");
 public InlineTextPanel(byte[] original,int pw,int ph,RectF source,PdfTools.SelectedFormat? initial,RectF? destination=null){
  this.original=original;this.pw=pw;this.ph=ph;this.source=source;target=destination??source;this.initial=initial;var style=initial?.Style??new PdfTools.TextStyle("sans-serif",12,"#202124");color=style.Color;
  BackgroundColor=Color.FromArgb("#F1F7F6");FlowDirection=FlowDirection.RightToLeft;
  text=new Editor{Text=initial?.Text??"",Placeholder="متن جدید",TextColor=Ink,PlaceholderColor=Ink,BackgroundColor=Colors.White,HeightRequest=62,FontSize=16};
  font=new Picker{ItemsSource=new[]{"بدون سریف","سریف","تک‌عرض"},SelectedIndex=style.Family=="serif"?1:style.Family=="monospace"?2:0,TextColor=Ink,BackgroundColor=Colors.White};
  size=new Entry{Text=style.Size.ToString(System.Globalization.CultureInfo.InvariantCulture),Keyboard=Keyboard.Numeric,WidthRequest=65,TextColor=Ink,BackgroundColor=Colors.White};
  bold=new Switch{IsToggled=style.Bold,OnColor=Accent};italic=new Switch{IsToggled=style.Italic,OnColor=Accent};
  colorButton=Make("رنگ",async()=>{var palette=new ColorPalettePage(color);await Navigation.PushModalAsync(palette);var value=await palette.Result;if(value!=null&&!stopped){color=value;UpdateColor();Refresh();}});UpdateColor();
  apply=Make("اعمال موقت تغییرات",()=>{if(rendered!=null){apply.IsEnabled=false;Accepted?.Invoke(rendered);}return Task.CompletedTask;});apply.BackgroundColor=Accent;apply.TextColor=Colors.White;apply.IsEnabled=false;
  status=new Label{TextColor=Ink,FontSize=11};
  var styles=new Grid{ColumnDefinitions={new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Auto},new ColumnDefinition{Width=GridLength.Auto}}};styles.Add(font,0,0);styles.Add(size,1,0);styles.Add(colorButton,2,0);
  var toggles=new HorizontalStackLayout{Spacing=4,Children={new Label{Text="ضخیم",TextColor=Ink,VerticalOptions=LayoutOptions.Center},bold,new Label{Text="مورب",TextColor=Ink,VerticalOptions=LayoutOptions.Center},italic,Make("حذف",()=>{text.Text="";return Task.CompletedTask;})}};
  var position=Make("انتخاب محل متن روی PDF",()=>{text.Unfocus();size.Unfocus();PositionRequested?.Invoke();return Task.CompletedTask;});position.BackgroundColor=Accent;position.TextColor=Colors.White;
  var movement=new HorizontalStackLayout{Spacing=2};foreach(var v in new[]{("←",-2,0), ("→",2,0),("↑",0,-2),("↓",0,2)})movement.Children.Add(Make(v.Item1,()=>{Move((float)v.Item2/pw,(float)v.Item3/ph);return Task.CompletedTask;}));movement.Children.Add(Make("عرض +",()=>{target=new RectF(target.X,target.Y,Math.Min(1-target.X,target.Width+8f/pw),target.Height);Refresh();return Task.CompletedTask;}));
  var footer=new Grid{ColumnDefinitions={new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Star}}};footer.Add(apply,0,0);footer.Add(Make("انصراف",()=>{Cancelled?.Invoke();return Task.CompletedTask;}),1,0);
  upgrade=Make("🔒 ذخیره و اشتراک فقط در نسخه PRO",async()=>await Navigation.PushAsync(new ProPage()));
  var controls=new VerticalStackLayout{Spacing=3,Children={position,text,upgrade,styles,toggles,new ScrollView{Orientation=ScrollOrientation.Horizontal,Content=movement},status}};
  Content=new VerticalStackLayout{Padding=new Thickness(8,4),Spacing=2,Children={new ScrollView{MaximumHeightRequest=220,Content=controls},footer}};
  RefreshAccess();text.TextChanged+=(_,_)=>Refresh();font.SelectedIndexChanged+=(_,_)=>Refresh();size.TextChanged+=(_,_)=>Refresh();bold.Toggled+=(_,_)=>Refresh();italic.Toggled+=(_,_)=>Refresh();
 }
 public void RefreshAccess(){bool pro=BazaarBilling.IsPro;font.IsEnabled=true;size.IsEnabled=true;bold.IsEnabled=true;italic.IsEnabled=true;colorButton.IsEnabled=true;upgrade.IsVisible=!pro;}
 Button Make(string label,Func<Task> action){var b=new Button{Text=label,FontSize=12,Padding=new Thickness(8,3),MinimumHeightRequest=36,TextColor=Accent,BackgroundColor=Colors.White};b.Clicked+=async(_,_)=>await action();return b;}
 void UpdateColor(){var c=Color.FromArgb(color);colorButton.BackgroundColor=c;colorButton.TextColor=c.Red*.299+c.Green*.587+c.Blue*.114>.55?Colors.Black:Colors.White;}
 void Move(float dx,float dy){target=new RectF(Math.Clamp(target.X+dx,0,Math.Max(0,1-target.Width)),Math.Clamp(target.Y+dy,0,Math.Max(0,1-target.Height)),target.Width,target.Height);Refresh();}
 public void PlaceAt(PointF point){if(stopped)return;target=new RectF(Math.Clamp(point.X,0f,Math.Max(0f,1f-target.Width)),Math.Clamp(point.Y,0f,Math.Max(0f,1f-target.Height)),target.Width,target.Height);Refresh();}
 public void Stop(){stopped=true;revision++;}
 public async void Refresh(){if(stopped)return;int current=++revision;apply.IsEnabled=false;rendered=null;var raw=(size.Text??"").Replace('٫','.').Replace(',','.');raw=string.Concat(raw.Select(c=>c>='۰'&&c<='۹'?(char)('0'+c-'۰'):c>='٠'&&c<='٩'?(char)('0'+c-'٠'):c));if(!float.TryParse(raw,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var n)||!float.IsFinite(n)||n<1||n>300){status.Text="اندازه فونت: ۱ تا ۳۰۰";return;}
  var replacement=text.Text??"";var style=new PdfTools.TextStyle(new[]{"sans-serif","serif","monospace"}[Math.Clamp(font.SelectedIndex,0,2)],n,color,bold.IsToggled,italic.IsToggled);var d=target;status.Text="";
  await Task.Delay(180);if(stopped||current!=revision)return;
  try{
   var result=await Task.Run(()=>{
    if(initial!=null&&replacement==initial.Text&&style==initial.Style&&d==source)return (original,d);
    var box=d;
    try{return (PdfTools.StyledPreview(original,pw,source.X,source.Y,source.Width,source.Height,replacement,style,box),box);}
    catch(PdfTools.TextHeightException e){
     // Grow the destination only; never expand the original erase region or shrink the font.
     if(e.RequiredHeightNormalized>1f)throw;
     float h=Math.Min(1f,Math.Max(box.Height,e.RequiredHeightNormalized+2f/Math.Max(1,ph)));
     // Preserve the top edge when possible; near the bottom, grow upwards instead.
     float y=Math.Clamp(box.Y,0f,Math.Max(0f,1f-h));
     box=new RectF(box.X,y,box.Width,h);
     return (PdfTools.StyledPreview(original,pw,source.X,source.Y,source.Width,source.Height,replacement,style,box),box);
    }
   });
   if(stopped||current!=revision)return;
   rendered=result.Item1;target=result.Item2;PreviewChanged?.Invoke(rendered,target);
   apply.IsEnabled=source.Width<=0? !string.IsNullOrWhiteSpace(replacement):initial==null||replacement!=initial.Text||style!=initial.Style||target!=source;
   status.Text=target.Height>d.Height+0.00001f?"ارتفاع کادر خودکار افزایش یافت؛ متن‌های مجاور را بررسی کنید.":"پیش‌نمایش روی سند • خروجی صفحه تصویری است";
  }catch(Exception ex){if(!stopped&&current==revision)status.Text=ex is PdfTools.TextHeightException?"متن در ارتفاع کل صفحه جا نمی‌شود؛ عرض کادر را افزایش دهید یا اندازه فونت را کم کنید.":ex.Message;}
 }
}
