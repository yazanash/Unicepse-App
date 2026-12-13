using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Uniceps.utlis.Components.PlayerPicker;

namespace Uniceps.utlis.Components
{
    /// <summary>
    /// Interaction logic for PlayerPickerView.xaml
    /// </summary>
    public partial class PickerListView : UserControl
    {
        public PickerListView()
        {
            InitializeComponent();
        }
        public static readonly DependencyProperty TitleProperty =
           DependencyProperty.Register(nameof(Title), typeof(string), typeof(PickerListView), new PropertyMetadata(""));
        public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(PickerListView), new PropertyMetadata("بحث"));
        public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

        public static readonly DependencyProperty AddLabelProperty =
            DependencyProperty.Register(nameof(AddLabel), typeof(string), typeof(PickerListView), new PropertyMetadata("+ جديد"));
        public string AddLabel { get => (string)GetValue(AddLabelProperty); set => SetValue(AddLabelProperty, value); }

        public static readonly DependencyProperty ItemTemplateProperty =
            DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(PickerListView), new PropertyMetadata(null));
        public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }

        public static readonly DependencyProperty FocusAfterPickProperty =
            DependencyProperty.Register(nameof(FocusAfterPick), typeof(UIElement), typeof(PickerListView), new PropertyMetadata(null));
        public UIElement? FocusAfterPick { get => (UIElement?)GetValue(FocusAfterPickProperty); set => SetValue(FocusAfterPickProperty, value); }

        public static readonly DependencyProperty AutoFocusProperty =
            DependencyProperty.Register(nameof(AutoFocus), typeof(bool), typeof(PickerListView), new PropertyMetadata(false));
        public bool AutoFocus { get => (bool)GetValue(AutoFocusProperty); set => SetValue(AutoFocusProperty, value); }

        public void FocusSearch()
        {
            Dispatcher.BeginInvoke(new Action(() => SearchBox.Focus()), DispatcherPriority.Input);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (AutoFocus && IsVisible) FocusSearch();
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (DataContext is IPickerList picker && picker.PickFirst())
                {
                    MoveFocusNext();
                    e.Handled = true;
                }
                return;
            }

            if (e.Key == Key.Down && ItemsList.Items.Count > 0)
            {
                if (ItemsList.SelectedIndex < 0) ItemsList.SelectedIndex = 0;
                ItemsList.UpdateLayout();
                (ItemsList.ItemContainerGenerator.ContainerFromIndex(ItemsList.SelectedIndex) as ListBoxItem)?.Focus();
                e.Handled = true;
            }
        }

        private void MoveFocusNext()
        {
            switch (FocusAfterPick)
            {
                case PickerListView next: next.FocusSearch(); break;
                case UIElement element: element.Focus(); break;
            }
        }
    }
}
