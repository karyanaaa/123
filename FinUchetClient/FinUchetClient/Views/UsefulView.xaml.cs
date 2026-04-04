using System;
using System.Windows;
using System.Windows.Controls;

namespace FinUchetClient.Views
{
    public partial class UsefulView : UserControl
    {
        public UsefulView()
        {
            InitializeComponent();
        }

        private void CalculateSavings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                double monthly = double.Parse(MonthlyAmountBox.Text);
                int months = int.Parse(MonthsBox.Text);
                double total = monthly * months;
                SavingsResult.Text = $"💰 Через {months} месяцев вы накопите: {total:N0} ₽";
            }
            catch
            {
                SavingsResult.Text = "❌ Введите корректные числа";
            }
        }
    }
}