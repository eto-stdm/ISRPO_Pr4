using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WPF_Application.DTOs.Orders;
using WPF_Application.DTOs.PickupPoints;
using WPF_Application.DTOs.Products;

namespace WPF_Application.Pages
{
    public partial class AdminPage : Page
    {
        public AdminPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
            await LoadProductsAsync();
            await LoadPointsAsync();
            await LoadOrdersAsync();

            var statuses = await Core.http.GetFromJsonAsync<List<StatusDto>>("api/order-statuses");
            StatusCBox.ItemsSource = statuses ?? new List<StatusDto>();
        }

        private async Task LoadCategoriesAsync()
        {
            var cats = await Core.http.GetFromJsonAsync<List<CategoryDto>>("api/categories");
            if (cats == null) cats = new List<CategoryDto>();
            AdminCategoriesList.ItemsSource = cats;
            PCategoryCBox.ItemsSource = cats;
        }

        private async Task LoadProductsAsync()
        {
            var products = await Core.http.GetFromJsonAsync<List<ProductDto>>("api/products");
            AdminProductsList.ItemsSource = products ?? new List<ProductDto>();
        }

        private async Task LoadPointsAsync()
        {
            var points = await Core.http.GetFromJsonAsync<List<PickupPointDto>>("api/pickup-points");
            AdminPointsList.ItemsSource = points ?? new List<PickupPointDto>();
        }

        private async Task LoadOrdersAsync()
        {
            var orders = await Core.http.GetFromJsonAsync<List<OrderShortDto>>("api/admin/orders");
            AdminOrdersList.ItemsSource = orders ?? new List<OrderShortDto>();
        }

        // --- ТОВАРЫ ---
        private void Product_Selected(object sender, SelectionChangedEventArgs e)
        {
            var p = AdminProductsList.SelectedItem as ProductDto;
            if (p != null)
            {
                PNameTBox.Text = p.Name;
                PPriceTBox.Text = p.Price.ToString();
                PDescTBox.Text = p.Description;
                PCategoryCBox.SelectedValue = p.CategoryId;
                PImageTBox.Text = p.ImagePath;
                PStockTBox.Text = p.StockCount.ToString();
                PPackageTBox.Text = p.PackageQuantity.HasValue ? p.PackageQuantity.Value.ToString() : "";
                PAvailableCBox.IsChecked = p.IsAvailable;
            }
        }

        private async void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            var req = ReadProductRequest();
            if (req == null) return;

            var resp = await Core.http.PostAsJsonAsync("api/products", req);
            if (resp.IsSuccessStatusCode)
            {
                await LoadProductsAsync();
            }
            else
            {
                MessageBox.Show("Ошибка добавления товара");
            }
        }

        private async void UpdateProduct_Click(object sender, RoutedEventArgs e)
        {
            var p = AdminProductsList.SelectedItem as ProductDto;
            if (p == null) return;

            var req = ReadProductRequest();
            if (req == null) return;

            var resp = await Core.http.PutAsJsonAsync(string.Format("api/products/{0}", p.Id), req);
            if (resp.IsSuccessStatusCode)
            {
                await LoadProductsAsync();
            }
            else
            {
                MessageBox.Show("Ошибка обновления");
            }
        }

        private CreateProductRequest ReadProductRequest()
        {
            decimal price;
            int stock;
            int catId;

            if (!decimal.TryParse(PPriceTBox.Text, out price) ||
                !int.TryParse(PStockTBox.Text, out stock) ||
                !(PCategoryCBox.SelectedValue is int))
            {
                MessageBox.Show("Проверьте цену, склад и категорию");
                return null;
            }

            catId = (int)PCategoryCBox.SelectedValue;

            int? package = null;
            int pq;
            if (int.TryParse(PPackageTBox.Text, out pq))
                package = pq;

            return new CreateProductRequest(
                PNameTBox.Text.Trim(),
                price,
                PDescTBox.Text.Trim(),
                catId,
                PImageTBox.Text.Trim(),
                stock,
                package,
                PAvailableCBox.IsChecked == true);
        }

        // --- КАТЕГОРИИ ---
        private void Category_Selected(object sender, SelectionChangedEventArgs e)
        {
            var c = AdminCategoriesList.SelectedItem as CategoryDto;
            if (c != null) CatNameTBox.Text = c.Name;
        }

        private async void AddCategory_Click(object sender, RoutedEventArgs e)
        {
            var resp = await Core.http.PostAsJsonAsync("api/categories", new { Name = CatNameTBox.Text.Trim() });
            if (resp.IsSuccessStatusCode) await LoadCategoriesAsync();
        }

        private async void UpdateCategory_Click(object sender, RoutedEventArgs e)
        {
            var c = AdminCategoriesList.SelectedItem as CategoryDto;
            if (c == null) return;

            var resp = await Core.http.PutAsJsonAsync(string.Format("api/categories/{0}", c.Id), new { Name = CatNameTBox.Text.Trim() });
            if (resp.IsSuccessStatusCode) await LoadCategoriesAsync();
        }

        // --- ПВЗ ---
        private void Point_Selected(object sender, SelectionChangedEventArgs e)
        {
            var p = AdminPointsList.SelectedItem as PickupPointDto;
            if (p != null)
            {
                PointNameTBox.Text = p.Name;
                PointAddressTBox.Text = p.Address;
            }
        }

        private async void AddPoint_Click(object sender, RoutedEventArgs e)
        {
            var resp = await Core.http.PostAsJsonAsync("api/pickup-points",
                new { Name = PointNameTBox.Text.Trim(), Address = PointAddressTBox.Text.Trim() });
            if (resp.IsSuccessStatusCode) await LoadPointsAsync();
        }

        private async void UpdatePoint_Click(object sender, RoutedEventArgs e)
        {
            var p = AdminPointsList.SelectedItem as PickupPointDto;
            if (p == null) return;

            var resp = await Core.http.PutAsJsonAsync(string.Format("api/pickup-points/{0}", p.Id),
                new { Name = PointNameTBox.Text.Trim(), Address = PointAddressTBox.Text.Trim() });
            if (resp.IsSuccessStatusCode) await LoadPointsAsync();
        }

        private async void DeletePoint_Click(object sender, RoutedEventArgs e)
        {
            var p = AdminPointsList.SelectedItem as PickupPointDto;
            if (p == null) return;

            await Core.http.DeleteAsync(string.Format("api/pickup-points/{0}", p.Id));
            await LoadPointsAsync();
        }

        // --- ЗАКАЗЫ ---
        private async void UpdateOrderStatus_Click(object sender, RoutedEventArgs e)
        {
            var o = AdminOrdersList.SelectedItem as OrderShortDto;
            if (o == null || !(StatusCBox.SelectedValue is int))
            {
                MessageBox.Show("Выберите заказ и статус");
                return;
            }

            int stId = (int)StatusCBox.SelectedValue;
            var resp = await Core.http.PutAsJsonAsync(string.Format("api/admin/orders/{0}/status", o.Id), new { StatusId = stId });
            if (resp.IsSuccessStatusCode)
                await LoadOrdersAsync();
            else
                MessageBox.Show("Ошибка смены статуса");
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}