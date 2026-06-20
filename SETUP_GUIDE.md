# دليل الإعداد والنشر — ماسح البطاقة الشخصية
## OCR Card Scanner — Setup & Deployment Guide

---

## 1. المتطلبات الأساسية / Prerequisites

| الأداة | الإصدار الأدنى | رابط التحميل |
|--------|---------------|-------------|
| .NET SDK | 8.0+ | https://dotnet.microsoft.com/download |
| Visual Studio Code | أي إصدار | https://code.visualstudio.com |
| VS Code C# Extension (ms-dotnettools.csharp) | — | VS Code Marketplace |
| SQL Server (Express / Developer) | 2019+ | https://aka.ms/sql-server-downloads |
| SQL Server Management Studio (SSMS) | اختياري | https://aka.ms/ssms |

---

## 2. إنشاء المشروع من الصفر / Create the Project

افتح Terminal داخل VS Code (`Ctrl + \``) ثم نفّذ:

```bash
# 1. أنشئ مجلدًا جديدًا وادخل إليه
mkdir CardScannerApp
cd CardScannerApp

# 2. أنشئ مشروع Windows Forms
dotnet new winforms -n CardScannerApp

# 3. ادخل مجلد المشروع
cd CardScannerApp

# 4. ثبّت حزمة SQL Client
dotnet add package Microsoft.Data.SqlClient --version 5.2.1

# 5. ثبّت حزمة Tesseract OCR
dotnet add package Tesseract --version 5.2.0
```

---

## 3. نسخ ملفات الكود / Copy Source Files

بعد تشغيل `dotnet new winforms` احذف الملفات التلقائية واستبدلها:

```
CardScannerApp/
├── CardScannerApp.csproj   ← استبدل بالملف المُرفق
├── Program.cs              ← استبدل بالملف المُرفق
├── Form1.cs                ← استبدل بالملف المُرفق
└── tessdata/               ← أنشئ هذا المجلد يدويًا (شرح أدناه)
    └── ara.traineddata
```

---

## 4. تحميل ملف اللغة العربية لـ Tesseract / Arabic Language Pack

```bash
# أنشئ مجلد tessdata داخل المشروع
mkdir tessdata

# حمّل ملف اللغة العربية من GitHub الرسمي
# الرابط المباشر:
# https://github.com/tesseract-ocr/tessdata/raw/main/ara.traineddata
# انسخ الملف إلى مجلد tessdata/
```

أو باستخدام PowerShell:
```powershell
Invoke-WebRequest `
  -Uri "https://github.com/tesseract-ocr/tessdata/raw/main/ara.traineddata" `
  -OutFile "tessdata\ara.traineddata"
```

---

## 5. بناء المشروع وتشغيله / Build & Run

```bash
# بناء المشروع
dotnet build

# تشغيل مباشر
dotnet run
```

---

## 6. النشر كملف .exe مستقل / Publish as Standalone .exe

هذا الأمر ينتج ملفًا واحدًا يعمل بدون تثبيت .NET:

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

مكان الملف الناتج:
```
bin\Release\net8.0-windows\win-x64\publish\CardScannerApp.exe
```

> **مهم:** انسخ مجلد `tessdata/` بجانب ملف `.exe` عند نقله إلى جهاز آخر.

---

## 7. هيكل مجلد التسليم النهائي / Final Delivery Folder

```
📁 CardScannerApp_Release\
├── 📄 CardScannerApp.exe        ← الملف التنفيذي
└── 📁 tessdata\
    └── 📄 ara.traineddata       ← ملف اللغة العربية (لازم)
```

---

## 8. إعداد قاعدة البيانات / Database Setup

قاعدة البيانات تُنشأ تلقائيًا عند أول تشغيل. لكن يمكن إنشاؤها يدويًا عبر SSMS:

```sql
-- أنشئ قاعدة البيانات
CREATE DATABASE CardScannerDB;
GO

USE CardScannerDB;
GO

-- أنشئ الجدول
CREATE TABLE Cards (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    NationalId  NVARCHAR(14)  NOT NULL,
    FullName    NVARCHAR(200) NOT NULL,
    CardAddress NVARCHAR(500),
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETDATE()
);
GO

-- (اختياري) أضف فهرس على الرقم القومي
CREATE UNIQUE INDEX IX_Cards_NationalId ON Cards(NationalId);
GO
```

---

## 9. استكشاف الأخطاء / Troubleshooting

| المشكلة | الحل |
|---------|------|
| `DirectoryNotFoundException: tessdata` | تأكد أن مجلد `tessdata` موجود بجانب `.exe` |
| `Could not load file or assembly 'Tesseract'` | شغّل `dotnet restore` ثم أعد البناء |
| خطأ SQL Server | تأكد أن SQL Server يعمل: `services.msc` |
| `Login failed for user` | فعّل Windows Authentication في SQL Server |
| الرقم القومي لا يُقرأ | جرّب تحسين جودة الصورة (تباين أعلى، دقة ≥ 300dpi) |

---

## 10. أوامر مفيدة / Useful Commands

```bash
# عرض الحزم المثبتة
dotnet list package

# تحديث جميع الحزم
dotnet add package Microsoft.Data.SqlClient
dotnet add package Tesseract

# تنظيف مخرجات البناء
dotnet clean

# فحص إصدار .NET
dotnet --version
```

---

*تم الإنشاء بواسطة Claude · Anthropic*
