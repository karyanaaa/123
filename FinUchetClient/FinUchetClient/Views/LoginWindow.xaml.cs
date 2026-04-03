using FinUchetClient.Services;
using System.Windows;
using System.Windows.Controls;

namespace FinUchetClient.Views
{
    public partial class LoginWindow : Window
    {
        private readonly ApiService _apiService;
        private readonly AuthService _authService;

        public LoginWindow(AuthService authService, ApiService apiService)
        {
            InitializeComponent();
            _authService = authService;
            _apiService = apiService;
        }

        private void UsernameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Логин меняется
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Пароль меняется
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            ErrorTextBlock.Visibility = Visibility.Collapsed;
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            string username = UsernameTextBox.Text;
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Введите логин и пароль");
                return;
            }

            try
            {
                var token = await _apiService.LoginAsync(username, password);
                System.Diagnostics.Debug.WriteLine($"Login response token: {(token != null ? "получен" : "null")}");

                if (!string.IsNullOrEmpty(token))
                {
                    // Сохраняем токен в приложении
                    ((App)Application.Current).Token = token;
                    System.Diagnostics.Debug.WriteLine($"Token saved to App: {((App)Application.Current).Token?.Substring(0, 20)}...");

                    _apiService.SetToken(token);
                    await _authService.LoginAsync(username, password);

                    var mainWindow = new MainWindow(_apiService, _authService);
                    mainWindow.Show();
                    this.Close();
                }
                else
                {
                    ShowError("Неверный логин или пароль");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Login error: {ex.Message}");
                ShowError($"Ошибка подключения к серверу: {ex.Message}");
            }
        }

        private void RegisterHyperlink_Click(object sender, RoutedEventArgs e)
        {
            var registerWindow = new RegisterWindow();
            registerWindow.ShowDialog();
        }
    }
}