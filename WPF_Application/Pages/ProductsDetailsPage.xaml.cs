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
using WPF_Application.DTOs.Reviews;

namespace WPF_Application.Pages
{
    /// <summary>
    /// Логика взаимодействия для ProductsDetailsPage.xaml
    /// </summary>
    public partial class ProductsDetailsPage : Page
    {
        private ProductDto _product;
        public ProductsDetailsPage(ProductDto product)
        {
            InitializeComponent();
            _product = product;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            TitleTBlock.Text = $"{_product.Name} — {_product.Price} ₽";
            InfoTBlock.Text = $"Категория: {_product.CategoryName} | На складе: {_product.StockCount} шт. | Оценка: {_product.AverageRating:F1}★ ({_product.ReviewsCount}) | Доступен: {(_product.IsAvailable ? "Да" : "Нет")}";
            DescTBlock.Text = _product.Description;
            AddReviewPanel.Visibility = string.IsNullOrEmpty(Core.Token) ? Visibility.Collapsed : Visibility.Visible;
            await LoadReviewsAsync();
        }

        private async System.Threading.Tasks.Task LoadReviewsAsync()
        {
            var list = await Core.http.GetFromJsonAsync<List<ReviewDto>>($"api/products/{_product.Id}/reviews") ?? new List<ReviewDto>();
            ReviewsList.ItemsSource = list;
            ReviewsList.DisplayMemberPath = "Comment";
        }

        private async void AddReview_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(RatingTBox.Text, out int rating) || rating < 1 || rating > 5)
            {
                MessageBox.Show("Оценка от 1 до 5");
                return;
            }
            var resp = await Core.http.PostAsJsonAsync($"api/products/{_product.Id}/reviews",
                new CreateReviewRequest { Rating = rating, Comment = CommentTBox.Text.Trim() });
            if (resp.IsSuccessStatusCode)
            {
                CommentTBox.Clear();
                await LoadReviewsAsync();
            }
            else MessageBox.Show("Ошибка при отправке отзыва");
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
    }
}
