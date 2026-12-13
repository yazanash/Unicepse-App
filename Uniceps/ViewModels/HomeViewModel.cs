using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.Commands.PlayerAttendenceCommands;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.navigation.DialogService;
using Uniceps.Stores;
using Uniceps.ViewModels.PlayersAttendenceViewModels;
using Uniceps.ViewModels.PlayersViewModels;
using Uniceps.ViewModels.SubscriptionViewModel;
using Uniceps.Views.PlayersAttendenceViews;
using Uniceps.Views.PlayerViews;

namespace Uniceps.ViewModels
{
    public class HomeViewModel : ListingViewModelBase
    {
        private readonly ObservableCollection<PlayerAttendenceListItemViewModel> _playerAttendenceListItemViewModels = new();
        private readonly List<DailyPlayerReport> _logs = new();
        private readonly PlayersAttendenceStore _playersAttendenceStore;
        private readonly AccountStore _accountStore;
        private readonly IDialogService _dialogService;
        private DailyPlayerReport? _selectedReport;

        public IEnumerable<PlayerAttendenceListItemViewModel> PlayerAttendence => _playerAttendenceListItemViewModels;
        public ICommand LoadDailyReport { get; }
        public SearchBoxViewModel SearchBox { get; set; }

        public HomeViewModel(PlayersAttendenceStore playersAttendenceStore, AccountStore accountStore, IDialogService dialogService)
        {
            _playersAttendenceStore = playersAttendenceStore;
            _accountStore = accountStore;
            _dialogService = dialogService;
            SearchBox = new SearchBoxViewModel();

            _playersAttendenceStore.LoggedIn += OnLogChanged;
            _playersAttendenceStore.LoggedOut += OnLogChanged;
            _playersAttendenceStore.KeyChanged += OnLogChanged;

            HasPermission = _accountStore.CurrentAccount == null
                || _accountStore.CurrentAccount.Role == Core.Common.Roles.Admin
                || _accountStore.CurrentAccount.Role == Core.Common.Roles.Supervisor;

            LoadDailyReport = new AsyncRelayCommand(LoadDayAsync);
            LoadDailyReport.Execute(null);
        }

        private bool _hasPermission = false;
        public bool HasPermission
        {
            get => _hasPermission;
            set { _hasPermission = value; OnPropertyChanged(nameof(HasPermission)); }
        }

        public override void Dispose()
        {
            _playersAttendenceStore.LoggedIn -= OnLogChanged;
            _playersAttendenceStore.LoggedOut -= OnLogChanged;
            _playersAttendenceStore.KeyChanged -= OnLogChanged;
            base.Dispose();
        }

        public PlayerAttendenceListItemViewModel? SelectedDailyPlayerReport
        {
            get => _selectedReport == null
                ? null
                : PlayerAttendence.FirstOrDefault(y => y.dailyPlayerReport?.Id == _selectedReport.Id);
            set
            {
                _selectedReport = value?.dailyPlayerReport;
                OnPropertyChanged(nameof(SelectedDailyPlayerReport));
            }
        }

        private DateTime _selectedDate = DateTime.Now;
        public DateTime SelectedDate
        {
            get => _selectedDate;
            set
            {
                _selectedDate = value;
                OnPropertyChanged(nameof(SelectedDate));
                LoadDailyReport.Execute(null);
            }
        }

        private async Task LoadDayAsync()
        {
            var day = SelectedDate.Date;
            var logs = await _playersAttendenceStore.GetDayAsync(day);
            if (day != SelectedDate.Date) return;
            _logs.Clear();
            _logs.AddRange(logs);
            RebuildList();
        }

        private void OnLogChanged(DailyPlayerReport r)
        {
            if (r.Date.Date != SelectedDate.Date) return;
            int i = _logs.FindIndex(x => x.Id == r.Id);
            if (i != -1) _logs[i] = r; else _logs.Add(r);
            RebuildList();
        }

        private void RebuildList()
        {
            _playerAttendenceListItemViewModels.Clear();
            foreach (var log in _logs.OrderByDescending(x => x.IsLogged).ThenBy(x => x.loginTime))
            {
                if (!HasPermission && !log.IsLogged) continue;
                var item = new PlayerAttendenceListItemViewModel(log);
                _playerAttendenceListItemViewModels.Add(item);
                item.IdSort = _playerAttendenceListItemViewModels.Count;
            }
        }

        public ICommand OpenProfileCommand => new RelayCommand<PlayerAttendenceListItemViewModel>(ExecuteOpenPlayerProfile);

        public void ExecuteOpenPlayerProfile(PlayerAttendenceListItemViewModel item)
        {
            var navParams = new Dictionary<string, object> { { "PlayerId", item.dailyPlayerReport.PlayerId } };
            _dialogService.ShowDialog<PlayerProfileWindowView, PlayerProfileViewModel>(navParams);
        }
        public ICommand AddKeyCommand => new AsyncRelayCommand<PlayerAttendenceListItemViewModel>(ExecuteAddKeyCommand);
        public async Task ExecuteAddKeyCommand(PlayerAttendenceListItemViewModel? item)
        {
            if (item == null) return;
            try
            {
                var log = await _playersAttendenceStore.GetOpenSessionAsync(AttendanceTarget.ByLog(item.Id));
                if (log == null)
                {
                    MessageBox.Show("اللاعب غير مسجل دخول");
                    return;
                }
                var navParams = new Dictionary<string, object>
                {
                    { "LogId", log.Id },
                    { "SubscriptionId", item.Id },
                     { "PlayerName", item.PlayerName??""},
                };
                _dialogService.ShowDialog<AttendanceKeyViewWindow, KeyDialogViewModel>(navParams);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        public ICommand LogoutCommand => new AsyncRelayCommand<PlayerAttendenceListItemViewModel>(ExecuteLogoutCommand);
        public async Task ExecuteLogoutCommand(PlayerAttendenceListItemViewModel? item)
        {
            try
            {
                if(item!=null)
                await _playersAttendenceStore.ToggleAsync(AttendanceTarget.ByLog(item.Id));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
