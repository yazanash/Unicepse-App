using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Core.Models.Employee;
using Uniceps.Core.Models.Expenses;
using Uniceps.Core.Models.Metric;
using Uniceps.Core.Models.Player;
using Uniceps.Core.Models.RoutineModels;
using Uniceps.Core.Models.Sport;
using Uniceps.DataExporter.FileContainers;
using Uniceps.DataExporter.Mappers;
using Uniceps.Entityframework.DataExportProvider;
using Uniceps.FileSystem;
using Uniceps.FileSystem.Helpers;
using Uniceps.FileSystem.Models;

namespace Uniceps.DataExporter
{
    public class ImportManager
    {
        private readonly IImportDataProvider _importDataProvider;

        public ImportManager(IImportDataProvider importDataProvider)
        {
            _importDataProvider = importDataProvider;
        }
        public async Task<bool> RunImportProcess(string zipFilePath, IProgress<(int Percent, string Message)>? progress = null)
        {
            return await Task.Run(async () =>
            {
                string tempPath = Path.Combine(Path.GetTempPath(), "Uniceps_Import_" + Guid.NewGuid().ToString("N"));

                try
                {
                    progress?.Report((5, "جار فك ضغط الملفات"));
                    ZipFile.ExtractToDirectory(zipFilePath, tempPath);
                    progress?.Report((10, "جار قراءة الملفات"));

                    string configFilePath = Path.Combine(tempPath, "config.unx");
                    var config = JsonHelper.Read<ExportConfig>(configFilePath);
                    if (config == null) throw new Exception("ملف التوصيف config.unx مفقود!");

                    foreach (var fileEntry in config.ExportedFiles)
                    {
                        string expectedFilePath = Path.Combine(tempPath, fileEntry.FileName);
                        if (!File.Exists(expectedFilePath))
                        {
                            throw new Exception($"الملف المذكور في التوصيف مفقود: {fileEntry.FileName}");
                        }
                    }

                    var actualFiles = Directory.GetFiles(tempPath, "*.unx");
                    if (actualFiles.Length != config.ExportedFiles.Count + 1)
                    {
                        throw new Exception("تنبيه: تم العثور على ملفات إضافية غير معروفة داخل الحزمة!");
                    }

                    ReferancesFileContainer refFileContainer = new();
                    PlayerFileContainer playerFileContainer = new();
                    PlayerReferancesFileContainer playerReferancesFileContainer = new();
                    AccountantFileContainer accountantFileContainer = new();
                    RoutinesFileContainer routinesFileContainer = new();

                    if (config.ExportedFiles.Any(x => x.FileName == "references.unx"))
                    {
                        var refFile = FileManager.Read(Path.Combine(tempPath, "references.unx"));
                        if (refFile?.Data != null)
                            refFileContainer = JsonConvert.DeserializeObject<ReferancesFileContainer>(refFile.Data.ToString()!) ?? new();
                    }
                    if (config.ExportedFiles.Any(x => x.FileName == "players.unx"))
                    {
                        var playerFile = FileManager.Read(Path.Combine(tempPath, "players.unx"));
                        if (playerFile?.Data != null)
                            playerFileContainer = JsonConvert.DeserializeObject<PlayerFileContainer>(playerFile.Data.ToString()!) ?? new();
                    }
                    if (config.ExportedFiles.Any(x => x.FileName == "routines.unx"))
                    {
                        var routineFile = FileManager.Read(Path.Combine(tempPath, "routines.unx"));
                        if (routineFile?.Data != null)
                            routinesFileContainer = JsonConvert.DeserializeObject<RoutinesFileContainer>(routineFile.Data.ToString()!) ?? new();
                    }
                    if (config.ExportedFiles.Any(x => x.FileName == "player_referances.unx"))
                    {
                        var detailsFile = FileManager.Read(Path.Combine(tempPath, "player_referances.unx"));
                        if (detailsFile?.Data != null)
                            playerReferancesFileContainer = JsonConvert.DeserializeObject<PlayerReferancesFileContainer>(detailsFile.Data.ToString()!) ?? new();
                    }
                    if (config.ExportedFiles.Any(x => x.FileName == "accounting.unx"))
                    {
                        var accFile = FileManager.Read(Path.Combine(tempPath, "accounting.unx"));
                        if (accFile?.Data != null)
                            accountantFileContainer = JsonConvert.DeserializeObject<AccountantFileContainer>(accFile.Data.ToString()!) ?? new();
                    }

                    progress?.Report((40, "جار بدء عملية الاسترجاع"));

                    progress?.Report((45, "بدء استرجاع الرياضات والمدربين"));
                    await SyncReferences(refFileContainer, progress);
                    progress?.Report((60, " بدء باسترجاع اللاعبين"));
                    await SyncPlayers(playerFileContainer, progress);
                    progress?.Report((80, " بدء باسترجاع تفاصيل اللاعبين"));

                    await SyncPlayerDetails(playerReferancesFileContainer, progress);
                    progress?.Report((85, " بدء باسترجاع القيود المالية"));
                    await SyncAccounting(accountantFileContainer, progress);
                    progress?.Report((90, " بدء باسترجاع البرامج الرياضية "));

                    await SyncRoutines(routinesFileContainer, progress);
                    progress?.Report((100, "تم الاسترجاع بنجاح"));

                    return true;
                }
                catch (Exception ex)
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        MessageBox.Show($"فشل الاستيراد: {ex.Message}");
                    });
                    return false;
                }
                finally
                {
                    if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
                }
            });
        }
        public async Task SyncReferences(ReferancesFileContainer referancesFileContainer, IProgress<(int Percent, string Message)>? progress = null)
        {
            List<Sport> sports = referancesFileContainer.SportDtos.Select(x => SportMapper.FromDto(x)).ToList();
            List<Employee> employees = referancesFileContainer.EmployeeDtos.Select(x => EmployeeMapper.FromDto(x)).ToList();
            await _importDataProvider.SyncReferences(sports, employees, progress);
        }
        public async Task SyncRoutines(RoutinesFileContainer routinesFileContainer, IProgress<(int Percent, string Message)>? progress = null)
        {
          
            List<RoutineModel> routines = routinesFileContainer.RoutineDtos.Select(x => RoutineFileMapper.FromDto(x)).ToList();
            await _importDataProvider.SyncRoutines(routines, progress);
        }
        public async Task SyncPlayers(PlayerFileContainer playerFileContainer, IProgress<(int Percent, string Message)>? progress = null)
        {
            List<Player> players = playerFileContainer.PlayerDtos.Select(x => PlayerMapper.FromDto(x)).ToList();
            await _importDataProvider.SyncPlayers(players, progress);
        }
        public async Task SyncPlayerDetails(PlayerReferancesFileContainer playerReferancesFileContainer, IProgress<(int Percent, string Message)>? progress = null)
        {
            List<Metric> metrics = playerReferancesFileContainer.MetricDtos.Select(x => MetricMapper.FromDto(x)).ToList();
            List<DailyPlayerReport> dailyPlayerReports = playerReferancesFileContainer.AttendancesDtos.Select(x => AttendanceMapper.FromDto(x)).ToList();
            await _importDataProvider.SyncPlayerDetails(metrics, dailyPlayerReports, progress);
        }
        public async Task SyncAccounting(AccountantFileContainer accountantFileContainer, IProgress<(int Percent, string Message)>? progress = null)
        {
            List<Credit> credits = accountantFileContainer.CreditDtos.Select(x => CreditMapper.FromDto(x)).ToList();
            List<Expenses> expenses = accountantFileContainer.ExpenseDtos.Select(x => ExpensesMapper.FromDto(x)).ToList();
            await _importDataProvider.SyncAccounting(credits, expenses, progress);
        }

    }
}
