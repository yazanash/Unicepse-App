using DocumentFormat.OpenXml.Office2010.Excel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Uniceps.Core.Models.Player;
using Uniceps.Core.Models.Sport;
using Uniceps.navigation.DialogService;
using Uniceps.Stores;
using Uniceps.ViewModels.PlayersViewModels;
using Uniceps.ViewModels.SportsViewModels;
using Uniceps.Views.PlayerViews;
using Uniceps.Views.SportViews;

namespace Uniceps.utlis.Components.PlayerPicker
{
    public class SportPickerViewModel : PickerListViewModel<SportListItemViewModel>
    {
        private readonly SportDataStore _sportDataStore;
        private readonly IDialogService _dialogService;
        private bool _selectNextCreated;
        public SportPickerViewModel(SportDataStore sportDataStore, IDialogService dialogService)
            : base(new ObservableCollection<SportListItemViewModel>(),
                   p => p.SportName ?? "",
                   p => p.Id,
                   sortBy: nameof(SportListItemViewModel.SportName))
        {
            _sportDataStore = sportDataStore;
            _dialogService = dialogService;
            SelectionChanged += _ => OnPropertyChanged(nameof(SelectedSport));

            _sportDataStore.Loaded += _sportDataStore_Loaded;
            _sportDataStore.Created += _sportDataStore_Created;
            _sportDataStore.Updated += _sportDataStore_Updated;
            _sportDataStore.Deleted += _sportDataStore_Deleted;

            if (_sportDataStore.Sports != null)
                Refill(_sportDataStore.Sports);
        }
        private void Refill(IEnumerable<Sport> sports)
        {
            RunSuspended(() =>
            {
                Items.Clear();
                foreach (var p in sports)
                    Items.Add(new SportListItemViewModel(p));
            });
            ApplyWanted();
        }
        public event Action<SportListItemViewModel?>? SportSelected
        {
            add => SelectionChanged += value;
            remove => SelectionChanged -= value;
        }
        public override bool HasAdd => true;

        protected override void OnAddRequested()
        {
            _selectNextCreated = true;
            _dialogService.ShowDialog<SportDetailWindowView, AddSportViewModel>();
        }

        private void _sportDataStore_Deleted(int obj)
        {
            var item = Items.FirstOrDefault(x => x.Sport?.Id == obj);
            if (item == null) return;
            var wasSelected = ReferenceEquals(item, SelectedItem);
            if (wasSelected) ForgetWanted();
            Items.Remove(item);
            if (wasSelected) SelectedItem = null;
        }

        private void _sportDataStore_Updated(Sport obj)
        {
            var item = Items.FirstOrDefault(x => x.Sport.Id == obj.Id);
            if (item == null) return;
            item.Update(obj);
            RunSuspended(ItemsView.Refresh);
        }

        private void _sportDataStore_Created(Sport obj)
        {
            var item = new SportListItemViewModel(obj);
            Items.Add(item);
            if (_selectNextCreated)
            {
                _selectNextCreated = false;
                SearchText = "";
                SelectedItem = item;
            }
        }

        private void _sportDataStore_Loaded() => Refill(_sportDataStore.Sports);

        public SportListItemViewModel? SelectedSport
        {
            get => SelectedItem;
            set => SelectedItem = value;
        }
        public override void Dispose()
        {
            _sportDataStore.Loaded -= _sportDataStore_Loaded;
            _sportDataStore.Created -= _sportDataStore_Created;
            _sportDataStore.Updated -= _sportDataStore_Updated;
            _sportDataStore.Deleted -= _sportDataStore_Deleted;
            base.Dispose();
        }
    }
}
