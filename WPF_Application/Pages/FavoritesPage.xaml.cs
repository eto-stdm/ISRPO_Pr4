using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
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

namespace WPF_Application.Pages
{
    public partial class FavoritesPage : Page
    {
        public class FavItem
        {
            public int ProductID { get; set; }
            public string Name { get; set; } = "";
            public decimal Price { get; set; }
        }

        public FavoritesPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAsync();
        }

        private async System.Threading.Tasks.Task LoadAsync()
        {
            FavList.ItemsSource = await Core.http.GetFromJsonAsync<List<FavItem>>("api/favorites");
        }

        private async void MoveToCart_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is FavItem item)
            {
                var resp = await Core.http.PostAsync($"api/favorites/{item.ProductID}/move-to-cart", null);
                MessageBox.Show(resp.IsSuccessStatusCode ? "Перенесено в корзину" : "Товар недоступен");
                await LoadAsync();
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.DataContext is FavItem item)
            {
                await Core.http.DeleteAsync($"api/favorites/{item.ProductID}");
                await LoadAsync();
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
    }
}
