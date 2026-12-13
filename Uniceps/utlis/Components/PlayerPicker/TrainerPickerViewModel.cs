using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Uniceps.Core.Models.Employee;
using Uniceps.navigation.DialogService;
using Uniceps.Stores;
using Uniceps.ViewModels.SportsViewModels;
using Uniceps.ViewModels.SubscriptionViewModel;
using Uniceps.Views.SportViews;

namespace Uniceps.utlis.Components.PlayerPicker
{
    public class TrainerPickerViewModel : PickerListViewModel<SubscriptionTrainerListItem>
    {
        private readonly EmployeeStore _employeeDataStore;
        private readonly IDialogService _dialogService;
        private bool _selectNextCreated;
        public TrainerPickerViewModel(EmployeeStore employeeDataStore, IDialogService dialogService)
            : base(new ObservableCollection<SubscriptionTrainerListItem>(),
                   p => p.TrainerName ?? "",
                   p => p.Id,
                   sortBy: nameof(SubscriptionTrainerListItem.TrainerName))
        {
            _employeeDataStore = employeeDataStore;
            _dialogService = dialogService;
            SelectionChanged += _ => OnPropertyChanged(nameof(SelectedTrainer));

            _employeeDataStore.Loaded += _employeeDataStore_Loaded;
            _employeeDataStore.Created += _employeeDataStore_Created;
            _employeeDataStore.Updated += _employeeDataStore_Updated;
            _employeeDataStore.Deleted += _employeeDataStore_Deleted;

            if (_employeeDataStore.Employees != null)
                Refill(_employeeDataStore.Employees);
        }
        public SubscriptionTrainerListItem? SelectedTrainer
        {
            get => SelectedItem;
            set => SelectedItem = value;
        }
        private void Refill(IEnumerable<Employee> trainers)
        {
            RunSuspended(() =>
            {
                Items.Clear();
                foreach (var p in trainers)
                    Items.Add(new SubscriptionTrainerListItem(p));
            });
            ApplyWanted();
        }
        public event Action<SubscriptionTrainerListItem?>? TrainerSelected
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

        private void _employeeDataStore_Deleted(int obj)
        {
            var item = Items.FirstOrDefault(x => x.trainer?.Id == obj);
            if (item == null) return;
            var wasSelected = ReferenceEquals(item, SelectedItem);
            if (wasSelected) ForgetWanted();
            Items.Remove(item);
            if (wasSelected) SelectedItem = null;
        }

        private void _employeeDataStore_Updated(Employee obj)
        {
            var item = Items.FirstOrDefault(x => x.trainer.Id == obj.Id);
            if (item == null) return;
            item.Update(obj);
            RunSuspended(ItemsView.Refresh);
        }

        private void _employeeDataStore_Created(Employee obj)
        {
            var item = new SubscriptionTrainerListItem(obj);
            Items.Add(item);
            if (_selectNextCreated)
            {
                _selectNextCreated = false;
                SearchText = "";
                SelectedItem = item;
            }
        }

        private void _employeeDataStore_Loaded() => Refill(_employeeDataStore.Employees);

        public override void Dispose()
        {
            _employeeDataStore.Loaded -= _employeeDataStore_Loaded;
            _employeeDataStore.Created -= _employeeDataStore_Created;
            _employeeDataStore.Updated -= _employeeDataStore_Updated;
            _employeeDataStore.Deleted -= _employeeDataStore_Deleted;
            base.Dispose();
        }
    }
}
