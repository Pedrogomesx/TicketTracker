using TicketTracker.Models;

namespace TicketTracker.Services
{
    internal static class DataServiceHelpers
    {
        public static List<Ticket> Carregar()
        {
            // Corrigido CS0122: Use o método público DataService.Carregar() ao invés de acessar o campo privado CaminhoArquivo.
            var tickets = DataService.Carregar();
            // Corrigido IDE0028: Simplifique a inicialização da coleção.
            return tickets ?? new List<Ticket>();
        }
    }
}