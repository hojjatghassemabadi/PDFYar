namespace PdfYar.Pages;
public sealed class ColorPalettePage : ContentPage {
 readonly TaskCompletionSource<string?> result=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public Task<string?> Result=>result.Task;
 readonly Slider red,green,blue; readonly Entry hex; readonly Border sample; readonly Label error; readonly Button apply; bool syncing,closing;
 public ColorPalettePage(string initial,string heading="انتخاب رنگ متن"){
  Title="پالت رنگ";BackgroundColor=Color.FromArgb("#F1F7F6");FlowDirection=FlowDirection.RightToLeft;
  var ink=Color.FromArgb("#202B2B");var accent=Color.FromArgb("#007E70");var c=Color.FromArgb(initial);
  Slider Channel(float v,Color color)=>new(){Minimum=0,Maximum=255,Value=Math.Round(v*255),MinimumTrackColor=color,ThumbColor=color,MaximumTrackColor=Color.FromArgb("#CFDDDA")};
  red=Channel(c.Red,Colors.Red);green=Channel(c.Green,Colors.Green);blue=Channel(c.Blue,Colors.Blue);
  hex=new Entry{Text=initial,TextColor=ink,BackgroundColor=Colors.White,FlowDirection=FlowDirection.LeftToRight,MaxLength=7};
  sample=new Border{HeightRequest=90,BackgroundColor=c,Stroke=Colors.Gray,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=12}};
  error=new Label{TextColor=Colors.DarkRed};apply=new Button{Text="انتخاب رنگ",BackgroundColor=accent,TextColor=Colors.White};var cancel=new Button{Text="انصراف",TextColor=accent,BackgroundColor=Colors.Transparent};
  var grid=new Grid{ColumnSpacing=6,RowSpacing=6};for(int i=0;i<6;i++)grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Star});for(int i=0;i<5;i++)grid.RowDefinitions.Add(new RowDefinition{Height=44});
  string[] colors={"#000000","#FFFFFF","#374151","#9CA3AF","#E5E7EB","#78350F","#EF4444","#F97316","#F59E0B","#EAB308","#84CC16","#22C55E","#10B981","#14B8A6","#06B6D4","#0EA5E9","#2563EB","#4338CA","#6366F1","#8B5CF6","#A855F7","#D946EF","#EC4899","#F43F5E","#FECACA","#FED7AA","#FEF3C7","#BBF7D0","#BFDBFE","#E9D5FF"};
  for(int i=0;i<colors.Length;i++){var h=colors[i];var swatch=new Button{BackgroundColor=Color.FromArgb(h),CornerRadius=8,BorderWidth=1,BorderColor=Color.FromArgb("#B8C9C6"),Padding=0};SemanticProperties.SetDescription(swatch,h);swatch.Clicked+=(_,_)=>hex.Text=h;grid.Add(swatch,i%6,i/6);}
  Label L(string text)=>new(){Text=text,TextColor=ink};
  Content=new ScrollView{Content=new VerticalStackLayout{Padding=18,Spacing=10,Children={new Label{Text=heading,FontSize=24,TextColor=ink,FontAttributes=FontAttributes.Bold},sample,grid,L("قرمز (R)"),red,L("سبز (G)"),green,L("آبی (B)"),blue,L("کد رنگ HEX"),hex,error,apply,cancel}}};
  foreach(var slider in new[]{red,green,blue})slider.ValueChanged+=(_,_)=>{if(syncing)return;hex.Text=$"#{(int)Math.Round(red.Value):X2}{(int)Math.Round(green.Value):X2}{(int)Math.Round(blue.Value):X2}";};
  hex.TextChanged+=(_,_)=>{var h=hex.Text??"";if(!System.Text.RegularExpressions.Regex.IsMatch(h,"^#[0-9a-fA-F]{6}$")){error.Text="کد رنگ باید مانند #007E70 باشد.";apply.IsEnabled=false;return;}var value=Color.FromArgb(h);syncing=true;red.Value=Math.Round(value.Red*255);green.Value=Math.Round(value.Green*255);blue.Value=Math.Round(value.Blue*255);syncing=false;sample.BackgroundColor=value;error.Text="";apply.IsEnabled=true;};
  apply.Clicked+=async(_,_)=>await Close(hex.Text?.ToUpperInvariant());cancel.Clicked+=async(_,_)=>await Close(null);
 }
 async Task Close(string? color){if(closing)return;closing=true;try{await Navigation.PopModalAsync();result.TrySetResult(color);}catch(Exception e){result.TrySetException(e);}}
 protected override bool OnBackButtonPressed(){_=Close(null);return true;}
}
