using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Uniceps.Core.Models.Player;
using Uniceps.navigation.DialogService;
using Uniceps.Stores;
using Uniceps.ViewModels.PlayersViewModels;
using Uniceps.Views.PlayerViews;

namespace Uniceps.utlis.Components.PlayerPicker
{
    public class PlayerPickerViewModel : PickerListViewModel<PlayerListItemViewModel>
    {
        private readonly PlayersDataStore _playerDataStore;
        private readonly IDialogService _dialogService;
        private bool _selectNextCreated;

        public PlayerPickerViewModel(PlayersDataStore playerDataStore, IDialogService dialogService)
            : base(new ObservableCollection<PlayerListItemViewModel>(),
                   p => p.FullName ?? "",
                   p => p.Id,
                   sortBy: nameof(PlayerListItemViewModel.FullName))
        {
            _playerDataStore = playerDataStore;
            _dialogService = dialogService;
            SelectionChanged += _ => OnPropertyChanged(nameof(SelectedPlayer));

            _playerDataStore.Players_loaded += OnPlayersLoaded;
            _playerDataStore.Player_created += OnPlayerCreated;
            _playerDataStore.Player_update += OnPlayerUpdated;
            _playerDataStore.Player_deleted += OnPlayerDeleted;

            if (_playerDataStore.Players != null)
                Refill(_playerDataStore.Players);
        }

        public PlayerListItemViewModel? SelectedPlayer
        {
            get => SelectedItem;
            set => SelectedItem = value;
        }

        public event Action<PlayerListItemViewModel?>? PlayerSelected
        {
            add => SelectionChanged += value;
            remove => SelectionChanged -= value;
        }

        public override bool HasAdd => true;

        protected override void OnAddRequested()
        {
            _selectNextCreated = true;
            _dialogService.ShowDialog<PlayerDetailWindowView, AddPlayerViewModel>();
        }

        private void Refill(IEnumerable<Player> players)
        {
            RunSuspended(() =>
            {
                Items.Clear();
                foreach (var p in players)
                    Items.Add(new PlayerListItemViewModel(p));
            });
            ApplyWanted();
        }

        private void OnPlayersLoaded() => Refill(_playerDataStore.Players);

        private void OnPlayerCreated(Player player)
        {
            var item = new PlayerListItemViewModel(player);
            Items.Add(item);
            if (_selectNextCreated)
            {
                _selectNextCreated = false;
                SearchText = "";
                SelectedItem = item;
            }
        }

        private void OnPlayerUpdated(Player player)
        {
            var item = Items.FirstOrDefault(x => x.Player.Id == player.Id);
            if (item == null) return;
            item.Update(player);
            RunSuspended(ItemsView.Refresh);
        }

        private void OnPlayerDeleted(int id)
        {
            var item = Items.FirstOrDefault(x => x.Player?.Id == id);
            if (item == null) return;
            var wasSelected = ReferenceEquals(item, SelectedItem);
            if (wasSelected) ForgetWanted();
            Items.Remove(item);
            if (wasSelected) SelectedItem = null;
        }

        public override void Dispose()
        {
            _playerDataStore.Players_loaded -= OnPlayersLoaded;
            _playerDataStore.Player_created -= OnPlayerCreated;
            _playerDataStore.Player_update -= OnPlayerUpdated;
            _playerDataStore.Player_deleted -= OnPlayerDeleted;
            base.Dispose();
        }
    }
}
