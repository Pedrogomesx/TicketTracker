using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using AngleSharp.Browser;
using TicketTracker.Models;
using TicketTracker.Services;
using ICommand = System.Windows.Input.ICommand;

namespace TicketTracker.ViewModels {
    public class MainViewModel : INotifyPropertyChanged {
        private ObservableCollection<Ticket> _todosTickets = [];

        public ObservableCollection<TicketTimerViewModel> BlocosAtivos { get; set; } = [];

        public ObservableCollection<Ticket> HistoricoFiltrado { get; set; } = [];

        // Lista de Importados (Carregada do JSON ao iniciar)
        public ObservableCollection<TicketImportado> TicketsDisponiveis { get; set; } = [];

        private string _viewAtual = "Tickets";
        private bool _isLoadingData = false;

        public string ViewAtual {
            get => _viewAtual;
            set {
                _viewAtual = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsTicketsVisible));
                OnPropertyChanged(nameof(IsRelatoriosVisible));
                OnPropertyChanged(nameof(IsImportarVisible));
            }
        }

        public bool IsTicketsVisible {
            get => ViewAtual == "Tickets";
            set {
                if (value) {
                    ViewAtual = "Tickets";
                    OnPropertyChanged();
                }
            }
        }

        public bool IsRelatoriosVisible {
            get => ViewAtual == "Relatorios";
            set {
                if (value) {
                    ViewAtual = "Relatorios";
                    OnPropertyChanged();
                    AtualizarProgresso();
                }
            }
        }

        public bool IsImportarVisible {
            get => ViewAtual == "Importar";
            set {
                if (value) {
                    ViewAtual = "Importar";
                    OnPropertyChanged();
                    // REMOVIDO: AtualizarListaCommand.Execute(null);
                    // Agora só atualiza se você clicar no botão explicitamente.
                }
            }
        }

        private DateTime _dataFiltro = DateTime.Today;

        public DateTime DataFiltro {
            get => _dataFiltro;
            set {
                _dataFiltro = value;
                OnPropertyChanged();
                AplicarFiltro();
            }
        }

        public bool BotaoVisivel => BlocosAtivos.Count < 3;

        private double _progressoHoras;
        public double ProgressoHoras {
            get => _progressoHoras;
            set {
                _progressoHoras = value;
                OnPropertyChanged();
            }
        }

        private string _totalHorasTrabalhadas = "0h 0m";
        public string TotalHorasTrabalhadas {
            get => _totalHorasTrabalhadas;
            set {
                _totalHorasTrabalhadas = value;
                OnPropertyChanged();
            }
        }

        private int _ticketsFechados;
        public int TicketsFechados {
            get => _ticketsFechados;
            set {
                _ticketsFechados = value;
                OnPropertyChanged();
            }
        }

        private string _corBarra = "#EF4444";
        public string CorBarra {
            get => _corBarra;
            set {
                _corBarra = value;
                OnPropertyChanged();
            }
        }
        
        private string _corBarraTicket = "#EF4444";
        public string CorBarraTicket {
            get => _corBarraTicket;
            set {
                _corBarraTicket = value;
                OnPropertyChanged();
            }
        }

        public bool IsLoadingData {
            get => _isLoadingData;
            set {
                _isLoadingData = value;
                OnPropertyChanged();
            }
        }
        
        public ObservableCollection<string> StatusOptions { get; } = new ObservableCollection<string>
        {
            "Resolvido",
            "Aguardando atendimento",
            "Em atendimento",
            "Aguardando Cliente",
            "Agendado com Cliente",
            "Retorno Cliente",
            "1ª Tentativa de contato com o cliente",
            "2ª Tentativa de contato com o cliente",
            "3ª Tentativa de contato com o cliente"
        };


        public MainViewModel() {
            // 1. Carrega Histórico e Importados salvos
            CarregarDadosIniciais();
            CarregarImportadosSalvos();
            AdicionarNovoBloco();
        }

        private void CarregarDadosIniciais() {
            var dadosSalvos = DataService.Carregar();

            foreach (var ticket in dadosSalvos) {
                ticket.PropertyChanged += Ticket_Editado;
                _todosTickets.Add(ticket);
            }

            AplicarFiltro();
        }

        // NOVO: Lê o JSON dos importados ao abrir o app
        private void CarregarImportadosSalvos() {
            var importados = DataService.CarregarImportados();
            TicketsDisponiveis.Clear();

            foreach (var item in importados) {
                TicketsDisponiveis.Add(item);
            }
        }

        private void Ticket_Editado(object? sender, PropertyChangedEventArgs e) {
            DataService.Salvar(_todosTickets);
        }

        public void AdicionarNovoBloco() {
            if (BlocosAtivos.Count >= 3) return;
            var novoBloco = new TicketTimerViewModel();
            novoBloco.PedidoParaFinalizar += Bloco_PedidoParaFinalizar;
            novoBloco.PedidoParaExcluir += Bloco_PedidoParaExcluir;
            BlocosAtivos.Add(novoBloco);
            OnPropertyChanged(nameof(BotaoVisivel));
        }

        // =================================================================================
        // MÉTODO: INICIAR TICKET (DO PLAY DA LISTA -> PARA O CRONÔMETRO)
        // =================================================================================
        private void IniciarTicketImportado(TicketImportado ticket) {
            if (ticket == null) return;

            if (BlocosAtivos.Count >= 3) {
                MessageBox.Show("Finalize um ticket antes de iniciar outro.");
                return;
            }

            var blocoVazio = BlocosAtivos.FirstOrDefault(b => b.TempoDisplay == "00:00:00" && !b.IsRunning);

            if (blocoVazio == null && BlocosAtivos.Count < 3) {
                AdicionarNovoBloco();
                blocoVazio = BlocosAtivos.Last();
            }

            if (blocoVazio != null) {
                // COPIA TUDO (Inclusive o Status que já pegamos no WebScraping)
                blocoVazio.TicketId = ticket.Id;
                blocoVazio.Titulo = ticket.Titulo;
                blocoVazio.Cliente = ticket.Cliente;
                blocoVazio.Anotacoes = ticket.Descricao;
                
                // Configura o Status no Combobox
                if (!string.IsNullOrEmpty(ticket.Status) && blocoVazio.OpcoesStatus.Contains(ticket.Status)) {
                    blocoVazio.StatusSelecionado = ticket.Status;
                } else {
                    blocoVazio.StatusSelecionado = "Em Atendimento";
                    // Padrão se vier vazio
                }

                // Remove da lista visual
                TicketsDisponiveis.Remove(ticket);
                DataService.SalvarImportados(TicketsDisponiveis);

                IsTicketsVisible = true;
                blocoVazio.AlternarPausePlay();
            }
        }

        // =================================================================================
        // MÉTODO: FINALIZAR (DO STOP -> PARA O HISTÓRICO)
        // =================================================================================
        private void Bloco_PedidoParaFinalizar(TicketTimerViewModel bloco) {
            if (string.IsNullOrEmpty(bloco.StatusSelecionado) || bloco.StatusSelecionado.Contains("---")) {
                MessageBox.Show("Selecione um Status válido antes de finalizar.");
                return;
            }
            BlocosAtivos.Remove(bloco);

            if (bloco.TempoDisplay != "00:00:00") {
                var registro = new Ticket {
                    Id = string.IsNullOrEmpty(bloco.TicketId) ? "---" : bloco.TicketId,
                    Titulo = string.IsNullOrEmpty(bloco.Titulo) ? "Sem Título" : bloco.Titulo,
                    HoraInicio = bloco.HoraInicioStr,
                    HoraFim = DateTime.Now.ToString("HH:mm"),
                    Duracao = bloco.TempoDisplay,
                    Status = bloco.StatusSelecionado, // Salva o status escolhido
                    Data = DateTime.Today
                };
                registro.PropertyChanged += Ticket_Editado;
                _todosTickets.Add(registro);
                DataService.Salvar(_todosTickets);
                AplicarFiltro();
            }

            // Lógica para devolver para a lista de Importar (se for pendência)
            var statusQueRetornam = new List<string> {
                "Agendado com Cliente", 
                "Aguardando Atendimento", 
                "Em Atendimento", 
                "Retorno Cliente", 
                "Aguardando Cliente", 
                "1ª Tentativa de contato com o cliente", 
                "2ª Tentativa de contato com o cliente", 
                "3ª Tentativa de contato com o cliente"
            };

            if (statusQueRetornam.Contains(bloco.StatusSelecionado) && bloco.TicketId != "---") {
                var jaExiste = TicketsDisponiveis.Any(t => t.Id == bloco.TicketId);

                if (!jaExiste) {
                    TicketsDisponiveis.Insert(0, new TicketImportado {
                        Id = bloco.TicketId,
                        Titulo = bloco.Titulo,
                        Cliente = bloco.Cliente,
                        Descricao = bloco.Anotacoes,
                        Status = bloco.StatusSelecionado // Devolve com o status atualizado
                    });
                    DataService.SalvarImportados(TicketsDisponiveis);
                }
            }

            if (BlocosAtivos.Count == 0) AdicionarNovoBloco();
            OnPropertyChanged(nameof(BotaoVisivel));
        }

        private void Bloco_PedidoParaExcluir(TicketTimerViewModel bloco) {
            BlocosAtivos.Remove(bloco);
            if (BlocosAtivos.Count == 0) AdicionarNovoBloco();
            OnPropertyChanged(nameof(BotaoVisivel));
        }

        public void ExcluirDoHistorico(Ticket ticket) {
            if (_todosTickets.Contains(ticket)) {
                ticket.PropertyChanged -= Ticket_Editado;
                _todosTickets.Remove(ticket);
                DataService.Salvar(_todosTickets);
                AplicarFiltro();
            }
        }

        private void AplicarFiltro() {
            HistoricoFiltrado.Clear();

            foreach (var ticket in _todosTickets.Where(t => t.Data.Date == DataFiltro.Date)) {
                HistoricoFiltrado.Add(ticket);
            }
            AtualizarProgresso();
        }

        private int CountTicketPorStatus()
        {
            // Conta os tickets no histórico filtrado que têm status "Finalizado" ou "Resolvido"
            return HistoricoFiltrado.Count(ticket => ticket.Status == "Finalizado" || ticket.Status == "Resolvido");
        }

        private void AtualizarProgresso() {
            var totalMinutos = HistoricoFiltrado.Sum(ticket => {
                if (TimeSpan.TryParse(ticket.Duracao, out var duracao)) {
                    return duracao.TotalMinutes;
                }
                return 0;
            });
            var horas = (int)totalMinutos / 60;
            var minutos = (int)totalMinutos % 60;

            TotalHorasTrabalhadas = $"{horas}h {minutos}m";
            TicketsFechados = CountTicketPorStatus();

            // A meta diária de 8 horas (480 minutos)
            const double metaMinutos = 480;
            ProgressoHoras = (totalMinutos / metaMinutos) * 100;

            if (totalMinutos >= 480) { // 8 horas ou mais
                CorBarra = "#10B981"; // Verde
            } else if (totalMinutos > 420) { // Entre 7 e 8 horasS
                CorBarra = "#F59E0B"; // Amarelo
            } else { // Até 7 horas
                CorBarra = "#EF4444"; // Vermelho
            }

            CorBarraTicket = TicketsFechados >= 5 ? "#10B981" : "#EF4444";
        }

        // --- COMANDOS DA ABA IMPORTAR ---

        private ICommand? _atualizarListaCommand;
        public ICommand AtualizarListaCommand => _atualizarListaCommand ??= new RelayCommand(async (_) => await AtualizarListaWeb());

        private ICommand? _iniciarImportadoCommand;
        public ICommand IniciarImportadoCommand => _iniciarImportadoCommand ??= new RelayCommand(param => {
            if (param is TicketImportado ticket) IniciarTicketImportado(ticket);
        });
        
        private ICommand? _limparListaCommand;
        public ICommand LimparListaCommand => _limparListaCommand ??= new RelayCommand(_ => LimparLista());

        private void LimparLista()
        {
                TicketsDisponiveis.Clear();
                DataService.SalvarImportados(TicketsDisponiveis); // Salva a lista vazia no JSON
        }

        // LÓGICA DE SINCRONIZAÇÃO WEB <-> LOCAL
        private async Task AtualizarListaWeb() {
            // 1. Busca os dados Fresquinhos da Web
            IsLoadingData = true;
            try {
                var ticketsDaWeb = await Task.Run(() => WebScrapingService.LerTabelaDeTickets());
                // 2. Se a lista da web vier vazia, pode ser erro ou não ter tickets.
                // Se quiser limpar mesmo assim, mantenha o código abaixo.
                // Se preferir não limpar caso venha vazio (por segurança de erro), coloque um 'if (!ticketsDaWeb.Any()) return;'
                // Sincronização: O que vale é o que está na Web.
                // Vamos recriar a lista mantendo a ordem da web
                TicketsDisponiveis.Clear();
                foreach (var webTicket in ticketsDaWeb) {
                    TicketsDisponiveis.Add(webTicket);
                }

                // 3. Salva no JSON imediatamente
                DataService.SalvarImportados(TicketsDisponiveis);
            } finally {
                IsLoadingData = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}