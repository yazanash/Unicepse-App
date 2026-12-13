using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.SystemServices;

namespace Uniceps.DataExporter
{
    public class DataExportStore
    {
        private readonly DataExportManager _exportManager;
        private readonly ImportManager _importManager;
        public DataExportStore(DataExportManager exportManager, ImportManager importManager)
        {
            _exportManager = exportManager;
            _importManager = importManager;
        }

        public event Action<(int Percent, string Message)>? ProgressChanged;
        public event Action<string>? StatusChanged;
        public event Action<bool, string>? ExportFinished;
        public event Action<bool, string>? ImportFinished;
        public async Task StartExportAsync()
        {
            try
            {
                string folderPath = SettingsManager.Current.BackupPath;

                if (string.IsNullOrWhiteSpace(folderPath))
                {
                    ExportFinished?.Invoke(false, "مسار التصدير غير محدد. يرجى ضبطه من إعدادات النظام.");
                    return;
                }

                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                string fileName = $"Uniceps_Backup_{DateTime.Now:yyyyMMdd_HHmm}.unxpro";
                string fullPath = Path.Combine(folderPath, fileName);

                // 4. إعداد الـ Progress
                var progress = new Progress<(int Percent, string Message)>(p =>
                {
                    ProgressChanged?.Invoke(p);
                    UpdateStatusTextForImport(p.Percent, p.Message);
                });

                StatusChanged?.Invoke("بدء تجهيز البيانات...");

                // 5. استدعاء المانجر لتنفيذ العملية
                bool success = await _exportManager.RunExportProcess(fullPath, progress);

                if (success)
                {
                    SettingsManager.Current.LastBackupDate = DateTime.Now;
                    SettingsManager.Save(); 

                    ExportFinished?.Invoke(true, "تمت عملية النسخ الاحتياطي بنجاح.");
                }
                else
                {
                    ExportFinished?.Invoke(false, "فشلت العملية. يرجى التأكد من عدم وجود ملفات مفتوحة أو قيود وصول.");
                }
            }
            catch (Exception ex)
            {
                ExportFinished?.Invoke(false, $"خطأ غير متوقع: {ex.Message}");
            }
        }
        public async Task StartImportAsync(string filePath)
        {
            try
            {
                StatusChanged?.Invoke("جاري فك ضغط الحزمة والتحقق من الملفات...");

                var progress = new Progress<(int Percent, string Message)>(p =>
                {
                    ProgressChanged?.Invoke(p);
                    UpdateStatusTextForImport(p.Percent,p.Message);
                });


                bool result = await _importManager.RunImportProcess(filePath, progress);

                if (result)
                    ImportFinished?.Invoke(true, "تم استرجاع البيانات بنجاح!");
                else
                    ImportFinished?.Invoke(false, "فشلت عملية الاسترجاع، تأكد من سلامة الملف.");
            }
            catch (Exception ex)
            {
                ImportFinished?.Invoke(false, $"خطأ غير متوقع: {ex.Message}");
            }
        }
        private void UpdateStatusTextForImport(int Percent, string Message)
        {
             StatusChanged?.Invoke(Message);
        }
      
    }
}
