using PdfYar.Services;
using Microsoft.Maui.Graphics;
using ABitmap=Android.Graphics.Bitmap;
using AColor=Android.Graphics.Color;
namespace PdfYar.Pages;
public sealed class ReaderPage:ContentPage {
 string path; int page,count; bool busy; byte[]? preview; readonly Image image=new(){Aspect=Aspect.Fill};readonly GraphicsView ink=new(){InputTransparent=true};readonly ScrollView scroller=new(){Orientation=ScrollOrientation.Both};bool drawing; bool editing; bool placingText; PointF? placementPoint; PointF? selectionStart; PointF? lastTap; RectF? selection;readonly InkModel model=new();readonly Label indicator=new(){HorizontalTextAlignment=TextAlignment.Center};readonly Grid paper=new(){HorizontalOptions=LayoutOptions.Center};readonly string pref;
 FloatingTools? floatingTools; MainActivity? touchActivity;
 bool pdfGesture, pinching; double pinchDistance, pinchWidth;
 double baseWidth, baseHeight;
 Grid? mainLayout; InlineTextPanel? inlinePanel; byte[]? originalEdit; readonly Stack<string> undo=new(),redo=new();
 void ShowImage(byte[] bytes)=>image.Source=ImageSource.FromStream(()=>new MemoryStream(bytes));


 public ReaderPage(string path){this.path=path;pref="last_"+Convert.ToHexString(Fingerprint(path));count=PdfTools.Count(path);page=Math.Clamp(Preferences.Default.Get(pref,0),0,count-1);Title="مطالعه و ویرایش";ink.Drawable=model;ink.StartInteraction+=(_,e)=>{if(e.Touches.Length>0){if(placingText){placementPoint=NormalizeEdit(e.Touches[0]);return;}if(editing){selectionStart=NormalizeEdit(e.Touches[0]);lastTap=selectionStart;selection=null;model.Selection=null;}else model.Start(e.Touches[0],ink.Width,ink.Height);ink.Invalidate();}};ink.DragInteraction+=(_,e)=>{if(e.Touches.Length>0){if(placingText){placementPoint=NormalizeEdit(e.Touches[0]);return;}if(editing){if(selectionStart is PointF a){var b=NormalizeEdit(e.Touches[0]);selection=new RectF(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));model.Selection=selection;}}else model.Add(e.Touches[0],ink.Width,ink.Height);ink.Invalidate();}};ink.EndInteraction+=(_,_)=>{if(placingText){var point=placementPoint;EndPlacement();if(point is PointF chosen)inlinePanel?.PlaceAt(chosen);return;}model.End();if(editing&&selectionStart!=null){selectionStart=null;if(selection is RectF r&&r.Width>.008f&&r.Height>.001f)Dispatcher.Dispatch(async()=>await Run(EditSelected));else if(lastTap is PointF tap)Dispatcher.Dispatch(async()=>await Run(()=>EditAt(tap)));}};ink.CancelInteraction+=(_,_)=>{if(placingText){placementPoint=null;return;}model.End();selectionStart=null;selection=null;model.Selection=null;ink.Invalidate();};paper.Children.Add(image);paper.Children.Add(ink);paper.SizeChanged+=(_,_)=>ink.Invalidate();var actions=new Dictionary<string,Func<Task>>();
 void Button(string t,Func<Task> a)=>actions.Add(t,a);
 Button("قبلی",()=>Move(-1));Button("بعدی",()=>Move(1));Button("حالت مطالعه / اسکرول",()=>{SetDrawing(false);return Task.CompletedTask;});Button("امضا / قلم",()=>{model.Highlight=false;SetDrawing(true);return Task.CompletedTask;});Button("هایلایت",()=>{model.Highlight=true;SetDrawing(true);return Task.CompletedTask;});Button("پاک کردن قلم",()=>{model.Clear();ink.Invalidate();return Task.CompletedTask;});Button("متن / یادداشت",AddText);Button("ذخیره قلم",SaveInk);Button("اشتراک",()=>Files.Share(path));Button("بزرگ‌نمایی",()=>{ResizePaper(paper.WidthRequest*1.25);return Task.CompletedTask;});Button("کوچک‌نمایی",()=>{ResizePaper(paper.WidthRequest/1.25);return Task.CompletedTask;});Button("ویرایش یا حذف متن",BeginEdit);Button("بازگشت تغییر",()=>History(false));Button("تکرار تغییر",()=>History(true));Button("تنظیمات قلم و هایلایت",ConfigureInk);var main=new Grid{RowDefinitions={new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Star}}};
 main.Add(indicator,0,0);scroller.Content=paper;main.Add(scroller,0,1);ink.HandlerChanged+=(_,_)=>ApplyDrawingMode();
 var tools=new FloatingTools(actions,Run);floatingTools=tools;main.Add(tools,0,1);tools.ZIndex=10;
 mainLayout=main;main.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});Content=main;Loaded+=async(_,_)=>await Run(Load);}

 protected override void OnAppearing(){base.OnAppearing();touchActivity=Microsoft.Maui.ApplicationModel.Platform.CurrentActivity as MainActivity;if(touchActivity!=null)touchActivity.PdfTouch=HandlePdfTouch;}
 protected override bool OnBackButtonPressed(){if(inlinePanel!=null){CloseInline();return true;}return base.OnBackButtonPressed();}
 protected override void OnDisappearing(){if(touchActivity!=null)touchActivity.PdfTouch=null;touchActivity=null;pdfGesture=pinching=false;model.End();base.OnDisappearing();}
 void ResizePaper(double width){if(baseWidth<=0||baseHeight<=0)return;var w=Math.Clamp(width,baseWidth*.75,baseWidth*5);paper.WidthRequest=w;paper.HeightRequest=baseHeight*w/baseWidth;}
 static bool Hit(VisualElement element,float x,float y){if(element.Handler?.PlatformView is not Android.Views.View v)return false;var location=new int[2];v.GetLocationInWindow(location);return x>=location[0]&&x<location[0]+v.Width&&y>=location[1]&&y<location[1]+v.Height;}
 static double Distance(Android.Views.MotionEvent e){var dx=e.GetX(0)-e.GetX(1);var dy=e.GetY(0)-e.GetY(1);return Math.Sqrt(dx*dx+dy*dy);}
 bool HandlePdfTouch(Android.Views.MotionEvent e){
  var action=e.ActionMasked;
  if(action==Android.Views.MotionEventActions.Down){pinching=false;pdfGesture=Hit(scroller,e.GetX(),e.GetY())&&(floatingTools==null||!floatingTools.IsVisible||!Hit(floatingTools,e.GetX(),e.GetY()));return false;}
  if(!pdfGesture)return false;
  if(action==Android.Views.MotionEventActions.PointerDown&&e.PointerCount>=2){
   if(!pinching){pinching=true;pinchDistance=Math.Max(1,Distance(e));pinchWidth=paper.WidthRequest;if(placingText)placementPoint=null;if(drawing){model.AbortActive();selectionStart=null;selection=null;model.Selection=null;ink.Invalidate();if(ink.Handler?.PlatformView is Android.Views.View v)v.Parent?.RequestDisallowInterceptTouchEvent(false);}}
   return true;
  }
  if(pinching){
   if(action==Android.Views.MotionEventActions.Move&&e.PointerCount>=2&&pinchDistance>0&&pinchWidth>0){ResizePaper(pinchWidth*Distance(e)/pinchDistance);}
   if(action==Android.Views.MotionEventActions.PointerUp){pinchDistance=0;}
   if(action==Android.Views.MotionEventActions.Up||action==Android.Views.MotionEventActions.Cancel){pinching=false;pdfGesture=false;placementPoint=null;if(placingText)EndPlacement();}
   return true;
  }
  if(action==Android.Views.MotionEventActions.Up||action==Android.Views.MotionEventActions.Cancel)pdfGesture=false;
  return false;
 }
 void SetDrawing(bool enabled){editing=false;selectionStart=null;selection=null;model.Selection=null;ink.Invalidate();drawing=enabled;model.End();if(!enabled && ink.Handler?.PlatformView is Android.Views.View v)v.Parent?.RequestDisallowInterceptTouchEvent(false);ink.InputTransparent=!enabled;// Keep the scroll container and its current viewport intact when switching tools.
 // KeepTouch prevents parent interception during a drawing/selection gesture.
 ApplyDrawingMode();}
 void ApplyDrawingMode(){if(ink.Handler?.PlatformView is Android.Views.View v){v.Touch-=KeepTouch;if(drawing)v.Touch+=KeepTouch;}}
 void KeepTouch(object? sender,Android.Views.View.TouchEventArgs e){if(sender is Android.Views.View v && e.Event is not null){var action=e.Event.ActionMasked;if(action==Android.Views.MotionEventActions.Down || action==Android.Views.MotionEventActions.Move)v.Parent?.RequestDisallowInterceptTouchEvent(true);else if(action==Android.Views.MotionEventActions.Up || action==Android.Views.MotionEventActions.Cancel)v.Parent?.RequestDisallowInterceptTouchEvent(false);}e.Handled=false;}
 static byte[] Fingerprint(string path){using var s=File.OpenRead(path);return System.Security.Cryptography.SHA256.HashData(s);}
 async Task Run(Func<Task> a){if(busy||inlinePanel!=null)return;busy=true;try{await a();}catch(Exception e){await DisplayAlertAsync("خطا",e.Message,"باشه");}finally{busy=false;}}
 async Task Load(){preview=await Task.Run(()=>PdfTools.Preview(path,page));using var b=Android.Graphics.BitmapFactory.DecodeByteArray(preview,0,preview.Length)!;var width=Math.Max(240,Width>0?Width-20:320);baseWidth=width;baseHeight=width*b.Height/b.Width;ResizePaper(width);var data=preview;image.Source=ImageSource.FromStream(()=>new MemoryStream(data));indicator.Text=$"صفحه {page+1} از {count}";Preferences.Default.Set(pref,page);model.Clear();ink.Invalidate();}
 async Task Move(int d){if(page+d<0||page+d>=count)return;if(model.HasInk&&!await DisplayAlertAsync("تغییر صفحه","قلم ذخیره نشده حذف شود؟","بله","خیر"))return;page+=d;await Load();}
 (int,int) Dimensions(){using var b=Android.Graphics.BitmapFactory.DecodeByteArray(preview!,0,preview!.Length)!;return(b.Width,b.Height);}
 PointF NormalizeEdit(PointF p)=>new((float)Math.Clamp(p.X/Math.Max(1,ink.Width),0,1),(float)Math.Clamp(p.Y/Math.Max(1,ink.Height),0,1));
 async Task BeginEdit(){if(preview==null)return;if(model.HasInk)throw new InvalidOperationException("ابتدا قلم را ذخیره یا پاک کنید.");SetDrawing(true);editing=true;indicator.Text="برای ویرایش، روی کلمه بزنید یا محدوده را انتخاب کنید.";await Task.CompletedTask;}
 async Task EditAt(PointF point){var hit=await Task.Run(()=>PdfTools.WordAt(path,page,point.X,point.Y));if(hit is RectF r){selection=r;await EditSelected();}else indicator.Text="متنی در این نقطه پیدا نشد؛ برای انتخاب دستی کادر بکشید.";}
 async Task EditSelected(){if(selection is not RectF r||mainLayout==null)return;
  originalEdit=await Task.Run(()=>PdfTools.Preview(path,page,2600));var (pw,ph)=PdfTools.PageSize(path,page);
  PdfTools.SelectedFormat? format=null;try{format=await Task.Run(()=>PdfTools.ReadSelectedFormat(path,page,r.X,r.Y,r.Width,r.Height));}catch{/* manual entry */}
  if(format?.Bounds is RectF expanded)r=expanded;
  var original=originalEdit;SetDrawing(false);model.Selection=r;ink.Invalidate();
  var panel=new InlineTextPanel(original,pw,ph,r,format);AttachInline(panel);
 }
 void AttachInline(InlineTextPanel panel){inlinePanel=panel;mainLayout!.Add(panel,0,2);floatingTools!.IsVisible=false;
  panel.PreviewChanged+=(bytes,box)=>{ShowImage(bytes);model.Selection=box;ink.Invalidate();};
  panel.PositionRequested+=()=>{if(busy)return;if(placingText){EndPlacement();return;}var box=model.Selection;SetDrawing(true);model.Selection=box;ink.Invalidate();placingText=true;placementPoint=null;indicator.Text="روی محل جدید متن بزنید (گوشه بالا-چپ کادر).";};
  panel.Cancelled+=()=>CloseInline();
  panel.Accepted+=async bytes=>{if(busy)return;if(placingText)EndPlacement();busy=true;try{var previous=path;var next=await Task.Run(()=>PdfTools.SaveStyledPage(previous,page,bytes));undo.Push(previous);redo.Clear();path=next;preview=bytes;CloseInline();indicator.Text=$"صفحه {page+1} از {count} • تغییر ذخیره شد";}catch(Exception ex){await DisplayAlertAsync("خطا",ex.Message,"باشه");}finally{busy=false;}};
  panel.Refresh();
 }
 void EndPlacement(){placingText=false;placementPoint=null;drawing=false;ink.InputTransparent=true;if(ink.Handler?.PlatformView is Android.Views.View v)v.Parent?.RequestDisallowInterceptTouchEvent(false);ApplyDrawingMode();indicator.Text=$"صفحه {page+1} از {count} • ویرایش متن";}
 void CloseInline(){if(inlinePanel==null)return;EndPlacement();inlinePanel.Stop();mainLayout!.Children.Remove(inlinePanel);inlinePanel=null;originalEdit=null;floatingTools!.IsVisible=true;if(preview!=null)ShowImage(preview);SetDrawing(false);indicator.Text=$"صفحه {page+1} از {count}";}
 async Task History(bool forward){var from=forward?redo:undo;var to=forward?undo:redo;if(from.Count==0)return;var next=from.Peek();var bytes=await Task.Run(()=>PdfTools.Preview(next,page,2600));from.Pop();to.Push(path);path=next;preview=bytes;ShowImage(bytes);SetDrawing(false);indicator.Text=$"صفحه {page+1} از {count}";}
 async Task AddText(){if(preview==null||mainLayout==null)return;if(model.HasInk)throw new InvalidOperationException("ابتدا قلم را ذخیره یا پاک کنید.");originalEdit=await Task.Run(()=>PdfTools.Preview(path,page,2600));var (pw,ph)=PdfTools.PageSize(path,page);SetDrawing(false);var destination=new RectF(.1f,.2f,.65f,.06f);model.Selection=destination;ink.Invalidate();AttachInline(new InlineTextPanel(originalEdit,pw,ph,new RectF(0,0,0,0),null,destination));indicator.Text="متن جدید را وارد کنید و محل آن را روی PDF انتخاب کنید.";}
 async Task ConfigureInk(){
  var tool=new InkSettingsPage(model.PenColor,model.PenWidth,model.MarkerColor,model.MarkerWidth,model.Highlight);
  await Navigation.PushModalAsync(tool);var settings=await tool.Result;
  if(settings is null)return;
  model.PenColor=settings.PenColor;model.PenWidth=settings.PenWidth;model.MarkerColor=settings.MarkerColor;model.MarkerWidth=settings.MarkerWidth;
  model.Highlight=settings.Highlight;SetDrawing(true);floatingTools?.SelectMode(model.Highlight?"هایلایت":"امضا / قلم");
 }
 async Task SaveInk(){if(!model.HasInk||preview==null)return;var (w,h)=Dimensions();var png=model.Export(w,h);undo.Clear();redo.Clear();path=await Task.Run(()=>PdfTools.Overlay(path,page,png));await Load();await DisplayAlertAsync("ذخیره شد","نسخه جدید در خروجی‌ها قرار گرفت.","باشه");}
}
sealed class InkModel:IDrawable {
 readonly List<(List<PointF> points,Color color,float width)> strokes=new();
 bool active;
 public Color PenColor{get;set;}=Color.FromArgb("#0F2D78");
 public float PenWidth{get;set;}=2.5f;
 public Color MarkerColor{get;set;}=Color.FromArgb("#FFD200");
 public float MarkerWidth{get;set;}=12f;
 public RectF? Selection{get;set;} public bool Highlight{get;set;} public bool HasInk=>strokes.Count>0;
 public void Start(PointF p,double w,double h){if(w<=0||h<=0)return;strokes.Add((new(){Normalize(p,w,h)},Highlight?MarkerColor.WithAlpha(.35f):PenColor,(Highlight?MarkerWidth:PenWidth)/360f));active=true;}
 public void Add(PointF p,double w,double h){if(active&&w>0&&h>0)strokes[^1].points.Add(Normalize(p,w,h));}
 static PointF Normalize(PointF p,double w,double h)=>new((float)Math.Clamp(p.X/w,0,1),(float)Math.Clamp(p.Y/h,0,1));
 public void AbortActive(){if(active&&strokes.Count>0)strokes.RemoveAt(strokes.Count-1);active=false;}
 public void End()=>active=false; public void Clear(){strokes.Clear();active=false;Selection=null;}
 public void Draw(ICanvas canvas,RectF r){
  if(Selection is RectF q){canvas.FillColor=Colors.DodgerBlue.WithAlpha(.22f);canvas.FillRectangle(q.X*r.Width,q.Y*r.Height,q.Width*r.Width,q.Height*r.Height);canvas.StrokeColor=Colors.DodgerBlue;canvas.StrokeSize=2;canvas.DrawRectangle(q.X*r.Width,q.Y*r.Height,q.Width*r.Width,q.Height*r.Height);}
  foreach(var (pts,color,width) in strokes){canvas.StrokeColor=color;canvas.FillColor=color;canvas.StrokeSize=width*r.Width;canvas.StrokeLineCap=LineCap.Round;canvas.StrokeLineJoin=LineJoin.Round;
   if(pts.Count==1){canvas.FillCircle(pts[0].X*r.Width,pts[0].Y*r.Height,width*r.Width/2);continue;}
   var line=new PathF();line.MoveTo(pts[0].X*r.Width,pts[0].Y*r.Height);for(int i=1;i<pts.Count;i++)line.LineTo(pts[i].X*r.Width,pts[i].Y*r.Height);canvas.DrawPath(line);
  }
 }
 public byte[] Export(int w,int h){using var b=ABitmap.CreateBitmap(w,h,ABitmap.Config.Argb8888!)!;using var c=new Android.Graphics.Canvas(b);
  foreach(var (pts,color,width) in strokes){using var paint=new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias){Color=AColor.Argb((int)Math.Round(color.Alpha*255),(int)Math.Round(color.Red*255),(int)Math.Round(color.Green*255),(int)Math.Round(color.Blue*255)),StrokeWidth=width*w,StrokeCap=Android.Graphics.Paint.Cap.Round,StrokeJoin=Android.Graphics.Paint.Join.Round};
   if(pts.Count==1){c.DrawCircle(pts[0].X*w,pts[0].Y*h,width*w/2,paint);continue;}
   paint.SetStyle(Android.Graphics.Paint.Style.Stroke);using var line=new Android.Graphics.Path();line.MoveTo(pts[0].X*w,pts[0].Y*h);for(int i=1;i<pts.Count;i++)line.LineTo(pts[i].X*w,pts[i].Y*h);c.DrawPath(line,paint);
  }using var m=new MemoryStream();b.Compress(ABitmap.CompressFormat.Png!,100,m);return m.ToArray();
 }
}

// Floating overlay: only the toolbar itself intercepts touches, not the PDF around it.
sealed class FloatingTools : ContentView {
 readonly Border panel; readonly Grid buttons; readonly Label tip; readonly ToolIcon toggle;
 readonly VerticalStackLayout stack; readonly Dictionary<string,ToolIcon> icons=new();
 readonly Func<Func<Task>,Task> run; readonly Dictionary<string,Func<Task>> actions;
 bool collapsed; double x=8,y=8,startX,startY; int tipVersion;
 public FloatingTools(Dictionary<string,Func<Task>> actions,Func<Func<Task>,Task> run){
  this.actions=actions;this.run=run; FlowDirection=FlowDirection.LeftToRight;
  HorizontalOptions=LayoutOptions.Start;VerticalOptions=LayoutOptions.Start;
  var grip=new ToolIcon("grip","جابه‌جایی نوار ابزار");toggle=new ToolIcon("minus","جمع کردن نوار ابزار");
  toggle.Tapped=()=>{collapsed=!collapsed;buttons.IsVisible=!collapsed;toggle.Kind=collapsed?"plus":"minus";toggle.Hint=collapsed?"باز کردن نوار ابزار":"جمع کردن نوار ابزار";toggle.InvalidateIcon();HideTip();Dispatcher.Dispatch(Clamp);};
  var header=new HorizontalStackLayout{Spacing=2,Children={grip,toggle}};
  buttons=new Grid{ColumnSpacing=2,RowSpacing=2,ColumnDefinitions={new ColumnDefinition{Width=GridLength.Auto},new ColumnDefinition{Width=GridLength.Auto}}};
  var kinds=new[]{"left","right","hand","pen","highlight","eraser","text","save","share","zoomIn","zoomOut","editText","undo","redo","palette"};
  int i=0;foreach(var action in actions){var name=action.Key;var button=new ToolIcon(kinds[i],name);icons[name]=button;button.Tapped=async()=>{HideTip();await run(action.Value);if(name is "حالت مطالعه / اسکرول" or "امضا / قلم" or "هایلایت" or "ویرایش یا حذف متن"){foreach(var k in icons.Values)k.Selected=false;button.Selected=true;}};button.Held=()=>ShowTip(name);if(i%2==0)buttons.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});buttons.Add(button,i%2,i/2);i++;}
  toggle.Held=()=>ShowTip(toggle.Hint);grip.Held=()=>ShowTip(grip.Hint);
  tip=new Label{IsVisible=false,FontSize=11,TextColor=Colors.White,BackgroundColor=Color.FromArgb("#173D48"),Padding=new Thickness(4),HorizontalTextAlignment=TextAlignment.Center,FlowDirection=FlowDirection.RightToLeft,LineBreakMode=LineBreakMode.WordWrap,WidthRequest=86,InputTransparent=true};
  stack=new VerticalStackLayout{Spacing=2,Children={header,buttons,tip}};
  panel=new Border{Content=stack,Padding=4,BackgroundColor=Color.FromArgb("#F8FAFC"),Stroke=Color.FromArgb("#CBD5E1"),StrokeThickness=1,StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle{CornerRadius=new CornerRadius(12)}};Content=panel;
  icons["حالت مطالعه / اسکرول"].Selected=true;
  var pan=new PanGestureRecognizer();pan.PanUpdated+=(_,e)=>{switch(e.StatusType){case GestureStatus.Started:startX=x;startY=y;HideTip();break;case GestureStatus.Running:x=startX+e.TotalX;y=startY+e.TotalY;Clamp();break;case GestureStatus.Completed:case GestureStatus.Canceled:Clamp();break;}};grip.GestureRecognizers.Add(pan);
  Loaded+=(_,_)=>{if(Parent is VisualElement host)host.SizeChanged+=HostSizeChanged;Clamp();};Unloaded+=(_,_)=>{if(Parent is VisualElement host)host.SizeChanged-=HostSizeChanged;};SizeChanged+=(_,_)=>Clamp();TranslationX=x;TranslationY=y;
 }
 public void SelectMode(string name){foreach(var k in icons.Values)k.Selected=false;if(icons.TryGetValue(name,out var icon))icon.Selected=true;}
 void HostSizeChanged(object? s,EventArgs e)=>Clamp();
 void Clamp(){if(Parent is VisualElement host){x=Math.Clamp(x,0,Math.Max(0,host.Width-Width));var available=host is Grid g && g.RowDefinitions.Count>1?g.RowDefinitions[1].Height.IsStar?host.Height-(g.Children.OfType<Label>().FirstOrDefault()?.Height??0):host.Height:host.Height;y=Math.Clamp(y,0,Math.Max(0,available-Height));}TranslationX=x;TranslationY=y;}
 void HideTip(){tipVersion++;tip.IsVisible=false;}
 async void ShowTip(string value){var version=++tipVersion;tip.Text=value;tip.IsVisible=true;await Task.Delay(1800);if(version==tipVersion)HideTip();}
}
sealed class ToolIcon : ContentView {
 readonly GraphicsView graphic; readonly IconDrawing drawing; bool selected;
 public string Kind{get=>drawing.Kind;set=>drawing.Kind=value;}
 public string Hint{get;set;} public Action? Tapped,Held;
 public bool Selected{get=>selected;set{selected=value;BackgroundColor=value?Color.FromArgb("#C5E8DF"):Colors.Transparent;}}
 public ToolIcon(string kind,string hint){Hint=hint;WidthRequest=44;HeightRequest=44;drawing=new IconDrawing{Kind=kind};graphic=new GraphicsView{Drawable=drawing,InputTransparent=true};Content=graphic;SemanticProperties.SetDescription(this,hint);
 HandlerChanged+=(_,_)=>{if(Handler?.PlatformView is Android.Views.View v && kind!="grip"){v.Clickable=true;v.LongClickable=true;v.Click-=Click;v.LongClick-=LongClick;v.Click+=Click;v.LongClick+=LongClick;}};
 HandlerChanging+=(_,e)=>{if(e.OldHandler?.PlatformView is Android.Views.View v){v.Click-=Click;v.LongClick-=LongClick;}};
 }
 void Click(object? s,EventArgs e)=>Tapped?.Invoke();
 void LongClick(object? s,Android.Views.View.LongClickEventArgs e){e.Handled=true;Held?.Invoke();}
 public void InvalidateIcon(){SemanticProperties.SetDescription(this,Hint);graphic.Invalidate();}
}
sealed class IconDrawing:IDrawable {
 public string Kind="";
 public void Draw(ICanvas c,RectF r){c.SaveState();c.Translate((r.Width-24)/2,(r.Height-24)/2);c.StrokeColor=Color.FromArgb("#173D48");c.FillColor=Color.FromArgb("#173D48");c.StrokeSize=1.8f;c.StrokeLineCap=LineCap.Round;c.StrokeLineJoin=LineJoin.Round;
 void L(float x,float y,float a,float b)=>c.DrawLine(x,y,a,b);
 void P(params float[] v){for(int i=2;i<v.Length;i+=2)L(v[i-2],v[i-1],v[i],v[i+1]);}
 switch(Kind){
 case "palette":c.DrawCircle(12,12,9);c.FillCircle(8,8,1.5f);c.FillCircle(15,7,1.5f);c.FillCircle(6,14,1.5f);c.FillCircle(15,16,1.5f);break;
 case "grip":for(int i=0;i<3;i++){c.FillCircle(9,6+i*6,1.5f);c.FillCircle(15,6+i*6,1.5f);}break;
 case "minus":L(5,12,19,12);break;case "plus":L(5,12,19,12);L(12,5,12,19);break;
 case "left":P(15,5,8,12,15,19);break;case "right":P(9,5,16,12,9,19);break;
 case "hand":P(7,12,7,6,9,4,11,6,11,11,11,3,13,2,15,4,15,11,15,6,17,5,19,7,19,15,16,21,9,21,4,14,5,12,7,12);break;
 case "pen":P(4,20,6,14,17,3,21,7,10,18,4,20);L(14,6,18,10);break;
 case "highlight":P(4,15,15,4,20,9,9,20,4,15);L(4,20,2,22);L(4,22,20,22);break;
 case "eraser":P(3,14,13,4,21,12,12,21,10,21,3,14);L(8,9,16,17);L(12,21,22,21);break;
 case "editText":c.DrawRectangle(3,3,18,18);L(6,7,17,7);L(11,7,11,16);L(8,16,14,16);break;
 case "undo":P(9,5,3,11,9,17);P(3,11,15,11,20,15,20,20);break;case "redo":P(15,5,21,11,15,17);P(21,11,9,11,4,15,4,20);break;case "text":L(4,5,20,5);L(12,5,12,20);L(8,20,16,20);break;
 case "save":P(4,3,17,3,21,7,21,21,3,21,3,3,4,3);c.DrawRectangle(7,3,9,6);c.DrawRectangle(7,14,10,7);break;
 case "share":L(6,12,18,5);L(6,12,18,19);c.FillCircle(5,12,3);c.FillCircle(19,4,3);c.FillCircle(19,20,3);break;
 case "zoomIn":case "zoomOut":c.DrawCircle(10,10,7);L(15,15,21,21);L(6,10,14,10);if(Kind=="zoomIn")L(10,6,10,14);break;
 }c.RestoreState();}
}
