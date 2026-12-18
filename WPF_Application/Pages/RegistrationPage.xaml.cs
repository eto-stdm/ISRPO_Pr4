using System;
using System.Net;
using System.Net.Http.Json;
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
using WPF_Application.DTOs;
using WPF_Application.DTOs.Auth;

namespace WPF_Application.Pages
{
    /// <summary>
    /// Логика взаимодействия для RegistrationPage.xaml
    /// </summary>
    public partial class RegistrationPage : Page
    {
        public RegistrationPage()
        {
            InitializeComponent();
        }

        private void BackBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }

        private async void CreateAccountBtn_Click(object sender, RoutedEventArgs e)
        {
            var request_data = new RegisterRequest
            {
                Login = LoginTBox.Text.Trim(),
                Password = FPasswordTBox.Password.Trim(),
                ConfirmPassword = SPasswordTBox.Password.Trim(),
            };

            try 
            {
                var response = await Core.http.PostAsJsonAsync("api/auth/register", request_data);
                if (response.IsSuccessStatusCode) 
                {
                    var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
                    MessageBox.Show("Успешное создание аккаунта");
                    NavigationService.Navigate(new MainPage());
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
                    MessageBox.Show(error.Message);
                }
                else
                {
                    MessageBox.Show($"Ошибка сервера: {(int)response.StatusCode}");
                }
            } 
            catch (Exception ex) 
            {
                MessageBox.Show($"Сервер недоступен: {ex.Message}");
            }
        }
    }
}
