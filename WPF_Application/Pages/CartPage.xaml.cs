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
using WPF_Application.DTOs;
using WPF_Application.DTOs.Cart;
using WPF_Application.DTOs.Orders;
using WPF_Application.DTOs.PickupPoints;

namespace WPF_Application.Pages
{
    /// <summary>
    /// Логика взаимодействия для CartPage.xaml
    /// </summary>
    public partial class CartPage : Page
    {
        public CartPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var deliveries = await Core.http.GetFromJsonAsync<List<DeliveryTypeDto>>("api/delivery-types");
                if (deliveries == null) deliveries = new List<DeliveryTypeDto>();
                DeliveryCBox.ItemsSource = deliveries;

                var points = await Core.http.GetFromJsonAsync<List<PickupPointDto>>("api/pickup-points");
                if (points == null) points = new List<PickupPointDto>();
                PickupCBox.ItemsSource = points;

                await LoadCartAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки корзины: " + ex.Message);
            }
        }

        private async System.Threading.Tasks.Task LoadCartAsync()
        {
            try
            {
                var cart = await Core.http.GetFromJsonAsync<CartResponse>("api/cart");
                if (cart == null) return;

                if (cart.Items == null)
                    cart.Items = new List<CartItemDto>();

                CartList.ItemsSource = cart.Items;
                TotalTBlock.Text = string.Format("Итого: {0} ₽{1}",
                    cart.TotalSum,
                    cart.TotalSum < 600 ? " (до 600 ₽ доступен только ПВЗ)" : "");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка получения корзины: " + ex.Message);
            }
        }

        private void Delivery_Changed(object sender, SelectionChangedEventArgs e)
        {
            var d = DeliveryCBox.SelectedItem as DeliveryTypeDto;
            if (d != null)
            {
                bool isPvz = d.Name == "ПВЗ";
                PickupCBox.IsEnabled = isPvz;
                AddressTBox.IsEnabled = !isPvz;
            }
        }

        private async void UpdateQty_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var item = btn != null ? btn.DataContext as CartItemDto : null;
            if (item == null) return;

            var fe = sender as FrameworkElement;
            var sp = fe != null ? fe.Parent as StackPanel : null;
            var tb = sp != null ? sp.Children.OfType<TextBox>().FirstOrDefault() : null;

            int qty;
            if (tb != null && int.TryParse(tb.Text, out qty) && qty > 0)
            {
                var resp = await Core.http.PutAsync(string.Format("api/cart/{0}?quantity={1}", item.ProductID, qty), null);
                if (!resp.IsSuccessStatusCode)
                {
                    var err = await resp.Content.ReadFromJsonAsync<ErrorResponse>();
                    MessageBox.Show(err != null && !string.IsNullOrEmpty(err.Message)
                        ? err.Message
                        : "Недостаточно товара на складе");
                }
                await LoadCartAsync();
            }
            else
            {
                MessageBox.Show("Введите корректное количество (больше 0)");
            }
        }

        private async void DeleteItem_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var item = btn != null ? btn.DataContext as CartItemDto : null;
            if (item == null) return;

            var resp = await Core.http.DeleteAsync(string.Format("api/cart/{0}", item.ProductID));
            if (resp.IsSuccessStatusCode)
                await LoadCartAsync();
            else
                MessageBox.Show("Не удалось удалить товар");
        }

        private async void Checkout_Click(object sender, RoutedEventArgs e)
        {
            if (!(DeliveryCBox.SelectedValue is int))
            {
                MessageBox.Show("Выберите способ получения");
                return;
            }

            int deliveryId = (int)DeliveryCBox.SelectedValue;

            int? pickupPointId = null;
            if (PickupCBox.SelectedValue != null)
            {
                pickupPointId = Convert.ToInt32(PickupCBox.SelectedValue);
            }

            var req = new OrderCheckoutRequest
            {
                DeliveryTypeId = deliveryId,
                PickupPointId = pickupPointId,
                DeliveryAddress = AddressTBox.Text.Trim()
            };

            try
            {
                var resp = await Core.http.PostAsJsonAsync("api/orders/checkout-cart", req);
                if (resp.IsSuccessStatusCode)
                {
                    MessageBox.Show("Заказ оформлен!");
                    NavigationService.Navigate(new OrdersPage());
                }
                else
                {
                    var err = await resp.Content.ReadFromJsonAsync<ErrorResponse>();
                    MessageBox.Show(err != null && !string.IsNullOrEmpty(err.Message)
                        ? err.Message
                        : "Ошибка оформления заказа");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка отправки заказа: " + ex.Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }
    }
}   