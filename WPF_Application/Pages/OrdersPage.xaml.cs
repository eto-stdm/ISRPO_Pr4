using System.Collections.Generic;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using WPF_Application.DTOs.Orders;

namespace WPF_Application.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage() => InitializeComponent();

        private async void Page_Loaded(object sender, RoutedEventArgs e) => await LoadAsync();

        private async System.Threading.Tasks.Task LoadAsync()
        {
            string sort = SortCBox.SelectedIndex == 1 ? "oldest" : "newest";
            var list = await Core.http.GetFromJsonAsync<List<OrderShortDto>>($"api/orders/my?sort={sort}") ?? new List<OrderShortDto>();
            OrdersList.ItemsSource = list;
            OrdersList.DisplayMemberPath = "Status";
        }

        private async void Sort_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) await LoadAsync();
        }

        private async void Order_Selected(object sender, SelectionChangedEventArgs e)
        {
            if (OrdersList.SelectedItem is OrderShortDto o)
            {
                var detail = await Core.http.GetFromJsonAsync<OrderDetailDto>($"api/orders/{o.Id}");
                DetailsList.ItemsSource = detail?.Items;
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
    }
}