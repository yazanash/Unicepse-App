using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.ViewModels;

namespace Uniceps.utlis.Components.PlayerPicker
{
    public static class ArabicNormalizer
    {
        public static string Normalize(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s.Trim())
            {
                if (ch >= '\u064B' && ch <= '\u065F') continue;   // التشكيل
                if (ch == '\u0640') continue;                       // التطويل
                if (ch >= '\u0660' && ch <= '\u0669') { sb.Append((char)('0' + (ch - '\u0660'))); continue; } // أرقام هندية
                if (ch >= '\u06F0' && ch <= '\u06F9') { sb.Append((char)('0' + (ch - '\u06F0'))); continue; }
                sb.Append(ch switch
                {
                    'أ' or 'إ' or 'آ' => 'ا',
                    'ة' => 'ه',
                    'ى' => 'ي',
                    _ => char.ToLowerInvariant(ch)
                });
            }
            return sb.ToString();
        }
    }
    public interface IPickerList
    {
        bool PickFirst();
    }
    public class PickerListViewModel<T> : ErrorNotifyViewModelBase, IPickerList where T : class
    {
        private readonly Func<T, string> _searchKey;
        private readonly Func<T, int> _idOf;
        private readonly Action? _onAdd;

        private bool _suspend;     
        private int? _wantedId;   

        protected ObservableCollection<T> Items { get; }
        public ICollectionView ItemsView { get; }
        public ICommand PickFirstCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand ClearCommand { get; }
        public bool AllowClear { get; }

        public event Action<T?>? SelectionChanged;

        public PickerListViewModel(
            ObservableCollection<T> items,
            Func<T, string> searchKey,
            Func<T, int> idOf,
            string? sortBy = null,
            Action? onAdd = null,
            bool allowClear = false)
        {
            Items = items;
            _searchKey = searchKey;
            _idOf = idOf;
            _onAdd = onAdd;
            AllowClear = allowClear;

            ItemsView = new CollectionViewSource { Source = items }.View;
            ItemsView.Filter = Match;
            if (!string.IsNullOrEmpty(sortBy))
                ItemsView.SortDescriptions.Add(new SortDescription(sortBy, ListSortDirection.Ascending));

            PickFirstCommand = new RelayCommand(() => PickFirst());
            AddCommand = new RelayCommand(OnAddRequested);
            ClearCommand = new RelayCommand(ClearSelection);
        }


        private T? _selectedItem;
        public T? SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (value == null && _suspend) return;
                if (ReferenceEquals(_selectedItem, value)) return;
                _selectedItem = value;
                if (value != null) _wantedId = _idOf(value);
                OnPropertyChanged(nameof(SelectedItem));
                OnPropertyChanged(nameof(HasSelection));
                OnPropertyChanged(nameof(ShowClear));
                SelectionChanged?.Invoke(value);
            }
        }

        public bool HasSelection => SelectedItem != null;
        public bool ShowClear => AllowClear && HasSelection;
        public virtual bool HasAdd => _onAdd != null;

        private string _searchText = "";
        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value ?? "";
                OnPropertyChanged(nameof(SearchText));
                RunSuspended(ItemsView.Refresh);
            }
        }

        private bool _isLocked;
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                _isLocked = value;
                OnPropertyChanged(nameof(IsLocked));
                OnPropertyChanged(nameof(ShowList));
            }
        }
        public bool ShowList => !IsLocked;


        public void SelectById(int? id)
        {
            _wantedId = id;
            if (id.HasValue) ApplyWanted();
            else SelectedItem = null;
        }

        public void ClearSelection()
        {
            _wantedId = null;
            SelectedItem = null;
        }

        public bool PickFirst()
        {
            if (string.IsNullOrWhiteSpace(SearchText)) return HasSelection; 
            var first = ItemsView.Cast<T>().FirstOrDefault();
            if (first == null) return false;
            SelectedItem = first;
            return true;
        }


        protected virtual void OnAddRequested() => _onAdd?.Invoke();

        protected void RunSuspended(Action action)
        {
            var previous = _suspend;
            _suspend = true;
            try { action(); }
            finally { _suspend = previous; }
        }

        protected void ApplyWanted()
        {
            if (!_wantedId.HasValue) return;
            var item = Items.FirstOrDefault(x => _idOf(x) == _wantedId.Value);
            if (item != null && !ReferenceEquals(item, _selectedItem))
                SelectedItem = item;
        }

        protected void ForgetWanted() => _wantedId = null;

        private bool Match(object o)
        {
            if (o is not T item) return false;
            var q = ArabicNormalizer.Normalize(SearchText);
            if (q.Length == 0) return true;
            return ArabicNormalizer.Normalize(_searchKey(item)).Contains(q);
        }
    }
}
