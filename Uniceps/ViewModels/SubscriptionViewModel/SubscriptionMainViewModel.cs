using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.Commands.PlayerAttendenceCommands;
using Uniceps.Commands.SubscriptionCommand;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Core.Models.Sport;
using Uniceps.Core.Models.Subscription;
using Uniceps.Helpers;
using Uniceps.navigation.DialogService;
using Uniceps.navigation.NavigationSystem;
using Uniceps.Stores;
using Uniceps.utlis.common;
using Uniceps.ViewModels.PlayersAttendenceViewModels;
using Uniceps.ViewModels.PlayersViewModels;
using Uniceps.ViewModels.PrintViewModels;
using Uniceps.ViewModels.SportsViewModels;
using Uniceps.Views;
using Uniceps.Views.PlayersAttendenceViews;
using Uniceps.Views.PlayerViews;
using Uniceps.Views.SubscriptionView;

namespace Uniceps.ViewModels.SubscriptionViewModel
{
    public class SubscriptionMainViewModel : ListingViewModelBase
    {
        private readonly SubscriptionDataStore _dataStore;
        private readonly SportDataStore _sportDataStore;
        private readonly EmployeeStore _employeeStore;
        private readonly PlayersAttendenceStore _playersAttendenceStore;
        private readonly IDialogService _dialogService;

        public ObservableCollection<SportListItemViewModel> SportsList { get; set; } = new();
        public ObservableCollection<SubscriptionTrainerListItem> TrainersList { get; set; } = new();
        private readonly List<SubscriptionListItemViewModel> _subscriptionListItemViewModels = new();
        public RangeObservableCollection<SubscriptionListItemViewModel> SubscriptionList { get; set; } = new();
        private HashSet<int> _loggedSubscriptionIds = new();    

        public ICommand LoadSubscriptionCommand { get; }
        public ICommand LoadPlayerLogCommand { get; }
        public ICommand LoadSportsCommand { get; }
        public ICommand LoadTrainersCommand { get; }
        public ICommand OpenScanCommand { get; }
        public SearchBoxViewModel SearchBox { get; set; }
        public ObservableCollection<SubscriptionStatus> SubscriptionStatuses { get; set; } = new();

        public SubscriptionMainViewModel(SubscriptionDataStore dataStore, SportDataStore sportDataStore,
            EmployeeStore employeeStore, PlayersAttendenceStore playersAttendenceStore, IDialogService dialogService)
        {
            _dataStore = dataStore;
            _sportDataStore = sportDataStore;
            _employeeStore = employeeStore;
            _playersAttendenceStore = playersAttendenceStore;
            _dialogService = dialogService;

            SearchBox = new SearchBoxViewModel();
            SearchBox.SearchedText += SearchBox_SearchedText;

            _dataStore.AllLoaded += _dataStore_Loaded;
            _dataStore.Created += _subscriptionStore_Created;
            _dataStore.Updated += _subscriptionStore_Updated;
            _dataStore.Deleted += _subscriptionStore_Deleted;
            _sportDataStore.Loaded += _sportDataStore_Loaded;
            _employeeStore.Loaded += _employeeStore_Loaded;
            _playersAttendenceStore.LoggedIn += _playersAttendenceStore_LoggedIn;
            _playersAttendenceStore.LoggedOut += _playersAttendenceStore_LoggedOut;

            LoadSubscriptionCommand = new LoadActiveSubscriptionCommand(_dataStore, this);
            LoadPlayerLogCommand = new AsyncRelayCommand(LoadLoggedAsync);
            LoadSportsCommand = new AsyncRelayCommand(ExecuteLoadSports);
            LoadTrainersCommand = new AsyncRelayCommand(ExecuteLoadTrainers);
            OpenScanCommand = new LoginPlayerScanCommand(new ReadPlayerQrCodeViewModel(), _playersAttendenceStore);

            foreach (var item in Enum.GetValues(typeof(SubscriptionStatus)))
                SubscriptionStatuses.Add((SubscriptionStatus)item);

            LoadSubscriptionCommand.Execute(null);
            LoadPlayerLogCommand.Execute(null);
            LoadSportsCommand.Execute(null);
            LoadTrainersCommand.Execute(null);
        }

        public override void Dispose()
        {
            _dataStore.AllLoaded -= _dataStore_Loaded;
            _dataStore.Created -= _subscriptionStore_Created;
            _dataStore.Updated -= _subscriptionStore_Updated;
            _dataStore.Deleted -= _subscriptionStore_Deleted;
            _sportDataStore.Loaded -= _sportDataStore_Loaded;
            _employeeStore.Loaded -= _employeeStore_Loaded;
            _playersAttendenceStore.LoggedIn -= _playersAttendenceStore_LoggedIn;
            _playersAttendenceStore.LoggedOut -= _playersAttendenceStore_LoggedOut;
            base.Dispose();
        }


        public ICommand AddCommand => new RelayCommand(OpenCreateSubscription);
        public void OpenCreateSubscription()
        {
            _dialogService.ShowDialog<SubscriptionCreationViewWindow, CreateSubscriptionWindowViewModel>();
        }

        public ICommand RenewCommand => new RelayCommand<SubscriptionListItemViewModel>(ExecuteRenewCommand);
        private void ExecuteRenewCommand(SubscriptionListItemViewModel item)
        {
            if (!item.Subscription.IsRenewed)
            {
                var navParams = new Dictionary<string, object>
                {
                    { "PlayerId", item.Subscription.PlayerId },
                    { "Subscription", item.Subscription },
                    { "Mode", QueryMode.Renewal },
                };
                _dialogService.ShowDialog<SubscriptionCreationViewWindow, CreateSubscriptionWindowViewModel>(navParams);
            }
            else
            {
                MessageBox.Show("لا يمكن تجديد هذا الاشتراك .. الاشتراك مجدد مسبقا");
            }
        }

        public ICommand PrintSubscriptionCommand => new RelayCommand<SubscriptionListItemViewModel>(ExecutePrintSubscriptionCommand);
        public void ExecutePrintSubscriptionCommand(SubscriptionListItemViewModel item)
        {
            string filename = item.SportName + "_" + item.RollDate;
            PrintWindowDialog printWindowDialog = new PrintWindowDialog(filename);
            printWindowDialog.DataContext = new PrintWindowViewModel(new SubscriptionPrintViewModel(item.Subscription), new NavigationStore());
            printWindowDialog.ShowDialog();
        }

        public ICommand OpenProfileCommand => new RelayCommand<SubscriptionListItemViewModel>(ExecuteOpenPlayerProfile);
        public void ExecuteOpenPlayerProfile(SubscriptionListItemViewModel item)
        {
            var navParams = new Dictionary<string, object> { { "PlayerId", item.Subscription.PlayerId } };
            _dialogService.ShowDialog<PlayerProfileWindowView, PlayerProfileViewModel>(navParams);
        }

        public ICommand LoginCommand => new RelayCommand<SubscriptionListItemViewModel>(ExecuteLoginCommand);
        private async void ExecuteLoginCommand(SubscriptionListItemViewModel item)
        {
            try
            {
                var result = await _playersAttendenceStore.ToggleAsync(AttendanceTarget.BySubscription(item.Id));
                item.IsLoggedIn = result.Action == AttendanceAction.LoggedIn;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        public ICommand AddKeyCommand => new AsyncRelayCommand<SubscriptionListItemViewModel>(ExecuteAddKeyCommand);
        public async Task ExecuteAddKeyCommand(SubscriptionListItemViewModel? item)
        {
            if (item == null) return;
            try
            {
                var log = await _playersAttendenceStore.GetOpenSessionAsync(AttendanceTarget.BySubscription(item.Id));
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

        // ───────────── الحضور ─────────────

        private async Task LoadLoggedAsync()
        {
            var logs = await _playersAttendenceStore.GetDayAsync(DateTime.Today);
            _loggedSubscriptionIds = logs.Where(x => x.IsLogged).Select(x => x.SubscriptionId).ToHashSet();
            foreach (var s in _subscriptionListItemViewModels)
                s.IsLoggedIn = _loggedSubscriptionIds.Contains(s.Id);
            FilterCommand.Execute(null);
        }

        // الأحداث بتوصل على الـ UI thread من الـ Store
        private void _playersAttendenceStore_LoggedIn(DailyPlayerReport obj)
        {
            if (obj.Date.Date != DateTime.Today) return;
            _loggedSubscriptionIds.Add(obj.SubscriptionId);

            var master = _subscriptionListItemViewModels.FirstOrDefault(x => x.Id == obj.SubscriptionId);
            if (master == null) return;
            master.IsLoggedIn = true;

            var viewItem = SubscriptionList.FirstOrDefault(x => x.Id == obj.SubscriptionId);
            if (viewItem == null)
            {
                FilterCommand.Execute(null);
                return;
            }
            viewItem.IsLoggedIn = true;
            int currentIndex = SubscriptionList.IndexOf(viewItem);
            if (currentIndex > 0)
                SubscriptionList.Move(currentIndex, 0);
        }

        private void _playersAttendenceStore_LoggedOut(DailyPlayerReport obj)
        {
            if (obj.Date.Date != DateTime.Today) return;
            _loggedSubscriptionIds.Remove(obj.SubscriptionId);

            var master = _subscriptionListItemViewModels.FirstOrDefault(x => x.Id == obj.SubscriptionId);
            if (master == null) return;
            master.IsLoggedIn = false;

            var viewItem = SubscriptionList.FirstOrDefault(x => x.Id == obj.SubscriptionId);
            if (viewItem == null) return;
            viewItem.IsLoggedIn = false;

            if (LoggedPlayers)
            {
                SubscriptionList.Remove(viewItem);
                return;
            }

            int currentIndex = SubscriptionList.IndexOf(viewItem);
            int targetIndex = GetFirstLoggedOutIndexExcluding(viewItem);
            if (currentIndex != -1 && currentIndex != targetIndex)
                SubscriptionList.Move(currentIndex, currentIndex < targetIndex ? targetIndex - 1 : targetIndex);
        }

        private int GetFirstLoggedOutIndexExcluding(SubscriptionListItemViewModel currentItem)
        {
            for (int i = 0; i < SubscriptionList.Count; i++)
            {
                if (!SubscriptionList[i].IsLoggedIn && SubscriptionList[i] != currentItem)
                    return i;
            }
            return SubscriptionList.Count;
        }

        // ───────────── الفلاتر ─────────────

        private bool _isClearingFilters = false;
        public ICommand ClearFiltersCommand => new RelayCommand(ExecuteClearFilters);
        private void ExecuteClearFilters()
        {
            _isClearingFilters = true;
            SelectedSport = null;
            SelectedTrainer = null;
            SelectedSubscriptionStatus = SubscriptionStatus.None;
            _isClearingFilters = false;
            FilterCommand.Execute(null);
        }

        private bool _loggedPlayers;
        public bool LoggedPlayers
        {
            get => _loggedPlayers;
            set
            {
                _loggedPlayers = value;
                if (!_isClearingFilters) FilterCommand.Execute(null);
            }
        }

        private SubscriptionTrainerListItem? _selectedTrainer;
        public SubscriptionTrainerListItem? SelectedTrainer
        {
            get => _selectedTrainer;
            set
            {
                _selectedTrainer = value; OnPropertyChanged(nameof(SelectedTrainer));
                if (!_isClearingFilters) FilterCommand.Execute(null);
            }
        }

        private SportListItemViewModel? _selectedSport;
        public SportListItemViewModel? SelectedSport
        {
            get => _selectedSport;
            set
            {
                _selectedSport = value; OnPropertyChanged(nameof(SelectedSport));
                if (!_isClearingFilters) FilterCommand.Execute(null);
            }
        }

        private SubscriptionStatus _selectedSubscriptionStatus;
        public SubscriptionStatus SelectedSubscriptionStatus
        {
            get => _selectedSubscriptionStatus;
            set
            {
                _selectedSubscriptionStatus = value; OnPropertyChanged(nameof(SelectedSubscriptionStatus));
                if (!_isClearingFilters) FilterCommand.Execute(null);
            }
        }

        private string _subscriptionFilter = string.Empty;
        public string SubscriptionFilter
        {
            get => _subscriptionFilter;
            set { _subscriptionFilter = value; OnPropertyChanged(nameof(SubscriptionFilter)); }
        }

        private SubscriptionListItemViewModel? _selectedSubscription;
        public SubscriptionListItemViewModel? SelectedSubscription
        {
            get => _selectedSubscription;
            set { _selectedSubscription = value; OnPropertyChanged(nameof(SelectedSubscription)); }
        }

        private void SearchBox_SearchedText(string? obj)
        {
            SubscriptionFilter = obj!;
            if (!_isClearingFilters) FilterCommand.Execute(null);
        }

        public ICommand FilterCommand => new AsyncRelayCommand(ApplyFilterAndSortAsync);

        private CancellationTokenSource? _filterCancellationTokenSource;
        public async Task ApplyFilterAndSortAsync()
        {
            _filterCancellationTokenSource?.Cancel();
            _filterCancellationTokenSource = new CancellationTokenSource();
            var token = _filterCancellationTokenSource.Token;

            try
            {
                IsLoading = true;
                await Task.Yield();
                var filteredList = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

                    return _subscriptionListItemViewModels.Where(item =>
                    {
                        if (token.IsCancellationRequested) return false;

                        bool matchText = string.IsNullOrEmpty(SubscriptionFilter) ||
                            (!string.IsNullOrEmpty(item.PlayerName) && item.PlayerName.Contains(SubscriptionFilter, StringComparison.OrdinalIgnoreCase)) ||
                            (!string.IsNullOrEmpty(item.SportName) && item.SportName.Contains(SubscriptionFilter, StringComparison.OrdinalIgnoreCase)) ||
                            (!string.IsNullOrEmpty(item.Trainer) && item.Trainer.Contains(SubscriptionFilter, StringComparison.OrdinalIgnoreCase)) ||
                            (!string.IsNullOrEmpty(item.Code) && item.Code.Contains(SubscriptionFilter, StringComparison.OrdinalIgnoreCase));

                        bool matchDebt = SelectedSubscriptionStatus != SubscriptionStatus.HasDebt ||
                                         (item.PriceAfterOffer - item.PaidValue > 0);

                        bool matchStatus = SelectedSubscriptionStatus == SubscriptionStatus.None ||
                                           SelectedSubscriptionStatus == SubscriptionStatus.HasDebt ||
                                           item.SubscriptionStatus == SelectedSubscriptionStatus;

                        bool matchTrainer = SelectedTrainer == null || item.Subscription.TrainerId == SelectedTrainer.Id;
                        bool matchSport = SelectedSport == null || item.Subscription.SportId == SelectedSport.Id;
                        bool matchLogged = !LoggedPlayers || item.IsLoggedIn;

                        return matchText && matchStatus && matchDebt && matchTrainer && matchSport && matchLogged;
                    })
                    .OrderByDescending(x => x.IsLoggedIn)
                    .ThenByDescending(x => x.RollDateFull)
                    .ThenBy(x => x.Subscription?.Id)
                    .ToList();
                }, token);

                if (!token.IsCancellationRequested)
                    SubscriptionList.ReplaceRange(filteredList);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Filter Exception: {ex.Message}");
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    IsLoading = false;
                    OnPropertyChanged(nameof(HasData));
                }
            }
        }

        // ───────────── الاشتراكات والرياضات والمدربين ─────────────

        public bool HasData => _subscriptionListItemViewModels.Count > 0;

        private void _dataStore_Loaded()
        {
            _subscriptionListItemViewModels.Clear();
            foreach (Subscription subscription in _dataStore.AllSubscriptions)
                AddSubscription(subscription);
            FilterCommand.Execute(null);
            OnPropertyChanged(nameof(HasData));
        }

        private void _subscriptionStore_Created(Subscription subscription) => AddSubscription(subscription);

        private void _subscriptionStore_Updated(Subscription subscription)
        {
            _subscriptionListItemViewModels.FirstOrDefault(y => y.Subscription.Id == subscription.Id)?.Update(subscription);
            SubscriptionList.FirstOrDefault(y => y.Subscription.Id == subscription.Id)?.Update(subscription);
            FilterCommand.Execute(null);
            OnPropertyChanged(nameof(HasData));
        }

        private void _subscriptionStore_Deleted(int id)
        {
            _subscriptionListItemViewModels.RemoveAll(y => y.Subscription?.Id == id);
            var viewItem = SubscriptionList.FirstOrDefault(y => y.Subscription?.Id == id);
            if (viewItem != null) SubscriptionList.Remove(viewItem);
            OnPropertyChanged(nameof(HasData));
        }

        private void AddSubscription(Subscription subscription)
        {
            var itemViewModel = new SubscriptionListItemViewModel(subscription);
            _subscriptionListItemViewModels.Add(itemViewModel);
            itemViewModel.Order = _subscriptionListItemViewModels.Count;
            itemViewModel.IsLoggedIn = _loggedSubscriptionIds.Contains(itemViewModel.Id);
            OnPropertyChanged(nameof(HasData));
        }

        private void _employeeStore_Loaded()
        {
            TrainersList.Clear();
            foreach (var emp in _employeeStore.Employees.Where(x => x.IsTrainer))
                TrainersList.Add(new SubscriptionTrainerListItem(emp));
        }

        private void _sportDataStore_Loaded()
        {
            SportsList.Clear();
            foreach (Sport sport in _sportDataStore.Sports)
                SportsList.Add(new SportListItemViewModel(sport));
        }

        private async Task ExecuteLoadTrainers() => await _employeeStore.GetAll();
        private async Task ExecuteLoadSports() => await _sportDataStore.GetAll();
    }
}
