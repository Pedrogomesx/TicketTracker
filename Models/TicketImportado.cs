namespace TicketTracker.Models
{
    public class TicketImportado
    {
        public string Id { get; set; }
        public string Titulo { get; set; }
        public string Cliente { get; set; }
        public string Descricao { get; set; }

        public string Status { get; set; }
        public string Analista { get; set; }
    }
}