using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TicketTracker.Models
{
    public class Ticket : INotifyPropertyChanged
    {
        private string _id;
        private string _titulo;
        private string _horaInicio;
        private string _horaFim;
        private string _duracao;
        private string _status;
        private DateTime _data;

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Titulo
        {
            get => _titulo;
            set { _titulo = value; OnPropertyChanged(); }
        }

        public string HoraInicio
        {
            get => _horaInicio;
            set
            {
                if (_horaInicio != value)
                {
                    _horaInicio = value;
                    OnPropertyChanged();
                    RecalcularDuracao(); // <--- A Mágica acontece aqui
                }
            }
        }

        public string HoraFim
        {
            get => _horaFim;
            set
            {
                if (_horaFim != value)
                {
                    _horaFim = value;
                    OnPropertyChanged();
                    RecalcularDuracao(); // <--- E aqui também
                }
            }
        }

        public string Duracao
        {
            get => _duracao;
            set { _duracao = value; OnPropertyChanged(); }
        }
        // NOVO: Data do ticket (Dia/Mês/Ano)
        public DateTime Data
        {
            get => _data;
            set { _data = value; OnPropertyChanged(); }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        // LÓGICA DE CÁLCULO AUTOMÁTICO
        private void RecalcularDuracao()
        {
            // Tenta converter os textos "HH:mm" para tempos reais
            if (TimeSpan.TryParse(HoraInicio, out var inicio) &&
                TimeSpan.TryParse(HoraFim, out var fim))
            {
                var diff = fim - inicio;

                // Se o fim for menor que o início (ex: virou o dia), ajusta
                if (diff.TotalSeconds < 0)
                {
                    diff = diff.Add(TimeSpan.FromDays(1));
                }

                // Atualiza a Duração (A tela vai atualizar sozinha graças ao OnPropertyChanged)
                Duracao = string.Format("{0:00}:{1:00}:{2:00}", diff.Hours, diff.Minutes, diff.Seconds);
            }
        }

        // IMPLEMENTAÇÃO PADRÃO DO MVVM (AVISA A TELA)
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}