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
        private bool _isInitializing = true;

        public MainPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateUserInterface();
            await LoadDataAsync();
        }

        // Настройка интерфейса в зависимости от роли и авторизации
        private void UpdateUserInterface()
        {
            bool isAuthorized = !string.IsNullOrEmpty(Core.Token);

            if (isAuthorized)
            {
                UserStatusTBlock.Text = string.Format("Вы: {0} ({1})", Core.Login, Core.Role);
                FavoritesBtn.Visibility = Visibility.Visible;
                CartBtn.Visibility = Visibility.Visible;
                OrdersBtn.Visibility = Visibility.Visible;
                AdminBtn.Visibility = (Core.Role == "Admin") ? Visibility.Visible : Visibility.Collapsed;
                AuthActionBtn.Content = "Выйти";
            }
            else
            {
                UserStatusTBlock.Text = "Гость";
                FavoritesBtn.Visibility = Visibility.Collapsed;
                CartBtn.Visibility = Visibility.Collapsed;
                OrdersBtn.Visibility = Visibility.Collapsed;
                AdminBtn.Visibility = Visibility.Collapsed;
                AuthActionBtn.Content = "Войти";
            }
        }

        private async System.Threading.Tasks.Task LoadDataAsync()
        {
            _isInitializing = true;
            try
            {
                // 1. Загружаем товары
                _allProducts = await Core.http.GetFromJsonAsync<List<ProductDto>>("api/products") ?? new List<ProductDto>();

                // 2. Загружаем категории для фильтра
                List<CategoryDto> categories = null;
                try
                {
                    var resp = await Core.http.GetAsync("api/categories");
                    if (resp.IsSuccessStatusCode)
                    {
                        categories = await resp.Content.ReadFromJsonAsync<List<CategoryDto>>();
                    }
                }
                catch { }

                if (categories == null || categories.Count == 0)
                {
                    categories = _allProducts
                        .GroupBy(p => new { p.CategoryId, p.CategoryName })
                        .Select(g => new CategoryDto { Id = g.Key.CategoryId, Name = g.Key.CategoryName })
                        .ToList();
                }

                categories.Insert(0, new CategoryDto { Id = 0, Name = "Все категории" });
                CategoryCBox.ItemsSource = categories;
                CategoryCBox.SelectedIndex = 0;

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки каталога: " + ex.Message);
            }
            finally
            {
                _isInitializing = false;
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
            {
                filtered = filtered.Where(p => p.Name != null && p.Name.ToLower().Contains(search));
            }

            // Фильтр по категории
            if (CategoryCBox.SelectedValue is int && (int)CategoryCBox.SelectedValue > 0)
            {
                int catId = (int)CategoryCBox.SelectedValue;
                filtered = filtered.Where(p => p.CategoryId == catId);
            }

            // Фильтр "Цена от"
            decimal priceFrom;
            if (decimal.TryParse(PriceFromTBox.Text, out priceFrom))
            {
                filtered = filtered.Where(p => p.Price >= priceFrom);
            }

            // Фильтр "Цена до"
            decimal priceTo;
            if (decimal.TryParse(PriceToTBox.Text, out priceTo))
            {
                filtered = filtered.Where(p => p.Price <= priceTo);
            }

            // Настройка разделения по категориям
            var view = new ListCollectionView(filtered.ToList());
            view.GroupDescriptions.Add(new PropertyGroupDescription("CategoryName"));
            MainListBox.ItemsSource = view;
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_isInitializing) return;
            ApplyFilters();
        }

        private void ResetFiltersBtn_Click(object sender, RoutedEventArgs e)
        {
            _isInitializing = true;
            SearchTBox.Clear();
            PriceFromTBox.Clear();
            PriceToTBox.Clear();
            if (CategoryCBox.Items.Count > 0)
                CategoryCBox.SelectedIndex = 0;
            _isInitializing = false;

            ApplyFilters();
        }

        private async void AddToCartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(Core.Token))
            {
                MessageBox.Show("Для добавления товаров в корзину необходимо войти в аккаунт.");
                NavigationService.Navigate(new AuthPage());
                return;
            }

            Button btn = sender as Button;
            ProductDto product = btn != null ? btn.DataContext as ProductDto : null;
            if (product == null) return;

            try
            {
                var payload = new { ProductID = product.Id, Quantity = 1 };
                var response = await Core.http.PostAsJsonAsync("api/cart", payload);
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show(string.Format("Товар «{0}» добавлен в корзину!", product.Name));
                }
                else
                {
                    var err = await response.Content.ReadFromJsonAsync<DTOs.ErrorResponse>();
                    MessageBox.Show(err != null && !string.IsNullOrEmpty(err.Message)
                        ? err.Message
                        : "Не удалось добавить товар в корзину.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private async void AddToFavBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(Core.Token))
            {
                MessageBox.Show("Для добавления в избранное необходимо войти в аккаунт.");
                NavigationService.Navigate(new AuthPage());
                return;
            }

            Button btn = sender as Button;
            ProductDto product = btn != null ? btn.DataContext as ProductDto : null;
            if (product == null) return;

            try
            {
                var response = await Core.http.PostAsync("api/favorites/" + product.Id, null);
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show(string.Format("Товар «{0}» добавлен в избранное!", product.Name));
                }
                else
                {
                    var err = await response.Content.ReadFromJsonAsync<DTOs.ErrorResponse>();
                    MessageBox.Show(err != null && !string.IsNullOrEmpty(err.Message)
                        ? err.Message
                        : "Товар уже в избранном или произошла ошибка.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void DetailsBtn_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            ProductDto product = btn != null ? btn.DataContext as ProductDto : null;
            if (product != null)
            {
                NavigationService.Navigate(new ProductsDetailsPage(product));
            }
        }

        private void AuthActionBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(Core.Token))
            {
                Core.ClearAuth();
                UpdateUserInterface();
                MessageBox.Show("Вы вышли из аккаунта.");
            }
            else
            {
                NavigationService.Navigate(new AuthPage());
            }
        }

        private void FavoritesBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new FavoritesPage());
        }

        private void CartBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new CartPage());
        }

        private void OrdersBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage());
        }

        private void AdminBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new AdminPage());
        }
    }
}
