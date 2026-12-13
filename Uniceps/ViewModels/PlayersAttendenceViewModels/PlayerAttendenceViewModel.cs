using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.navigation.Extensions;
using Uniceps.Stores;

namespace Uniceps.ViewModels.PlayersAttendenceViewModels
{
    public class PlayerAttendenceViewModel : ListingViewModelBase,IQueryAttributable
    {
        private readonly ObservableCollection<PlayerAttendenceListItemViewModel> _playerAttendenceListItemViewModels = new();
        private readonly PlayersAttendenceStore _playersAttendenceStore;

        public IEnumerable<PlayerAttendenceListItemViewModel> PlayerAttendence => _playerAttendenceListItemViewModels;
        public int PlayerId;
        public ICommand LoadDailyReport { get; }

        public PlayerAttendenceViewModel(PlayersAttendenceStore playersAttendenceStore)
        {
            _playersAttendenceStore = playersAttendenceStore;
            LoadDailyReport = new AsyncRelayCommand(LoadAsync);

            _playersAttendenceStore.LoggedIn += OnLogChanged;
            _playersAttendenceStore.LoggedOut += OnLogChanged;
            _playersAttendenceStore.KeyChanged += OnLogChanged;
        }

        private async Task LoadAsync()
        {
            if (PlayerId <= 0) return;

            int requested = PlayerId;
            var logs = await _playersAttendenceStore.GetPlayerHistoryAsync(requested);
            if (requested != PlayerId) return;       

            _playerAttendenceListItemViewModels.Clear();
            foreach (var log in logs.OrderByDescending(x => x.Date).ThenByDescending(x => x.loginTime))
                AddDailyPlayerLog(log);
        }

        private void OnLogChanged(DailyPlayerReport report)
        {
            if (report.PlayerId != PlayerId) return;

            var existing = _playerAttendenceListItemViewModels.FirstOrDefault(x => x.dailyPlayerReport?.Id == report.Id);
            if (existing != null)
            {
                existing.Update(report);
                return;
            }

            var item = new PlayerAttendenceListItemViewModel(report);
            _playerAttendenceListItemViewModels.Insert(0, item);
            RenumberList();
        }

        private void AddDailyPlayerLog(DailyPlayerReport report)
        {
            var item = new PlayerAttendenceListItemViewModel(report);
            _playerAttendenceListItemViewModels.Add(item);
            item.IdSort = _playerAttendenceListItemViewModels.Count;
        }

        private void RenumberList()
        {
            int n = 1;
            foreach (var item in _playerAttendenceListItemViewModels)
                item.IdSort = n++;
        }

        public override void Dispose()
        {
            _playersAttendenceStore.LoggedIn -= OnLogChanged;
            _playersAttendenceStore.LoggedOut -= OnLogChanged;
            _playersAttendenceStore.KeyChanged -= OnLogChanged;
            base.Dispose();
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue<int>("PlayerId", out var playerId))
            {
                PlayerId = playerId;
                LoadDailyReport.Execute(null);
            }
        }
    }
}
