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

            // Устанавливаем сегодняшнюю дату в DatePicker
            NewDatePicker.SelectedDate = DateTime.Now;

            _ = LoadData();
        }

        private async Task LoadData()
        {
            try
            {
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
                string filterText = item.Content.ToString();
                if (filterText.Contains("Доход"))
                    filtered = filtered.Where(t => t.Type == "income");
                else if (filterText.Contains("Расход"))
                    filtered = filtered.Where(t => t.Type == "expense");
            }

            var filteredList = filtered.OrderByDescending(t => t.Date).ToList();

            // Создаем отображаемый список
            var displayList = filteredList.Select(t => new
            {
                t.Id,
                t.Date,
                t.Description,
                t.CategoryName,
                TypeDisplay = t.Type == "income" ? "💰 Доход" : "💸 Расход",
                AmountDisplay = t.Type == "income" ? $"+{t.Amount:F2} ₽" : $"-{t.Amount:F2} ₽",
                t.Amount
            }).ToList();

            TransactionsGrid.ItemsSource = displayList;

            // Обновляем счетчик
            CountTextBlock.Text = $"📊 Всего операций: {filteredList.Count}";
        }

        private async void AddTransaction_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверяем токен
                var token = ((App)Application.Current).Token;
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

                // Получаем выбранную дату
                DateTime selectedDate = NewDatePicker.SelectedDate ?? DateTime.Now;

                // Определяем тип
                string selectedType = ((ComboBoxItem)NewTypeBox.SelectedItem).Content.ToString();
                string transactionType = selectedType.Contains("Доход") ? "income" : "expense";

                // Создаем транзакцию
                var transaction = new TransactionModel
                {
                    Amount = amount,
                    Description = NewDescriptionBox.Text,
                    Type = transactionType,
                    CategoryId = selectedCategory.Id,
                    CategoryName = selectedCategory.Name,
                    Date = selectedDate
                };

                var success = await _apiService.AddTransactionAsync(transaction);
                if (success)
                {
                    await LoadData();
                    MessageBox.Show("Операция добавлена!");

                    NewAmountBox.Text = "0";
                    NewDescriptionBox.Text = "";
                    NewDatePicker.SelectedDate = DateTime.Now;
                }
                else
                {
                    MessageBox.Show("Ошибка добавления операции. Проверьте подключение к серверу.");
                }
            }
            catch (Exception ex)
            {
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

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            // Очищаем фильтры и обновляем данные
            SearchBox.Text = "";
            DateFromPicker.SelectedDate = null;
            DateToPicker.SelectedDate = null;
            TypeFilterBox.SelectedIndex = 0;

            await LoadData();

            MessageBox.Show("Данные успешно обновлены!", "Обновление", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}