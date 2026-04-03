using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FinUchetClient.Models;
using FinUchetClient.Services;
using LiveCharts;
using LiveCharts.Wpf;

namespace FinUchetClient.Views
{
    public partial class StatisticsView : UserControl
    {
        private ApiService _apiService;
        private List<TransactionModel> _transactions;
        private List<CategoryModel> _categories;

        public StatisticsView()
        {
            InitializeComponent();
            _apiService = new ApiService();

            StartDatePicker.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            EndDatePicker.SelectedDate = DateTime.Now;

            _ = LoadData();
        }

        private async Task LoadData()
        {
            try
            {
                var token = ((App)Application.Current).Token;
                if (!string.IsNullOrEmpty(token))
                    _apiService.SetToken(token);

                _transactions = await _apiService.GetTransactionsAsync();
                _categories = await _apiService.GetCategoriesAsync();

                CalculateStats();
                UpdatePieChart();
                UpdateLineChart();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void CalculateStats()
        {
            if (_transactions == null) return;

            var start = StartDatePicker.SelectedDate ?? DateTime.MinValue;
            var end = EndDatePicker.SelectedDate ?? DateTime.MaxValue;

            var filtered = _transactions.Where(t => t.Date >= start && t.Date <= end).ToList();

            var income = filtered.Where(t => t.Type == "income").Sum(t => t.Amount);
            var expense = filtered.Where(t => t.Type == "expense").Sum(t => t.Amount);
            var balance = income - expense;

            TotalIncomeText.Text = $"{income:N2} ₽";
            TotalExpenseText.Text = $"{expense:N2} ₽";
            BalanceText.Text = $"{balance:N2} ₽";

            // Если нет данных, показываем сообщение
            if (filtered.Count == 0)
            {
                MessageBox.Show("Нет данных за выбранный период. Добавьте транзакции на вкладке 'Операции'");
            }
        }

        private void UpdatePieChart()
        {
            if (_transactions == null) return;

            var start = StartDatePicker.SelectedDate ?? DateTime.MinValue;
            var end = EndDatePicker.SelectedDate ?? DateTime.MaxValue;

            var expenseTransactions = _transactions
                .Where(t => t.Type == "expense" && t.Date >= start && t.Date <= end)
                .ToList();

            if (expenseTransactions.Count == 0)
            {
                // Показываем сообщение, что нет данных
                var emptySeries = new SeriesCollection
                {
                    new PieSeries
                    {
                        Title = "Нет данных",
                        Values = new ChartValues<double> { 1 },
                        DataLabels = true,
                        LabelPoint = point => "Нет расходов",
                        Fill = new SolidColorBrush(Color.FromRgb(200, 200, 200))
                    }
                };
                ExpensesPieChart.Series = emptySeries;
                return;
            }

            var categoryTotals = expenseTransactions
                .GroupBy(t => t.CategoryId)
                .Select(g => new
                {
                    CategoryName = _categories?.FirstOrDefault(c => c.Id == g.Key)?.Name ?? "Без категории",
                    Total = g.Sum(t => t.Amount)
                })
                .Where(x => x.Total > 0)
                .OrderByDescending(x => x.Total)
                .ToList();

            var series = new SeriesCollection();
            var colors = new List<Color>
            {
                Color.FromRgb(255, 99, 132), // розовый
                Color.FromRgb(54, 162, 235), // синий
                Color.FromRgb(255, 206, 86), // желтый
                Color.FromRgb(75, 192, 192), // бирюзовый
                Color.FromRgb(153, 102, 255), // фиолетовый
                Color.FromRgb(255, 159, 64), // оранжевый
                Color.FromRgb(199, 199, 199), // серый
                Color.FromRgb(83, 102, 255),
                Color.FromRgb(255, 99, 255)
            };

            double totalExpense = categoryTotals.Sum(x => x.Total);

            for (int i = 0; i < categoryTotals.Count; i++)
            {
                var item = categoryTotals[i];
                double percentage = (item.Total / totalExpense) * 100;

                series.Add(new PieSeries
                {
                    Title = $"{item.CategoryName} ({percentage:F1}%)",
                    Values = new ChartValues<double> { item.Total },
                    DataLabels = true,
                    LabelPoint = point => $"{point.Y:N0} ₽",
                    Fill = new SolidColorBrush(colors[i % colors.Count])
                });
            }

            ExpensesPieChart.Series = series;
            ExpensesPieChart.LegendLocation = LegendLocation.Right;
        }

        private void UpdateLineChart()
        {
            if (_transactions == null) return;

            var start = StartDatePicker.SelectedDate ?? DateTime.MinValue;
            var end = EndDatePicker.SelectedDate ?? DateTime.MaxValue;

            // Получаем все месяцы в диапазоне (максимум 12 месяцев для наглядности)
            var months = new List<DateTime>();
            var currentMonth = new DateTime(start.Year, start.Month, 1);
            var endMonth = new DateTime(end.Year, end.Month, 1);

            // Ограничиваем количество месяцев для читаемости
            while (currentMonth <= endMonth && months.Count < 12)
            {
                months.Add(currentMonth);
                currentMonth = currentMonth.AddMonths(1);
            }

            if (months.Count == 0)
            {
                months.Add(DateTime.Now);
            }

            // Создаем метки месяцев в формате "Мар 2026"
            var monthLabels = months.Select(m => m.ToString("MMM yyyy")).ToList();

            // Рассчитываем доходы и расходы по месяцам
            var incomeValues = new ChartValues<double>();
            var expenseValues = new ChartValues<double>();

            foreach (var month in months)
            {
                var monthStart = month;
                var monthEnd = month.AddMonths(1).AddDays(-1);

                var monthlyIncome = _transactions
                    .Where(t => t.Type == "income" && t.Date >= monthStart && t.Date <= monthEnd)
                    .Sum(t => t.Amount);

                var monthlyExpense = _transactions
                    .Where(t => t.Type == "expense" && t.Date >= monthStart && t.Date <= monthEnd)
                    .Sum(t => t.Amount);

                incomeValues.Add(monthlyIncome);
                expenseValues.Add(monthlyExpense);
            }

            // Если нет данных, показываем пустой график
            if (incomeValues.Sum() == 0 && expenseValues.Sum() == 0)
            {
                IncomeSeries.Values = new ChartValues<double> { 0 };
                ExpenseSeries.Values = new ChartValues<double> { 0 };
            }
            else
            {
                IncomeSeries.Values = incomeValues;
                ExpenseSeries.Values = expenseValues;
            }

            // Настраиваем внешний вид серий
            IncomeSeries.Fill = System.Windows.Media.Brushes.Transparent;
            ExpenseSeries.Fill = System.Windows.Media.Brushes.Transparent;
            IncomeSeries.Stroke = new System.Windows.Media.SolidColorBrush(Color.FromRgb(46, 204, 113));
            ExpenseSeries.Stroke = new System.Windows.Media.SolidColorBrush(Color.FromRgb(231, 76, 60));
            IncomeSeries.StrokeThickness = 3;
            ExpenseSeries.StrokeThickness = 3;
            IncomeSeries.PointGeometry = DefaultGeometries.Circle;
            ExpenseSeries.PointGeometry = DefaultGeometries.Circle;
            IncomeSeries.PointGeometrySize = 8;
            ExpenseSeries.PointGeometrySize = 8;

            // Настраиваем оси X
            IncomeExpenseChart.AxisX.Clear();
            IncomeExpenseChart.AxisX.Add(new Axis
            {
                Title = "Месяц",
                Labels = monthLabels,
                LabelsRotation = 45,
                FontSize = 12,
                Separator = new LiveCharts.Wpf.Separator { Step = 1 }
            });

            // Настраиваем оси Y
            IncomeExpenseChart.AxisY.Clear();
            IncomeExpenseChart.AxisY.Add(new Axis
            {
                Title = "Сумма (₽)",
                LabelFormatter = value => value.ToString("N0"),
                FontSize = 12
            });

            // Добавляем легенду сверху
            IncomeExpenseChart.LegendLocation = LegendLocation.Top;
        }

        private void DateRange_Changed(object sender, SelectionChangedEventArgs e)
        {
            CalculateStats();
            UpdatePieChart();
            UpdateLineChart();
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadData();
        }
    }
}