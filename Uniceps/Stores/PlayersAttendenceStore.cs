using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Entityframework.Services;
using Uniceps.MessengerSystem;
using Uniceps.MessengerSystem.Events;

namespace Uniceps.Stores
{
    public class PlayersAttendenceStore
    {
        private static readonly TimeSpan ScanDebounce = TimeSpan.FromSeconds(2);

        private readonly PlayersAttendenceService _service;
        private readonly ILogger<PlayersAttendenceStore> _logger;
        private readonly System.Media.SoundPlayer? _successSoundPlayer;
        private readonly List<DailyPlayerReport> _dayLogs = new(); 
        private readonly Dictionary<int, DateTime> _lastScan = new();
        private DateTime _loadedDay = DateTime.Today;

        public event Action<DailyPlayerReport>? LoggedIn;
        public event Action<DailyPlayerReport>? LoggedOut;
        public event Action<DailyPlayerReport>? KeyChanged;
        public event Action? Loaded;

        public IEnumerable<DailyPlayerReport> PlayersAttendence => _dayLogs;

        public PlayersAttendenceStore(PlayersAttendenceService service, ILogger<PlayersAttendenceStore> logger)
        {
            _service = service;
            _logger = logger;
            _successSoundPlayer = InitSuccessSound();
            Messenger.Default.Register<UserFingerprintScannedMessage>(this, OnFingerprintScanned);
        }


        public async Task<AttendanceResult> ToggleAsync(AttendanceTarget target)
        {
            var result = await _service.ToggleAsync(target);
            OnUi(() => Upsert(result.Report, result.Action == AttendanceAction.LoggedIn ? LoggedIn : LoggedOut));
            return result;
        }

        private async void OnFingerprintScanned(UserFingerprintScannedMessage message)
        {
            try
            {
                var now = DateTime.UtcNow;
                lock (_lastScan)
                {
                    if (_lastScan.TryGetValue(message.PlayerId, out var last) && now - last < ScanDebounce)
                        return;                                   // مسحة مزدوجة
                    _lastScan[message.PlayerId] = now;
                }

                await ToggleAsync(AttendanceTarget.ByPlayer(message.PlayerId));
                PlaySuccessSound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "fingerprint toggle failed");
                Application.Current?.Dispatcher.BeginInvoke(() => MessageBox.Show(ex.Message));
            }
        }

        public async Task AssignKeyAsync(AttendanceTarget target, int keyNumber)
        {
            var updated = await _service.AssignKeyAsync(target, keyNumber);
            OnUi(() => Upsert(updated, KeyChanged));
        }

        public async Task ReturnKeyAsync(AttendanceTarget target)
        {
            var updated = await _service.ReturnKeyAsync(target);
            OnUi(() => Upsert(updated, KeyChanged));
        }

        public async Task CancelKeyAsync(AttendanceTarget target)
        {
            var updated = await _service.CancelKeyAsync(target);
            OnUi(() => Upsert(updated, KeyChanged));
        }

        // ───────────── قراءة ─────────────

        public Task<DailyPlayerReport?> GetOpenSessionAsync(AttendanceTarget target) => _service.GetOpenSessionAsync(target);
        public Task<IReadOnlyList<DailyPlayerReport>> GetDayAsync(DateTime day) => _service.GetDayAsync(day);
        public Task<IReadOnlyList<DailyPlayerReport>> GetPlayerHistoryAsync(int playerId) => _service.GetPlayerHistoryAsync(playerId);

        public async Task LoadDayAsync(DateTime day)
        {
            var logs = await _service.GetDayAsync(day);
            OnUi(() =>
            {
                _loadedDay = day.Date;
                _dayLogs.Clear();
                _dayLogs.AddRange(logs);
                Loaded?.Invoke();
            });
        }

        // ───────────── مساعدات ─────────────

        private void Upsert(DailyPlayerReport report, Action<DailyPlayerReport>? raise)
        {
            // إذا القائمة محمّلة ليوم تاني، ما نحشر فيها سجل اليوم
            if (report.Date.Date == _loadedDay)
            {
                int i = _dayLogs.FindIndex(x => x.Id == report.Id);
                if (i != -1) _dayLogs[i] = report; else _dayLogs.Add(report);
            }
            raise?.Invoke(report);
        }

        private static void OnUi(Action action)
        {
            var d = Application.Current?.Dispatcher;
            if (d == null || d.CheckAccess()) action(); else d.Invoke(action);
        }

        private System.Media.SoundPlayer? InitSuccessSound()
        {
            try
            {
                Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Uniceps.Resources.sounds.beep.wav");
                if (s == null) return null;
                var player = new System.Media.SoundPlayer(s);
                player.Load();
                return player;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "failed to load sound");
                return null;
            }
        }

        private void PlaySuccessSound()
        {
            try { _successSoundPlayer?.Play(); }
            catch (Exception ex) { _logger.LogError(ex, "failed to play sound"); }
        }
    }
}
