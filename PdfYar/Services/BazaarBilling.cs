using Android.App;
using Android.Content;
using Android.OS;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.ApplicationModel;
namespace PdfYar.Services;

// Experimental legacy billing v3 bridge, selected at build time. Test each store before release.
public static class BazaarBilling {
 public const string ProductId="pdfyar_pro_lifetime";
 public const string BazaarPublicKey = "MIHNMA0GCSqGSIb3DQEBAQUAA4G7ADCBtwKBrwCnmaQiE5rhBW6wL7gSHf0NA8ed65vyv+MiWLDl75UpGsXmi0r8phWkCgx58ggj3IW3nPyyORTqvq52zlGMeYDIbY4oRqSUu2rPg5Vmicy88okBDRYNZkGJqNkDZR0CRjIse2VgJdib/1XQP5lqJNddn7DjZtc1It+amh1r3yKbqa7Eyyd8QB4TyPd47iy6p0qWPtltWIPdZ6s/PLJQCY4GZ1hqfGWcaYW8F3lsau0CAwEAAQ=="; // Paste the app's public RSA key from Pishkhan (Base64 SPKI).

 public const string MyketPublicKey= "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQCoTxRy39avUAMkKX20mpRJgMzFvz1e4ReDue9eR0mSUXvPL4J/3ZzwBjuZJoN3JZatnPjIvpjoAYZNqyLik73NgZrRY9yB5nFKVizceNi9yKQ6oJSI/m501ZA7AbV0VsCP6oFv4FkNC23x5wJLzlb4LAr3yVxDjRhGPsJFicIO8QIDAQAB"; // Base64 RSA public key from Myket.
#if STORE_MYKET
 public const string PublicKey=MyketPublicKey;
 public const string StoreName="مایکت";
 const string Store="ir.mservices.market", Action="ir.mservices.market.InAppBillingService.BIND", ReceiptKey="myket_receipt_v1";
#else
 public const string PublicKey=BazaarPublicKey;
 public const string StoreName="کافه‌بازار";
 const string Store="com.farsitel.bazaar", Action="ir.cafebazaar.pardakht.InAppBillingService.BIND", ReceiptKey="bazaar_receipt_v1";
#endif
 const int RequestCode=4931;
 static readonly SemaphoreSlim Gate=new(1,1);
 static TaskCompletionSource<bool>? pending;
 static string Package => Android.App.Application.Context.PackageName!;
 public static bool Configured => !string.IsNullOrWhiteSpace(PublicKey);
 public sealed record Receipt(string Data,string Signature);
 static bool Valid(Receipt? receipt){
  if(receipt==null||!Configured)return false;
  try {using var rsa=RSA.Create();rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey),out _);
   if(!rsa.VerifyData(Encoding.UTF8.GetBytes(receipt.Data),Convert.FromBase64String(receipt.Signature),HashAlgorithmName.SHA1,RSASignaturePadding.Pkcs1))return false;
   using var json=JsonDocument.Parse(receipt.Data);var p=json.RootElement;
   return p.GetProperty("productId").GetString()==ProductId&&p.GetProperty("packageName").GetString()==Package&&p.GetProperty("purchaseState").GetInt32()==0&&!string.IsNullOrWhiteSpace(p.GetProperty("purchaseToken").GetString());
  }catch{return false;}
 }
 public static bool IsPro {get{try{return Valid(JsonSerializer.Deserialize<Receipt>(Preferences.Default.Get(ReceiptKey,"null")));}catch{return false;}}}
 static void StoreReceipt(Receipt? r){if(Valid(r))Preferences.Default.Set(ReceiptKey,JsonSerializer.Serialize(r));else Preferences.Default.Remove(ReceiptKey);}
 static void RequireConfiguration(){if(!Configured)throw new InvalidOperationException($"کلید عمومی پرداخت {StoreName} هنوز در برنامه تنظیم نشده است.");}
 sealed class Connection:Java.Lang.Object,IServiceConnection {
  internal readonly TaskCompletionSource<IBinder> Ready=new(TaskCreationOptions.RunContinuationsAsynchronously);
  public void OnServiceConnected(ComponentName? name,IBinder? service){if(service!=null)Ready.TrySetResult(service);else Ready.TrySetException(new InvalidOperationException("سرویس پرداخت در دسترس نیست."));}
  public void OnServiceDisconnected(ComponentName? name)=>Ready.TrySetException(new InvalidOperationException($"اتصال {StoreName} قطع شد."));
 }
 static async Task<T> WithService<T>(Func<IBinder,T> call){
  RequireConfiguration();var ctx=Android.App.Application.Context;using var connection=new Connection();using var intent=new Intent(Action);intent.SetPackage(Store);
  if(!ctx.BindService(intent,connection,Bind.AutoCreate))throw new InvalidOperationException($"{StoreName} نصب نیست یا سرویس پرداخت در دسترس نیست.");
  try{var binder=await connection.Ready.Task.WaitAsync(TimeSpan.FromSeconds(15));return await Task.Run(()=>call(binder));}finally{ctx.UnbindService(connection);}
 }
 static Bundle Rpc(IBinder binder,int code,System.Action<Parcel> write){
  using var data=Parcel.Obtain()!;using var reply=Parcel.Obtain()!;
  data.WriteInterfaceToken(binder.InterfaceDescriptor!);data.WriteInt(3);data.WriteString(Package);write(data);
  if(!binder.Transact(code,data,reply,(TransactionFlags)0))throw new InvalidOperationException($"نسخه سرویس پرداخت {StoreName} سازگار نیست.");
  reply.ReadException();if(reply.ReadInt()==0)throw new InvalidOperationException($"پاسخ {StoreName} خالی است.");
  return reply.ReadBundle() ?? throw new InvalidOperationException($"پاسخ {StoreName} نامعتبر است.");
 }
 static int Code(Bundle b)=>b.GetInt("RESPONSE_CODE",0);
 static void Check(Bundle b){if(Code(b)!=0)throw new InvalidOperationException($"خطای سرویس {StoreName} ({Code(b)})");}
 static Receipt? Query(IBinder binder){string? next=null;var seen=new HashSet<string>();do{
  using var b=Rpc(binder,4,p=>{p.WriteString("inapp");p.WriteString(next);});Check(b);
  var rows=b.GetStringArrayList("INAPP_PURCHASE_DATA_LIST");var sigs=b.GetStringArrayList("INAPP_DATA_SIGNATURE_LIST");
  if(rows==null||sigs==null||rows.Count!=sigs.Count)throw new InvalidOperationException("پاسخ بازیابی خرید نامعتبر است.");
  for(int i=0;i<rows.Count;i++){var receipt=new Receipt(rows[i],sigs[i]);if(Valid(receipt))return receipt;}
  next=b.GetString("INAPP_CONTINUATION_TOKEN");if(!string.IsNullOrEmpty(next)&&!seen.Add(next))throw new InvalidOperationException("پاسخ تکراری فروشگاه.");
 }while(!string.IsNullOrEmpty(next));return null;}
 public static async Task<bool> RestoreAsync(){await Gate.WaitAsync();try{var r=await WithService(Query);StoreReceipt(r);return IsPro;}finally{Gate.Release();}}
 public static async Task<string> PriceAsync(){return await WithService(binder=>{using var request=new Bundle();request.PutStringArrayList("ITEM_ID_LIST",new List<string>{ProductId});using var result=Rpc(binder,2,p=>{p.WriteString("inapp");p.WriteInt(1);request.WriteToParcel(p,(ParcelableWriteFlags)0);});Check(result);foreach(var row in result.GetStringArrayList("DETAILS_LIST")??new List<string>()){using var j=JsonDocument.Parse(row);if(j.RootElement.GetProperty("productId").GetString()==ProductId)return j.RootElement.GetProperty("price").GetString()??"";}throw new InvalidOperationException($"محصول در {StoreName} یافت نشد.");});}
 public static async Task<bool> BuyAsync(){await Gate.WaitAsync();try{
  var old=await WithService(Query);if(Valid(old)){StoreReceipt(old);return true;}
  var payload=Guid.NewGuid().ToString("N");
  using var result=await WithService(b=>Rpc(b,3,p=>{p.WriteString(ProductId);p.WriteString("inapp");p.WriteString(payload);}));
  if(Code(result)==7){StoreReceipt(await WithService(Query));return IsPro;}Check(result);
  var purchase=result.GetParcelable("BUY_INTENT") as PendingIntent??throw new InvalidOperationException($"درگاه خرید {StoreName} در دسترس نیست.");
  var task=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);pending=task;
  await MainThread.InvokeOnMainThreadAsync(()=>{var activity=Platform.CurrentActivity??throw new InvalidOperationException("صفحه فعال نیست.");activity.StartIntentSenderForResult(purchase.IntentSender,RequestCode,null,0,0,0);});
  var success=await task.Task.WaitAsync(TimeSpan.FromMinutes(10));if(!success)return false;
  StoreReceipt(await WithService(Query));return IsPro;
 }finally{pending=null;Gate.Release();}}
 public static void ActivityResult(int requestCode,Android.App.Result resultCode,Intent? data){if(requestCode!=RequestCode)return;pending?.TrySetResult(resultCode==Android.App.Result.Ok&&data!=null&&data.GetIntExtra("RESPONSE_CODE",0)==0);}
}
