using Microsoft.Maui.Graphics;
namespace PdfYar.Pages;
internal sealed record InkSettings(Color PenColor,float PenWidth,Color MarkerColor,float MarkerWidth,bool Highlight);
internal sealed class InkSettingsPage:ContentPage {
 readonly TaskCompletionSource<InkSettings?> result=new(TaskCreationOptions.RunContinuationsAsynchronously);
 public Task<InkSettings?> Result=>result.Task;
 Color pen,marker;float penWidth,markerWidth;bool highlight,updating,closing;
 readonly Slider width;readonly Label value;readonly Button colorButton;readonly GraphicsView sample;readonly InkSample drawable=new();
 static readonly Color Ink=Color.FromArgb("#202B2B"),Accent=Color.FromArgb("#007E70");
 public InkSettingsPage(Color pen,float penWidth,Color marker,float markerWidth,bool highlight){
  this.pen=pen;this.marker=marker;this.penWidth=penWidth;this.markerWidth=markerWidth;this.highlight=highlight;
  Title="تنظیمات قلم";BackgroundColor=Color.FromArgb("#F1F7F6");FlowDirection=FlowDirection.RightToLeft;
  var mode=new Picker{Title="نوع ابزار",TextColor=Ink,TitleColor=Ink,BackgroundColor=Colors.White,ItemsSource=new[]{"امضا / قلم","هایلایت"},SelectedIndex=highlight?1:0};
  width=new Slider{Minimum=.5,Maximum=40,MinimumTrackColor=Accent,ThumbColor=Accent,MaximumTrackColor=Colors.LightGray};
  value=new Label{TextColor=Ink};colorButton=new Button{Text="انتخاب رنگ از پالت",TextColor=Colors.White,BackgroundColor=Accent};
  sample=new GraphicsView{Drawable=drawable,HeightRequest=115,BackgroundColor=Colors.White,InputTransparent=true};
  var apply=new Button{Text="تأیید و شروع نوشتن",BackgroundColor=Accent,TextColor=Colors.White};var cancel=new Button{Text="انصراف",TextColor=Accent,BackgroundColor=Colors.Transparent};
  Content=new ScrollView{Content=new VerticalStackLayout{Padding=20,Spacing=14,Children={new Label{Text="تنظیم رنگ و ضخامت قلم",FontSize=23,FontAttributes=FontAttributes.Bold,TextColor=Ink},mode,new Label{Text="پیش‌نمایش قلم",TextColor=Ink},sample,colorButton,value,width,apply,cancel}}};
  mode.SelectedIndexChanged+=(_,_)=>{highlight=mode.SelectedIndex==1;Refresh();};
  width.ValueChanged+=(_,_)=>{if(updating)return;if(this.highlight)this.markerWidth=(float)width.Value;else this.penWidth=(float)width.Value;Refresh();};
  colorButton.Clicked+=async(_,_)=>{colorButton.IsEnabled=false;try{var current=this.highlight?this.marker:this.pen;var hex=$"#{(int)Math.Round(current.Red*255):X2}{(int)Math.Round(current.Green*255):X2}{(int)Math.Round(current.Blue*255):X2}";var palette=new ColorPalettePage(hex,"انتخاب رنگ قلم");await Navigation.PushModalAsync(palette);var chosen=await palette.Result;if(chosen!=null){if(this.highlight)this.marker=Color.FromArgb(chosen);else this.pen=Color.FromArgb(chosen);Refresh();}}finally{colorButton.IsEnabled=true;}};
  apply.Clicked+=async(_,_)=>await Close(new InkSettings(this.pen,this.penWidth,this.marker,this.markerWidth,this.highlight));cancel.Clicked+=async(_,_)=>await Close(null);Refresh();
 }
 void Refresh(){updating=true;var c=highlight?marker:pen;var w=highlight?markerWidth:penWidth;width.Value=w;value.Text=$"ضخامت قلم: {w:0.0}";colorButton.BackgroundColor=c;colorButton.TextColor=c.Red*.299+c.Green*.587+c.Blue*.114>.55?Colors.Black:Colors.White;drawable.Color=highlight?c.WithAlpha(.35f):c;drawable.Width=w;sample.Invalidate();updating=false;}
 async Task Close(InkSettings? settings){if(closing)return;closing=true;try{await Navigation.PopModalAsync();result.TrySetResult(settings);}catch(Exception e){result.TrySetException(e);}}
 protected override bool OnBackButtonPressed(){_=Close(null);return true;}
 sealed class InkSample:IDrawable{public Color Color=Colors.DarkBlue;public float Width=2.5f;public void Draw(ICanvas c,RectF r){c.StrokeColor=Color;c.StrokeSize=Width*r.Width/360f;c.StrokeLineCap=LineCap.Round;c.StrokeLineJoin=LineJoin.Round;var p=new PathF();p.MoveTo(r.Width*.12f,r.Height*.65f);p.CurveTo(r.Width*.32f,r.Height*.05f,r.Width*.42f,r.Height*.95f,r.Width*.55f,r.Height*.45f);p.CurveTo(r.Width*.67f,r.Height*.05f,r.Width*.77f,r.Height*.8f,r.Width*.88f,r.Height*.35f);c.DrawPath(p);}}
}
