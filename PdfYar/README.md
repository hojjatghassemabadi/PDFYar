# PDF یار — نسخه اولیه 0.1.0

پروژه مستقل C# / .NET MAUI برای Android، رابط فارسی، پردازش محلی و بدون حساب کاربری. این سورس یک MVP آزمایش‌نشده است، نه APK آماده انتشار.

## راه‌اندازی
1. نصب .NET 10 SDK و ابزار Android SDK/JDK مطابق مستندات MAUI.
2. `dotnet workload install maui-android`
3. `dotnet restore PdfYar.csproj`
4. `dotnet build PdfYar.csproj -f net10.0-android -c Debug`
5. پروژه را در Visual Studio دارای workload MAUI یا VS Code با افزونه MAUI باز کنید و روی شبیه‌ساز یا گوشی اجرا کنید.
6. پس از تست، برای AAB: `dotnet publish PdfYar.csproj -f net10.0-android -c Release -p:AndroidPackageFormats=aab` . امضای انتشار و کلید اختصاصی را جدا تنظیم کنید؛ کلید را وارد Git نکنید.

## امکانات دارای پیاده‌سازی اولیه در سورس
- انتخاب PDF، نمایش صفحه‌ای، بزرگ‌نمایی، یادآوری صفحه آخر با هش محتوا.
- ادغام فایل‌ها، حذف و استخراج صفحات از طریق نگه داشتن صفحات مورد نظر، ترتیب مجدد.
- عکس به PDF، گرفتن عکس با دوربین (تک عکس، بدون تشخیص خودکار گوشه‌ها).
- فشرده‌سازی تصویری با سه تنظیم؛ متن قابل جستجو، فرم‌ها و لینک‌ها از بین می‌روند و اگر خروجی بزرگ‌تر شود حذف می‌شود.
- قلم آزاد برای امضا و هایلایت، اضافه کردن یادداشت/متن به شکل تصویر شفاف روی صفحه. امضا گرافیکی است نه امضای دیجیتال گواهی‌دار. متن اصلی ویرایش نمی‌شود. صفحات چرخیده/دارای CropBox نیاز به آزمون و اصلاح نگاشت دارند.
- رمزگذاری فایل خروجی، استخراج متن از PDF دارای متن، خروجی TXT و DOCX متن ساده (بدون حفظ چیدمان، جدول یا تصاویر؛ ترتیب حروف فارسی به کیفیت PDF بستگی دارد).
- فهرست فایل‌های خروجی و اشتراک‌گذاری اندروید. اصل فایل تغییر نمی‌کند. فایل‌های موقت در cache قرار می‌گیرند؛ پاکسازی خودکار دوره‌ای هنوز اضافه نشده است.

## امکانات باقی‌مانده قبل از فروش
- OCR فارسی (Tesseract و fas.traineddata)، ویرایش واقعی متن اصلی PDF، تبدیل Word با حفظ چیدمان، تشخیص گوشه و اصلاح پرسپکتیو اسکن، مهر اختصاصی، جستجوی متن و یادداشت استاندارد PDF.
- خرید درون‌برنامه‌ای واقعی برای Google Play و کافه‌بازار، بازیابی خرید، اعتبارسنجی رسید، محدودیت امکانات رایگان. در نسخه فعلی همه ابزارهای پیاده‌سازی‌شده آزادند و هیچ خریدی شبیه‌سازی نشده است.
- تغییر ApplicationId از com.example.pdfyar به شناسه اختصاصی، نسخه‌بندی، امضای دیجیتال انتشار، سیاست حریم خصوصی و فرم Data Safety، بررسی شرایط فروشگاه‌ها.
- بررسی مجوز و آسیب‌پذیری همه وابستگی‌ها: PDFsharp 6.2.4 و PdfPig 0.1.11. نسخه MAUI از workload گرفته می‌شود. قبل از انتشار نسخه‌های پشتیبانی‌شده را تثبیت کنید.

## آزمون پذیرش دستی (انجام نشده)
- PDF ساده، اسکن‌شده، فارسی، چرخیده، بزرگ، خراب، رمزدار (نمایش رمزدار در این MVP پشتیبانی نمی‌شود).
- لغو انتخاب فایل، مجوز دوربین، چرخش گوشی، بازگشت از صفحه، فشار حافظه و فایل حجیم.
- مقایسه تعداد و ترتیب صفحات در ادغام و مدیریت صفحات؛ بازکردن خروجی با Acrobat و PDF Viewer دیگر.
- بررسی حفظ فایل اصلی، محل متن و قلم، جهت فارسی، شفافیت، رمزگذاری و بازکردن خروجی با رمز.
- مقایسه حجم و کیفیت فشرده‌سازی؛ بررسی فایل Word در Microsoft Word.
- اشتراک‌گذاری خروجی و حذف آن، نصب Release روی دستگاه واقعی.

## منابع
- https://learn.microsoft.com/dotnet/maui/
- https://www.nuget.org/packages/PDFsharp/6.2.4
- https://www.nuget.org/packages/PdfPig/0.1.11
- https://docs.pdfsharp.net/PDFsharp/Topics/PDF-Features/Encryption.html

وضعیت بررسی: فایل‌های پروژه تولید شده‌اند، اما محیط تولید فاقد dotnet و workload اندروید است. restore/build/run و تست عملکرد انجام نشده‌اند؛ ممکن است برای تطبیق API یا SDK اصلاح لازم باشد.


### تغییر رابط مطالعه
تمام ابزارهای صفحه مطالعه در منوی بالای صفحه (☰ منو) قرار دارند. شماره صفحه و سند در بدنه باقی می‌مانند. این تغییر روی دستگاه تست نشده است.

### زوم دو انگشتی
با دو انگشت روی خود سند زوم کنید (۰٫۷۵ تا ۵ برابر). نوار ابزار ثابت می‌ماند. حرکت دو انگشتی در حالت قلم نیز از رسم جدا می‌شود. زوم فعلاً حول نقطه لمس قفل نمی‌شود. تغییرات در ReaderPage.cs و MainActivity.cs هستند. کامپایل و تست دستگاه انجام نشده است.

## Modern UI update
- Home: RTL cards, icon grid, actual file history, navigation shortcuts; existing PDF actions retained.
- Native Android splash uses centered logo; a short MAUI splash then shows full artwork (aspect-fit to avoid cropping).
- StoreAssets/bazaar-icon-512.png: 512×512 listing artwork; verify current Bazaar upload requirements before publication.
- Recent files refer to local cache copies and can disappear if Android clears cache. Settings clears history, not files.
- No build/device test was possible in the authoring environment. No new NuGet dependencies.
