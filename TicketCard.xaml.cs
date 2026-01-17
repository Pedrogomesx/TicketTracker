using System.Windows;
using System.Windows.Controls;
using TicketTracker.ViewModels;

namespace TicketTracker
{
    // A palavra 'partial' é OBRIGATÓRIA para funcionar com o XAML
    public partial class TicketCard : UserControl
    {
        public TicketCard()
        {
            InitializeComponent(); // Agora ele deve ser reconhecido
        }

        // --- Eventos dos Botões ---

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is TicketTimerViewModel vm)
            {
                vm.AlternarPausePlay();
            }
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is TicketTimerViewModel vm)
            {
                vm.AcionarFinalizar();
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is TicketTimerViewModel vm)
            {
                vm.AcionarExcluir();
            }
        }

        private void BtnOverlay_Click(object sender, RoutedEventArgs e)
        {
            // Lógica do Overlay (Janela Flutuante)
            if (DataContext is TicketTimerViewModel vm)
            {
                // 1. Verifica se já existe janela ativa para este ticket
                if (vm.JanelaAtiva != null)
                {
                    vm.JanelaAtiva.Activate();
                    if (vm.JanelaAtiva.WindowState == WindowState.Minimized)
                        vm.JanelaAtiva.WindowState = WindowState.Normal;
                    return;
                }

                // 2. Se não, cria nova
                int index = 0;
                if (Application.Current.MainWindow.DataContext is MainViewModel mainVM)
                {
                    index = mainVM.BlocosAtivos.IndexOf(vm);
                    if (index < 0) index = 0;
                }

                var overlay = new OverlayWindow(vm, index);
                overlay.Show();

                // Minimiza a principal
                if (Application.Current.MainWindow != null)
                {
                    Application.Current.MainWindow.WindowState = WindowState.Minimized;
                }
            }
        }

        // Botão da Setinha Pequena (Importar)
        private void BtnImportar_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is TicketTimerViewModel vm)
            {
                // Tenta preencher os dados se o ID estiver digitado
                if (!string.IsNullOrWhiteSpace(vm.TicketId))
                {
                    // Chama o serviço de scraping (pode ser assíncrono se quiser)
                    // Por enquanto, vamos manter simples ou chamar via Command se preferir.
                    // Se você não tiver lógica aqui, pode deixar vazio ou chamar o método do ViewModel.
                }
            }
        }
    }
}