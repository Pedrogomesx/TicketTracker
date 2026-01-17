using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using TicketTracker.Models;

namespace TicketTracker.Services
{
    public static class DataService
    {
        // Arquivo Principal (Histórico)
        private static readonly string CaminhoArquivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados_tickets.json");

        // NOVO: Arquivo da Lista de Importação (Temporária/Do Dia)
        public static readonly string CaminhoImportados = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados_importados.json");

        // --- MÉTODOS DO HISTÓRICO (Mantidos Iguais) ---
        public static void Salvar(IEnumerable<Ticket> tickets)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var jsonString = JsonSerializer.Serialize(tickets, options);
                File.WriteAllText(CaminhoArquivo, jsonString);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao salvar histórico: {ex.Message}");
            }
        }

        public static List<Ticket> Carregar()
        {
            if (!File.Exists(CaminhoArquivo)) return new List<Ticket>();
            try
            {
                var jsonString = File.ReadAllText(CaminhoArquivo);
                return JsonSerializer.Deserialize<List<Ticket>>(jsonString) ?? new List<Ticket>();
            }
            catch { return new List<Ticket>(); }
        }

        // --- NOVOS MÉTODOS PARA OS IMPORTADOS ---
        public static void SalvarImportados(IEnumerable<TicketImportado> tickets)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var jsonString = JsonSerializer.Serialize(tickets, options);
                File.WriteAllText(CaminhoImportados, jsonString);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao salvar importados: {ex.Message}");
            }
        }

        public static List<TicketImportado> CarregarImportados()
        {
            if (!File.Exists(CaminhoImportados)) 
                    return [];
            try
            {
                var jsonString = File.ReadAllText(CaminhoImportados);
                return JsonSerializer.Deserialize<List<TicketImportado>>(jsonString) ?? [];
            }
            catch { return new List<TicketImportado>(); }
        }

    }
}