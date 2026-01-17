using System.Windows;
using System.Windows.Controls;
using TicketTracker.Models;
using TicketTracker.ViewModels;

namespace TicketTracker
{
    public partial class MainWindow : Window
    {
        public MainViewModel ViewModel { get; } = new MainViewModel();

        public MainWindow()
        {
            InitializeComponent();
            this.DataContext = ViewModel;
        }

        private void BtnAdicionar_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.AdicionarNovoBloco();
        }

        private void BtnExcluirHistorico_Click(object sender, RoutedEventArgs e)
        {
            var botao = sender as Button;
            if (botao?.DataContext is Ticket ticketParaExcluir)
            {
                ViewModel.ExcluirDoHistorico(ticketParaExcluir);
            }
        }

        private void RadioButton_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void RadioButton_Checked_1(object sender, RoutedEventArgs e)
        {

        }
    }
}