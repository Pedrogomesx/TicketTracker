using System; // Necessário para EventArgs
using System.Windows;
using System.Windows.Input;
using TicketTracker.ViewModels;

namespace TicketTracker
{
    public partial class OverlayWindow : Window
    {
        private TicketTimerViewModel _viewModel;

        public OverlayWindow(TicketTimerViewModel viewModel, int index)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;

            // 1. REGISTRA A JANELA NO VIEWMODEL
            // Isso impede que o botão na tela principal abra uma segunda janela
            _viewModel.JanelaAtiva = this;

            PosicionarJanela(index);
        }

        private void PosicionarJanela(int index)
        {
            double screenWidth = SystemParameters.WorkArea.Width;

            // Posição Horizontal: Canto Direito
            this.Left = screenWidth - this.Width - 20;

            // Posição Vertical: Empilhado
            double margemTopo = 20;
            double alturaJanela = this.Height;
            double espaco = 5;

            this.Top = margemTopo + (index * (alturaJanela + espaco));
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                this.DragMove();
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.AlternarPausePlay();
        }

        private void BtnVoltar_Click(object sender, RoutedEventArgs e)
        {
            RestaurarPrincipal();
            this.Close();
        }

        private void RestaurarPrincipal()
        {
            if (Application.Current.MainWindow != null)
            {
                Application.Current.MainWindow.Show();
                Application.Current.MainWindow.WindowState = WindowState.Normal;
                Application.Current.MainWindow.Activate();
            }
        }

        // --- IMPORTANTE: QUANDO A JANELA FECHAR ---
        // Seja pelo botão voltar, pelo Alt+F4 ou pelo método Close()
        protected override void OnClosed(EventArgs e)
        {
            // Limpa a referência no ViewModel para permitir abrir novamente depois
            if (_viewModel != null)
            {
                _viewModel.JanelaAtiva = null;
            }
            base.OnClosed(e);
        }
    }
}