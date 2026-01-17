using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using OpenQA.Selenium.Interactions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using TicketTracker.Models;
// Novos usings necessários para o WebDriverManager
using WebDriverManager;
using WebDriverManager.DriverConfigs.Impl;

namespace TicketTracker.Services
{
    public static class WebScrapingService
    {
        private const string DebuggerAddress = "127.0.0.1:9222";
        private const string UrlHome = "https://www.cervelloesm.com.br/MV/Atendimento/Home";

        // =========================================================================
        // MÉTODO AUXILIAR PARA INICIAR O DRIVER (COM GERENCIADOR E MODO SILENCIOSO)
        // =========================================================================
        private static IWebDriver IniciarDriver()
        {
            try
            {
                // 1. Gerenciador Automático: Baixa a versão correta do ChromeDriver se necessário
                new DriverManager().SetUpDriver(new ChromeConfig());

                // 2. Configurações do Serviço do Driver (Para ocultar a janela preta do console)
                var service = ChromeDriverService.CreateDefaultService();
                service.HideCommandPromptWindow = true; // <--- Oculta o console

                // 3. Opções do Chrome (Para conectar na sessão aberta)
                var options = new ChromeOptions();
                options.DebuggerAddress = DebuggerAddress;

                // Retorna o driver configurado
                return new ChromeDriver(service, options);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao iniciar driver: {ex.Message}");
                return null;
            }
        }

        // =========================================================================
        // 1. IMPORTAR LISTA COMPLETA (ABA IMPORTAR)
        // =========================================================================
        public static List<TicketImportado> LerTabelaDeTickets()
        {
            var lista = new List<TicketImportado>();

            // O bloco 'using' garante que o objeto driver (a conexão) seja descartado corretamente,
            // mas NÃO fecha o navegador Chrome aberto, pois estamos apenas desconectando o debugger.
            using (IWebDriver driver = IniciarDriver())
            {
                if (driver == null) return lista;

                try
                {
                    if (!driver.Url.Contains("/MV/Atendimento/Home")) driver.Navigate().GoToUrl(UrlHome);

                    var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(5));

                    // Espera a tabela carregar
                    try { wait.Until(d => d.FindElements(By.CssSelector(".k-grid-content-locked tr[role='row']")).Count > 0); }
                    catch { return lista; }

                    var linhasLocked = driver.FindElements(By.CssSelector(".k-grid-content-locked tr[role='row']"));
                    Actions action = new Actions(driver);

                    foreach (var linha in linhasLocked)
                    {
                        try
                        {
                            var spanId = linha.FindElement(By.CssSelector(".mostraTooltip"));
                            string idTexto = spanId.Text.Trim();
                            string dataUid = linha.GetAttribute("data-uid");

                            if (string.IsNullOrEmpty(idTexto)) continue;

                            // A. Busca Status na tabela da direita
                            string statusFinal = "Em Atendimento";
                            try
                            {
                                var linhaContent = driver.FindElement(By.CssSelector($".k-grid-content tr[data-uid='{dataUid}']"));
                                string textoLinha = linhaContent.Text.ToUpper();
                                string statusMapeado = MapearStatus(textoLinha);
                                if (statusMapeado != null) statusFinal = statusMapeado;
                            }
                            catch { }

                            // B. Lê Tooltip
                            var dadosTooltip = ExtrairDadosDoTooltip(driver, wait, action, spanId);

                            lista.Add(new TicketImportado
                            {
                                Id = idTexto,
                                Titulo = dadosTooltip.Titulo,
                                Cliente = dadosTooltip.Cliente,
                                Descricao = dadosTooltip.Descricao,
                                Status = statusFinal
                            });
                        }
                        catch
                        {
                            try { action.MoveToElement(driver.FindElement(By.TagName("body"))).Perform(); } catch { }
                            continue;
                        }
                    }
                }
                catch (Exception ex) { Debug.WriteLine("Erro lista: " + ex.Message); }
            } // Fim do using (libera driver)

            return lista;
        }

        // =========================================================================
        // 2. IMPORTAR TICKET INDIVIDUAL (BOTÃO SETINHA)
        // =========================================================================
        public static (string Titulo, string Descricao, string Cliente, string Status) ImportarDadosDoTicket(string ticketId)
        {
            using (IWebDriver driver = IniciarDriver())
            {
                if (driver == null) return ("Erro: Chrome não encontrado", "Verifique se o Chrome está aberto na porta 9222", "---", "Em Atendimento");

                try
                {
                    if (!driver.Url.Contains("/MV/Atendimento/Home")) driver.Navigate().GoToUrl(UrlHome);
                    var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(8));

                    string idLimpo = ticketId.Trim();

                    // 1. Encontrar o elemento do ID na tabela da esquerda
                    string xpathId = $"//div[contains(@class, 'k-grid-content-locked')]//span[contains(@class, 'mostraTooltip') and contains(text(), '{idLimpo}')]";
                    var spanId = wait.Until(d => d.FindElement(By.XPath(xpathId)));

                    // 2. Pegar o data-uid da linha (TR pai)
                    var linhaPai = spanId.FindElement(By.XPath("./ancestor::tr"));
                    string dataUid = linhaPai.GetAttribute("data-uid");

                    // 3. Buscar Status na tabela da direita (usando data-uid)
                    string statusFinal = "Em Atendimento";
                    try
                    {
                        var linhaContent = driver.FindElement(By.CssSelector($".k-grid-content tr[data-uid='{dataUid}']"));
                        string textoLinha = linhaContent.Text.ToUpper();
                        string statusMapeado = MapearStatus(textoLinha);
                        if (statusMapeado != null) statusFinal = statusMapeado;
                    }
                    catch { }

                    // 4. Ler Tooltip
                    var action = new Actions(driver);
                    var dadosTooltip = ExtrairDadosDoTooltip(driver, wait, action, spanId);

                    return (dadosTooltip.Titulo, dadosTooltip.Descricao, dadosTooltip.Cliente, statusFinal);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Erro individual: {ex.Message}");
                    return ("Erro ao ler", ex.Message, "---", "Em Atendimento");
                }
            } // Fim do using
        }

        // =========================================================================
        // MÉTODOS AUXILIARES
        // =========================================================================

        private static string MapearStatus(string textoTabela)
        {
            if (string.IsNullOrEmpty(textoTabela)) return null;

            if (textoTabela.Contains("AGUARD") && textoTabela.Contains("ATENDIM")) return "Aguardando Atendimento";
            if (textoTabela.Contains("AGUARD") && textoTabela.Contains("CLIENTE")) return "Aguardando Cliente";
            if (textoTabela.Contains("EM ATENDIMENTO") || textoTabela.Contains("ATENDIM")) return "Em Atendimento";
            if (textoTabela.Contains("AGENDADO") && textoTabela.Contains("CLIENTE")) return "Agendado com Cliente";
            if (textoTabela.Contains("RETORNO") && textoTabela.Contains("CLIENTE")) return "Retorno Cliente";
            if (textoTabela.Contains("RESOLVIDO")) return "Resolvido";
            if (textoTabela.Contains("EM CORRE") || textoTabela.Contains("CORREÇÃO")) return "Em Correção";
            if (textoTabela.Contains("REJEITADO")) return "Ticket Rejeitado";
            if (textoTabela.Contains("CANCELADO")) return "Cancelado";
            if (textoTabela.Contains("TENTATIVA")) return "1ª Tentativa de contato com o cliente";

            return null;
        }

        private static (string Titulo, string Descricao, string Cliente) ExtrairDadosDoTooltip(IWebDriver driver, WebDriverWait wait, Actions action, IWebElement elementoAlvo)
        {
            // 1. Hover
            action.MoveToElement(elementoAlvo).Perform();

            // 2. Ler Tooltip
            var tooltipPre = wait.Until(d => d.FindElement(By.CssSelector(".k-tooltip-content pre")));
            string conteudoBruto = tooltipPre.Text;

            // 3. Parser
            string cliente = "---";
            string descricao = "";
            string titulo = "---";

            var linhasTexto = conteudoBruto.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var linhaTxt in linhasTexto)
            {
                string linha = linhaTxt.Trim();

                if (linha.StartsWith("Selecione a Empresa:", StringComparison.OrdinalIgnoreCase))
                    cliente = linha.Split(new[] { ':' }, 2)[1].Trim();
                else if (linha.StartsWith("Empresa:", StringComparison.OrdinalIgnoreCase))
                    cliente = linha.Split(new[] { ':' }, 2)[1].Trim();
                else if (linha.StartsWith("Cliente:", StringComparison.OrdinalIgnoreCase) && cliente == "---")
                {
                    string v = linha.Split(new[] { ':' }, 2)[1].Trim();
                    if (!long.TryParse(v, out _)) cliente = v;
                }

                if (linha.StartsWith("Assunto:", StringComparison.OrdinalIgnoreCase))
                    titulo = linha.Split(new[] { ':' }, 2)[1].Trim();

                if (linha.StartsWith("Descreva sua Solicitação:", StringComparison.OrdinalIgnoreCase) ||
                    linha.StartsWith("Descrição:", StringComparison.OrdinalIgnoreCase))
                {
                    descricao = linha.Split(new[] { ':' }, 2)[1].Trim();
                    if (titulo == "---") titulo = descricao;
                }
            }

            try { action.MoveToElement(driver.FindElement(By.TagName("body"))).Perform(); } catch { }
            if (titulo.Length > 80) titulo = titulo.Substring(0, 80) + "...";

            return (titulo, descricao, cliente);
        }
    }
}