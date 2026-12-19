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
    /// Логика взаимодействия для AuthPage.xaml
    /// </summary>
    public partial class AuthPage : Page
    {
        public AuthPage()
        {
            InitializeComponent();
        }

        private async void EntryBtn_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTBox.Text.Trim();
            string password = PasswordTBox.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }

            var requestData = new LoginRequest
            {
                Login = login,
                Password = password
            };

            try
            {
                var response = await Core.http.PostAsJsonAsync("api/auth/login", requestData);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
                    if (result != null && !string.IsNullOrEmpty(result.AccessToken))
                    {
                        Core.SetAuth(result.AccessToken);

                        var profile = await Core.http.GetFromJsonAsync<UserProfileResponse>("api/me");
                        if (profile != null)
                        {
                            Core.Login = profile.Login;
                            Core.Role = profile.Role;
                        }

                        MessageBox.Show("Успешный вход!");
                        NavigationService.Navigate(new MainPage());
                    }
                }
                else if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    MessageBox.Show("Неверный логин или пароль");
                }
                else
                {
                    var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
                    MessageBox.Show(error != null ? error.Message : "Ошибка входа");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}");
            }
        }

        private void EntryGuestBtn_Click(object sender, RoutedEventArgs e)
        {
            Core.ClearAuth();
            NavigationService.Navigate(new MainPage());
        }

        private void CreateAccountBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new RegistrationPage());
        }
    }
}
