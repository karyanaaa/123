using FinUchetClient.Services;
using System;
using System.Windows;
using System.Windows.Controls;

namespace FinUchetClient.Views
{
    public partial class RegisterWindow : Window
    {
        private readonly ApiService _apiService;
        private readonly AuthService _authService;

        public RegisterWindow()
        {
            InitializeComponent();
            _apiService = new ApiService();
            _authService = new AuthService(_apiService);
        }

        // Добавляем отсутствующие обработчики
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Этот метод нужен для события PasswordChanged
            // Можно оставить пустым или добавить логику
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Этот метод нужен для события PasswordChanged
            // Можно оставить пустым или добавить логику
        }

        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text;
            string password = PasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;

            // Очищаем предыдущие ошибки
            ErrorText.Visibility = Visibility.Collapsed;

            // Валидация
            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("Введите имя пользователя");
                return;
            }

            if (username.Length < 3)
            {
                ShowError("Имя пользователя должно быть не менее 3 символов");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Введите пароль");
                return;
            }

            if (password.Length < 4)
            {
                ShowError("Пароль должен быть не менее 4 символов");
                return;
            }

            if (password != confirmPassword)
            {
                ShowError("Пароли не совпадают");
                return;
            }

            try
            {
                var button = sender as Button;
                button.IsEnabled = false;
                button.Content = "Регистрация...";

                var success = await _apiService.RegisterAsync(username, password);

                if (success)
                {
                    MessageBox.Show("Регистрация успешна! Теперь войдите в систему.",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                    var loginWindow = new LoginWindow(_authService, _apiService);
                    loginWindow.Show();
                    this.Close();
                }
                else
                {
                    ShowError("Ошибка регистрации. Возможно, пользователь уже существует.");
                    button.IsEnabled = true;
                    button.Content = "Зарегистрироваться";
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
                var button = sender as Button;
                button.IsEnabled = true;
                button.Content = "Зарегистрироваться";
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new LoginWindow(_authService, _apiService);
            loginWindow.Show();
            this.Close();
        }
    }
}