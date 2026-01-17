using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using TicketTracker.Services;

namespace TicketTracker.ViewModels
{
    public class TicketTimerViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<string> OpcoesStatus { get; } = new ObservableCollection<string>
        {
            "Em Atendimento",
            "Aguardando Atendimento",
            "Agendado com Cliente",
            "Retorno Cliente",
            "-------------------", // Separador visual
            "Resolvido",
            "Em Correção",
            "Ticket Rejeitado",
            "1ª Tentativa de contato com o cliente",
            "2ª Tentativa de contato com o cliente",
            "3ª Tentativa de contato com o cliente",
            "Cancelado"
        };


        private string _statusSelecionado;
        public string StatusSelecionado
        {
            get => _statusSelecionado;
            set { _statusSelecionado = value; OnPropertyChanged(); }
        }
        private DispatcherTimer _timer;
        private Stopwatch _stopwatch;

        public string HoraInicioStr { get; set; } = "--:--";
        public string HoraFimStr { get; set; } = "--:--";

        // --- CAMPOS DE TEXTO ---
        private string _ticketId;
        public string TicketId
        {
            get => _ticketId;
            set { _ticketId = value; OnPropertyChanged(); }
        }
        public string Titulo
        {
            get => _titulo;
            set { _titulo = value; OnPropertyChanged(); }
        }
        private string _titulo;
        private string _cliente;
        public string Cliente
        {
            get => _cliente;
            set { _cliente = value; OnPropertyChanged(); }
        }

        private string _anotacoes;
        public string Anotacoes
        {
            get => _anotacoes;
            set { _anotacoes = value; OnPropertyChanged(); }
        }

        private string _tempoDisplay = "00:00:00";
        public string TempoDisplay
        {
            get => _tempoDisplay;
            set { _tempoDisplay = value; OnPropertyChanged(); }
        }

        // --- ESTADOS (Botão, Overlay, Loading) ---
        private bool _isOverlayOpen;
        public bool IsOverlayOpen
        {
            get => _isOverlayOpen;
            set { _isOverlayOpen = value; OnPropertyChanged(); }
        }

        private bool _isRunning;
        public bool IsRunning
        {
            get => _isRunning;
            set
            {
                _isRunning = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TextoBotao));
                OnPropertyChanged(nameof(IconeBotao));
                OnPropertyChanged(nameof(CorBotao));
            }
        }

        // Propriedade que faltava: Indica se o robô está trabalhando
        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }
        // Lógica Visual do Botão
        public string TextoBotao => IsRunning ? "Pausar" : "Iniciar";
        public string IconeBotao => IsRunning ? "\uE769" : "\uE768";
        public string CorBotao => IsRunning ? "#F59E0B" : "#10B981";

        // Eventos
        public event Action<TicketTimerViewModel> PedidoParaFinalizar;
        public event Action<TicketTimerViewModel> PedidoParaExcluir;

        public TicketTimerViewModel()
        {
            _stopwatch = new Stopwatch();
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) =>
            {
                var tempo = _stopwatch.Elapsed;
                TempoDisplay = string.Format("{0:00}:{1:00}:{2:00}", tempo.Hours, tempo.Minutes, tempo.Seconds);
            };
        }

        // --- MÉTODO NOVO PARA O WEB SCRAPING ---
        public async void ImportarWeb()
        {
            if (string.IsNullOrWhiteSpace(TicketId))
            {
                MessageBox.Show("Digite o ID do ticket primeiro.");
                return;
            }

            IsBusy = true;
            try
            {
                // Agora recebe 4 valores: Titulo, Descricao, Cliente e Status
                var dados = await Task.Run(() => WebScrapingService.ImportarDadosDoTicket(TicketId));

                // Preenche os campos de texto
                if (!string.IsNullOrEmpty(dados.Titulo)) Titulo = dados.Titulo;
                if (!string.IsNullOrEmpty(dados.Descricao)) Anotacoes = dados.Descricao;
                if (!string.IsNullOrEmpty(dados.Cliente)) Cliente = dados.Cliente;

                // Preenche o Status (Se válido)
                if (!string.IsNullOrEmpty(dados.Status) && OpcoesStatus.Contains(dados.Status))
                {
                    StatusSelecionado = dados.Status;
                }
                else
                {
                    StatusSelecionado = "Em Atendimento";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao importar: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }
        // ---------------------------------------

        public void AlternarPausePlay()
        {
            if (IsRunning)
            {
                _stopwatch.Stop();
                _timer.Stop();
                IsRunning = false;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(TicketId) || string.IsNullOrWhiteSpace(Titulo))
                {
                    MessageBox.Show("Por favor, preencha o Nº do Ticket e o Título antes de iniciar a contagem.",
                                    "Campos Obrigatórios", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (HoraInicioStr == "--:--") HoraInicioStr = DateTime.Now.ToString("HH:mm");
                _stopwatch.Start();
                _timer.Start();
                IsRunning = true;
            }
        }

        public void Finalizar()
        {
            // Validação só ocorre se tiver tempo rodado.
            if (TempoDisplay != "00:00:00")
            {
                if (string.IsNullOrWhiteSpace(TicketId) || string.IsNullOrWhiteSpace(Titulo))
                {
                    MessageBox.Show("Por favor, antes de finalizar preencha o Nº do Ticket e o Título.",
                                    "Campos Obrigatórios", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            // As ações de parar devem ficar FORA do if acima, 
            // para permitir fechar tickets vazios (00:00:00)
            _stopwatch.Stop();
            _timer.Stop();
            HoraFimStr = DateTime.Now.ToString("HH:mm");
            PedidoParaFinalizar?.Invoke(this);
        }
        public Window JanelaAtiva { get; set; }

        public void Excluir()
        {
            _stopwatch.Stop();
            _timer.Stop();
            PedidoParaExcluir?.Invoke(this);
        }
        public void AcionarFinalizar()
        {
            if (JanelaAtiva != null)
            { 
                JanelaAtiva.Close();
                JanelaAtiva = null;
            }
            PedidoParaFinalizar?.Invoke(this);
        }

        public void AcionarExcluir()
        {
            if(JanelaAtiva != null)
            {
                JanelaAtiva.Close();
                JanelaAtiva = null;
            }
            PedidoParaExcluir?.Invoke(this);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}