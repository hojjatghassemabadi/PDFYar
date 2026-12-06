using Android.App;
using Android.Content.PM;
namespace PdfYar;
[Activity(Theme="@style/Maui.SplashTheme", MainLauncher=true, ConfigurationChanges=ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity {
 internal Func<Android.Views.MotionEvent,bool>? PdfTouch {get;set;}
 bool consumingPinch;
 protected override void OnActivityResult(int requestCode,Result resultCode,Android.Content.Intent? data){base.OnActivityResult(requestCode,resultCode,data);Services.BazaarBilling.ActivityResult(requestCode,resultCode,data); }
 public override bool DispatchTouchEvent(Android.Views.MotionEvent? ev){
  if(ev==null)return base.DispatchTouchEvent(ev);
  var action=ev.ActionMasked;
  if(action==Android.Views.MotionEventActions.Down)consumingPinch=false;
  var handled=PdfTouch?.Invoke(ev)==true;
  if(handled&&!consumingPinch){
   // Cancel the existing single-finger gesture before owning the pinch stream.
   using var cancel=Android.Views.MotionEvent.Obtain(ev)!;
   cancel.Action=Android.Views.MotionEventActions.Cancel;
   base.DispatchTouchEvent(cancel);
   consumingPinch=true;
  }
  if(consumingPinch){if(action==Android.Views.MotionEventActions.Up||action==Android.Views.MotionEventActions.Cancel)consumingPinch=false;return true;}
  return base.DispatchTouchEvent(ev);
 }
}
