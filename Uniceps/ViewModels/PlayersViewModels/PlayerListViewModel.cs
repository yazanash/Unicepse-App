using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.Commands.Player;
using Uniceps.Core.Models.Player;
using Uniceps.Helpers;
using Uniceps.navigation;
using Uniceps.navigation.DialogService;
using Uniceps.Stores;
using Uniceps.utlis.common;
using Uniceps.Views.PlayerViews;

namespace Uniceps.ViewModels.PlayersViewModels
{

    public class PlayerListViewModel : ListingViewModelBase
    {
        private readonly List<PlayerListItemViewModel> _allPlayersList = new();
        public RangeObservableCollection<PlayerListItemViewModel> PlayerListItemViewModels { get; set; } = new RangeObservableCollection<PlayerListItemViewModel>();
        private readonly PlayersDataStore _playerStore;
        private readonly IDialogService _dialogService;
        private readonly ILogger<PlayerListViewModel> _logger;
        private readonly string Flags = "[PL] ";
        public SearchBoxViewModel SearchBox { get; set; }
        public List<PlayerFilter> FiltersList { get; set; } = new();
        public List<Order> OrderByList { get; set; } = new();
        public ICommand AddPlayerCommand { get; }
        public bool HasData => PlayerListItemViewModels.Count > 0 || IsLoading;

        private PlayerFilter? _selectedFilter;
        public PlayerFilter? SelectedFilter
        {
            get
            {
                return _selectedFilter;
            }
            set
            {
                _selectedFilter = value;
                _ = ApplyFilterAndSortAsync();

            }
        }
        private Order? _selectedOrderBy;
        public Order? SelectedOrderBy
        {
            get
            {
                return _selectedOrderBy;
            }
            set
            {
                _selectedOrderBy = value;
                _ = ApplyFilterAndSortAsync();
            }
        }
        public int PlayersCount => PlayerListItemViewModels.Count();
        public int PlayersFemaleCount => PlayerListItemViewModels.Count(x => !x.GenderMale);
        public int PlayersMaleCount => PlayerListItemViewModels.Count(x => x.GenderMale);
        public ICommand LoadPlayersCommand { get; }
        public ICommand ExportToExcelCommand => new RelayCommand(ExecuteExportToExcelCommand);
        private void ExecuteAddPlayerCommand()
        {
            _dialogService.ShowDialog<PlayerDetailWindowView, AddPlayerViewModel>();
        }
        private void ExecuteExportToExcelCommand()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                Title = "احفظ الملف",
                FileName = "players_" + DateTime.Now.ToString("dd-MM-yyyy _ HH-mm") + ".xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                var filePath = dialog.FileName;
                if (string.IsNullOrWhiteSpace(filePath)) return;
                _playerStore.ExportToExcel(filePath);
            }
        }
        public PlayerListViewModel(PlayersDataStore playerStore, ILogger<PlayerListViewModel> logger, IDialogService dialogService)
        {
            _playerStore = playerStore;
            _logger = logger;
            _dialogService = dialogService;

            LoadPlayersCommand = new LoadPlayersCommand(this, _playerStore);
            AddPlayerCommand = new RelayCommand(ExecuteAddPlayerCommand);
            _playerStore.Players_loaded += PlayerStore_PlayersLoaded;
            _playerStore.Player_created += PlayerStore_PlayerAdded;
            _playerStore.Player_update += PlayerStore_PlayerUpdated;
            _playerStore.Player_deleted += PlayerStore_PlayerDeleted;
            foreach (var item in Enum.GetValues<PlayerFilter>())
            {
                FiltersList.Add(item);
            }
            foreach (var item in Enum.GetValues<Order>())
            {
                OrderByList.Add(item);
            }
            SearchBox = new SearchBoxViewModel();
            SearchBox.SearchedText += SearchBox_SearchedText;

            _logger.LogInformation("{Flags} view model loaded", Flags);
            LoadPlayersCommand.Execute(null);
        }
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

                // 1. الفلترة والترتيب بالكامل في الـ Background Thread
                var processedList = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();

                    // أ. تطبيق الفلتر
                    var query = _allPlayersList.Where(item =>
                    {
                        if (token.IsCancellationRequested) return false;

                        // البحث النصي
                        if (!string.IsNullOrWhiteSpace(SearchBox?.SearchText))
                        {
                            bool matchesSearch = item.Player?.FullName != null &&
                                                 item.Player.FullName.Contains(SearchBox.SearchText, StringComparison.OrdinalIgnoreCase);
                            if (!matchesSearch) return false;
                        }

                        // الفلاتر الإضافية
                        if (SelectedFilter != null)
                        {
                            if (SelectedFilter.Value == PlayerFilter.GenderMale && !item.GenderMale) return false;
                            if (SelectedFilter.Value == PlayerFilter.GenderFemale && item.GenderMale) return false;
                            if (SelectedFilter.Value == PlayerFilter.HaveDebt && item.Balance <= 0) return false;
                        }

                        return true;
                    });

                    // ب. تطبيق الترتيب (Sorting) بناءً على اختيار المستخدم
                    if (SelectedOrderBy != null)
                    {
                        switch (SelectedOrderBy)
                        {
                            case Order.ByName:
                                query = query.OrderBy(x => x.FullName);
                                break;
                            case Order.ByDebt:
                                query = query.OrderByDescending(x => x.Balance);
                                break;
                            default:
                                query = query.OrderBy(x => x.Order);
                                break;
                        }
                    }
                    else
                    {
                        query = query.OrderBy(x => x.Order);
                    }

                    return query.ToList();
                }, token);

                // 2. تحديث واجهة المستخدم دفعة واحدة وبأمان تام عند الانتهاء
                if (!token.IsCancellationRequested)
                {
                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        PlayerListItemViewModels.ReplaceRange(processedList);
                    }, System.Windows.Threading.DispatcherPriority.Loaded);

                    IsLoading = false;
                    var sw = Stopwatch.StartNew();
                    await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => { },
                        System.Windows.Threading.DispatcherPriority.ContextIdle);
                    Debug.WriteLine($"[PERF] layout+render: {sw.ElapsedMilliseconds}ms");
                    OnPropertyChanged(nameof(HasData));
                    OnPropertyChanged(nameof(PlayersCount));
                    OnPropertyChanged(nameof(PlayersMaleCount));
                    OnPropertyChanged(nameof(PlayersFemaleCount));
                }
            }
            catch (OperationCanceledException)
            {
                // إلغاء طبيعي في حال كتابة سريعة أو تبديل فلاتر متلاحق
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Filter/Sort Exception: {ex.Message}");
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    IsLoading = false;
                    OnPropertyChanged(nameof(HasData));
                    OnPropertyChanged(nameof(PlayersCount));
                    OnPropertyChanged(nameof(PlayersMaleCount));
                    OnPropertyChanged(nameof(PlayersFemaleCount));
                }
            }
        }
        private void SearchBox_SearchedText(string? obj)
        {
            _ = ApplyFilterAndSortAsync();
        }

        public override void Dispose()
        {
            _logger.LogInformation("{Flags}dispose", Flags);
            _playerStore.Players_loaded -= PlayerStore_PlayersLoaded;
            _playerStore.Player_created -= PlayerStore_PlayerAdded;
            _playerStore.Player_update -= PlayerStore_PlayerUpdated;
            _playerStore.Player_deleted -= PlayerStore_PlayerDeleted;
            base.Dispose();
        }
        private void PlayerStore_PlayerDeleted(int id)
        {
            _logger.LogInformation("{Flags}player deleted", Flags);
            PlayerListItemViewModel? itemViewModel = PlayerListItemViewModels.FirstOrDefault(y => y.Player?.Id == id);

            if (itemViewModel != null)
            {
                PlayerListItemViewModels.Remove(itemViewModel);
            }
            OnPropertyChanged(nameof(HasData));
        }

        private void PlayerStore_PlayerUpdated(Player player)
        {
            _logger.LogInformation("{Flags}player updated", Flags);
            PlayerListItemViewModel? playerViewModel =
                   PlayerListItemViewModels.FirstOrDefault(y => y.Player.Id == player.Id);

            if (playerViewModel != null)
            {
                playerViewModel.Update(player);
            }
            OnPropertyChanged(nameof(HasData));
        }

        private void PlayerStore_PlayerAdded(Player player)
        {
            _logger.LogInformation("{Flags}player added", Flags);
            AddPlayer(player);
        }

        private async void PlayerStore_PlayersLoaded()
        {
            var sw = Stopwatch.StartNew();
            var players = _playerStore.Players.ToList();

            // تجهيز الـ ViewModels في الخلفية
            var viewModelsList = await Task.Run(() =>
            {
                var list = new List<PlayerListItemViewModel>();
                int order = 1;
                foreach (var player in players)
                {
                    var vm = new PlayerListItemViewModel(player, _playerStore, _dialogService);
                    vm.Order = order++;
                    list.Add(vm);
                }
                return list;
            });
            Debug.WriteLine($"[PERF] build VMs: {sw.ElapsedMilliseconds}ms"); sw.Restart();


            _allPlayersList.Clear();
            _allPlayersList.AddRange(viewModelsList);

            await ApplyFilterAndSortAsync();
            Debug.WriteLine($"[PERF] filter+replace: {sw.ElapsedMilliseconds}ms");
        }

        private void AddPlayer(Player player)
        {
            _logger.LogInformation("{Flags}add Player list item model", Flags);

            PlayerListItemViewModel itemViewModel =
                new(player, _playerStore, _dialogService);
            PlayerListItemViewModels.Add(itemViewModel);
            itemViewModel.Order = PlayerListItemViewModels.Count;
            OnPropertyChanged(nameof(HasData));
        }
    }
}
