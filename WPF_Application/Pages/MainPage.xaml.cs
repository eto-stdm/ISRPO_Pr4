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
using WPF_Application.DTOs.Products;

namespace WPF_Application.Pages
{
    /// <summary>
    /// Логика взаимодействия для MainPage.xaml
    /// </summary>
    public partial class MainPage : Page
    {
        private List<ProductDto> _allProducts = new List<ProductDto>();

        public MainPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateUserInterface();
            await LoadDataAsync();
        }

        // Настройка интерфейса
        private void UpdateUserInterface()
        {
            bool isAuthorized = !string.IsNullOrEmpty(Core.Token);

            if (isAuthorized)
            {
                UserStatusTBlock.Text = "Авторизован";
                CartBtn.Visibility = Visibility.Visible;
                OrdersBtn.Visibility = Visibility.Visible;
                AuthActionBtn.Content = "Выйти";
            }
            else
            {
                UserStatusTBlock.Text = "Гость";
                CartBtn.Visibility = Visibility.Collapsed;
                OrdersBtn.Visibility = Visibility.Collapsed;
                AuthActionBtn.Content = "Войти";
            }
        }

        private async System.Threading.Tasks.Task LoadDataAsync()
        {
            try
            {
                // 1. Загружаем категории для фильтра
                var categories = await Core.http.GetFromJsonAsync<List<CategoryDto>>("api/categories") ?? new List<CategoryDto>();
                categories.Insert(0, new CategoryDto { Id = 0, Name = "Все категории" });
                CategoryCBox.ItemsSource = categories;
                CategoryCBox.SelectedIndex = 0;

                // 2. Загружаем товары
                _allProducts = await Core.http.GetFromJsonAsync<List<ProductDto>>("api/products") ?? new List<ProductDto>();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки каталога: {ex.Message}");
            }
        }

        // Поиск и фильтрация по названию, категории и цене + группировка по категориям
        private void ApplyFilters()
        {
            if (_allProducts == null) return;

            IEnumerable<ProductDto> filtered = _allProducts;

            // Поиск по названию
            string search = SearchTBox.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
                filtered = filtered.Where(p => p.Name.ToLower().Contains(search));

            // Фильтр по категории
            if (CategoryCBox.SelectedValue is int catId && catId > 0)
                filtered = filtered.Where(p => p.CategoryId == catId);

            // Фильтр "Цена от"
            if (decimal.TryParse(PriceFromTBox.Text, out decimal priceFrom))
                filtered = filtered.Where(p => p.Price >= priceFrom);

            // Фильтр "Цена до"
            if (decimal.TryParse(PriceToTBox.Text, out decimal priceTo))
                filtered = filtered.Where(p => p.Price <= priceTo);

            // Настройка разделения по категориям
            var view = new ListCollectionView(filtered.ToList());
            view.GroupDescriptions.Add(new PropertyGroupDescription("CategoryName"));
            MainListBox.ItemsSource = view;
        }

        private void Filter_Changed(object sender, EventArgs e) => ApplyFilters();

        private void ResetFiltersBtn_Click(object sender, RoutedEventArgs e)
        {
            SearchTBox.Clear();
            PriceFromTBox.Clear();
            PriceToTBox.Clear();
            CategoryCBox.SelectedIndex = 0;
        }

        private async void AddToCartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(Core.Token))
            {
                MessageBox.Show("Для добавления товаров в корзину необходимо войти в аккаунт.");
                NavigationService.Navigate(new AuthPage());
                return;
            }

            if ((sender as Button)?.DataContext is ProductDto product)
            {
                try
                {
                    var response = await Core.http.PostAsJsonAsync("api/cart", new { ProductID = product.Id, Quantity = 1 });
                    if (response.IsSuccessStatusCode)
                        MessageBox.Show($"Товар «{product.Name}» добавлен в корзину!");
                    else
                        MessageBox.Show("Не удалось добавить товар в корзину.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}");
                }
            }
        }

        private void AuthActionBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(Core.Token))
            {
                Core.Token = null;
                Core.http.DefaultRequestHeaders.Authorization = null;
                UpdateUserInterface();
            }
            else
            {
                NavigationService.Navigate(new AuthPage());
            }
        }

        private void CartBtn_Click(object sender, RoutedEventArgs e)
        {
            // NavigationService.Navigate(new CartPage());
        }

        private void OrdersBtn_Click(object sender, RoutedEventArgs e)
        {
            // NavigationService.Navigate(new OrdersPage());
        }
    }
}
