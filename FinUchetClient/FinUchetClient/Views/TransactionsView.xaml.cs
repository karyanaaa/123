using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using FinUchetClient.Models;
using FinUchetClient.Services;

namespace FinUchetClient.Views
{
    public partial class TransactionsView : UserControl
    {
        private ApiService _apiService;
        private List<TransactionModel> _allTransactions;
        private List<CategoryModel> _categories;

        public TransactionsView()
        {
            InitializeComponent();
            _apiService = new ApiService();
            _ = LoadData();
        }

        private async Task LoadData()
        {
            try
            {
                // Получаем токен из App
                var token = ((App)Application.Current).Token;
                if (!string.IsNullOrEmpty(token))
                {
                    _apiService.SetToken(token);
                }
                else
                {
                    MessageBox.Show("Ошибка: не найден токен авторизации");
                    return;
                }

                _allTransactions = await _apiService.GetTransactionsAsync();
                _categories = await _apiService.GetCategoriesAsync();

                // Загружаем категории в выпадающий список
                NewCategoryBox.ItemsSource = _categories;
                NewCategoryBox.DisplayMemberPath = "Name";
                if (_categories != null && _categories.Count > 0)
                    NewCategoryBox.SelectedIndex = 0;

                UpdateGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void UpdateGrid()
        {
            if (_allTransactions == null) return;

            var filtered = _allTransactions.AsEnumerable();

            // Поиск
            if (!string.IsNullOrWhiteSpace(SearchBox.Text))
                filtered = filtered.Where(t => t.Description != null && t.Description.ToLower().Contains(SearchBox.Text.ToLower()));

            // Фильтр по дате
            if (DateFromPicker.SelectedDate.HasValue)
                filtered = filtered.Where(t => t.Date >= DateFromPicker.SelectedDate.Value);
            if (DateToPicker.SelectedDate.HasValue)
                filtered = filtered.Where(t => t.Date <= DateToPicker.SelectedDate.Value);

            // Фильтр по типу
            if (TypeFilterBox.SelectedItem is ComboBoxItem item && item.Content.ToString() != "Все")
            {
                string typeDisplay = item.Content.ToString();
                filtered = filtered.Where(t => t.TypeDisplay == typeDisplay);
            }

            TransactionsGrid.ItemsSource = filtered.OrderByDescending(t => t.Date).ToList();
        }

        private async void AddTransaction_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверяем токен
                var token = ((App)Application.Current).Token;
                System.Diagnostics.Debug.WriteLine($"Token from App: {token}");

                if (string.IsNullOrEmpty(token))
                {
                    MessageBox.Show("Ошибка: вы не авторизованы. Пожалуйста, войдите заново.");
                    return;
                }
                _apiService.SetToken(token);

                // Проверяем сумму
                if (!double.TryParse(NewAmountBox.Text, out double amount) || amount <= 0)
                {
                    MessageBox.Show("Введите корректную сумму");
                    return;
                }

                // Проверяем категорию
                if (NewCategoryBox.SelectedItem == null)
                {
                    MessageBox.Show("Выберите категорию. Сначала добавьте категории на вкладке 'Категории'");
                    return;
                }

                var selectedCategory = NewCategoryBox.SelectedItem as CategoryModel;
                if (selectedCategory == null)
                {
                    MessageBox.Show("Ошибка выбора категории");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"Adding transaction: Amount={amount}, Category={selectedCategory.Name}, Type={((ComboBoxItem)NewTypeBox.SelectedItem).Content}");

                // Создаем транзакцию
                var transaction = new TransactionModel
                {
                    Amount = amount,
                    Description = NewDescriptionBox.Text,
                    Type = ((ComboBoxItem)NewTypeBox.SelectedItem).Content.ToString() == "Доход" ? "income" : "expense",
                    CategoryId = selectedCategory.Id,
                    CategoryName = selectedCategory.Name,
                    Date = DateTime.Now
                };

                var success = await _apiService.AddTransactionAsync(transaction);
                System.Diagnostics.Debug.WriteLine($"AddTransaction result: {success}");

                if (success)
                {
                    await LoadData();
                    MessageBox.Show("Операция добавлена!");

                    NewAmountBox.Text = "0";
                    NewDescriptionBox.Text = "";
                }
                else
                {
                    MessageBox.Show("Ошибка добавления операции. Проверьте подключение к серверу.");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.Message}");
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private async void DeleteTransaction_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                if (button?.Tag == null) return;

                int id = (int)button.Tag;

                var result = MessageBox.Show("Удалить операцию?", "Подтверждение", MessageBoxButton.YesNo);
                if (result == MessageBoxResult.Yes)
                {
                    var success = await _apiService.DeleteTransactionAsync(id);
                    if (success)
                        await LoadData();
                    else
                        MessageBox.Show("Ошибка удаления");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateGrid();
        private void DateFilter_Changed(object sender, SelectionChangedEventArgs e) => UpdateGrid();
        private void TypeFilter_Changed(object sender, SelectionChangedEventArgs e) => UpdateGrid();

        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            DateFromPicker.SelectedDate = null;
            DateToPicker.SelectedDate = null;
            TypeFilterBox.SelectedIndex = 0;
            UpdateGrid();
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadData();
    }
}