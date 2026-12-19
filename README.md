# JsonElasticSearch

A lightweight ASP.NET Core (.NET 10) web application that allows users to upload JSON files, preview their structure, select display fields, import data into Elasticsearch, and perform instant fuzzy searches with Persian text normalization.

یک اپلیکیشن وب سبک با ASP.NET Core (.NET 10) که به کاربران امکان آپلود فایل‌های JSON، پیش‌نمایش ساختار، انتخاب فیلدهای نمایشی، وارد کردن داده‌ها به Elasticsearch و انجام جستجوی آنی و غلط‌گیر (Fuzzy) با پشتیبانی از نرمال‌سازی متون فارسی را می‌دهد.

## Features / ویژگی‌ها

*   **آپلود فایل JSON:** پشتیبانی از فرمت‌های آرایه ریشه یا شیء حاوی آرایه `data`.
*   **پیش‌نمایش ساختار:** شناسایی خودکار فیلدها (حتی فیلدهای تو در تو) قبل از وارد کردن.
*   **وارد کردن بهینه (Streaming Import):** استفاده از پردازش جریانی برای مدیریت فایل‌های بسیار بزرگ بدون مصرف بیش از حد حافظه.
*   **جستجوی هوشمند و غلط‌گیر (Fuzzy Search):** جستجوی سریع و تایپ‌-تحمل (Typo-tolerant) با استفاده از قابلیت‌های Elasticsearch.
*   **نرمال‌سازی فارسی:** اصلاح خودکار کاراکترهای عربی و فاصله‌ها برای بهبود کیفیت جستجو.
*   **رابط کاربری مدرن:** طراحی تاریک (Dark Mode)، راست‌چین (RTL) و واکنش‌گرا (Responsive) با Bootstrap 5.

## پیش‌نیازها

1.  **.NET 10 SDK**
2.  **Elasticsearch** (نسخه 8.x به بالا)

## نصب و راه‌اندازی

### ۱. راه‌اندازی Elasticsearch

مطمئن شوید Elasticsearch در حال اجرا است. اگر از Docker استفاده می‌کنید:

```bash
docker run -d --name elasticsearch -p 9200:9200 -e "discovery.type=single-node" -e "xpack.security.enabled=false" docker.elastic.co/elasticsearch/elasticsearch:8.11.0
```

### ۲. تنظیمات

فایل `appsettings.json` را باز کنید و آدرس Elasticsearch خود را تنظیم کنید:

```json
"Elasticsearch": {
  "Url": "http://localhost:9200",
  "Username": "",
  "Password": ""
}
```

### ۳. اجرای پروژه

در پوشه اصلی پروژه، دستور زیر را اجرا کنید:

```bash
dotnet run
```

پس از اجرا، اپلیکیشن در `http://localhost:5000` (یا پورت مشخص شده در ترمینال) در دسترس خواهد بود.

## راهنمای استفاده

1.  **آپلود:** فایل `.json` خود را انتخاب کرده و روی "پیش‌نمایش ساختار" کلیک کنید.
2.  **انتخاب فیلد:** فیلدهایی که می‌خواهید در نتایج جستجو نمایش داده شوند را انتخاب کنید.
3.  **وارد کردن:** روی "شروع وارد کردن" کلیک کنید. پس از اتمام، بخش جستجو فعال می‌شود.
4.  **جستجو:** در کادر جستجو تایپ کنید. نتایج به صورت آنی و با پشتیبانی از غلط‌گیری نمایش داده می‌شوند.

## محدودیت‌ها

*   با هر بار ری‌استارت شدن برنامه، ایندکس فعال از حافظه پاک می‌شود (فقط نام ایندکس در حافظه نگه داشته می‌شود).
*   جستجوی غلط‌گیر (Fuzzy) برای عبارات بسیار کوتاه (کمتر از ۳ کاراکتر) غیرفعال است تا دقت کاهش نیابد.

## ساختار پروژه

*   `Controllers/`: مدیریت APIها.
*   `Services/`: منطق اصلی (Elasticsearch، وارد کردن JSON، نرمال‌سازی).
*   `Models/`: مدل‌های داده‌ای.
*   `wwwroot/`: فایل‌های فرانت‌اند (HTML, CSS, JS).

## License / مجوز
MIT
