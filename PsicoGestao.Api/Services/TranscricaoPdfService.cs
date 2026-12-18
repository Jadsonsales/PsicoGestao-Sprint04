using System.Text;
using System.Text.Json;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PsicoGestao.Api.Services;

public class TranscricaoPdfService
{
    private readonly IConfiguration _config;
    private readonly HttpClient _httpClient;

    public TranscricaoPdfService(IConfiguration config, HttpClient httpClient)
    {
        _config = config;
        _httpClient = httpClient;
    }

    public async Task<string> TranscreverAudioAsync(IFormFile arquivoAudio)
    {
        var geminiKey = _config["Gemini:ApiKey"];

        if (string.IsNullOrWhiteSpace(geminiKey))
        {
            return $"[Transcrição automática simulada do arquivo '{arquivoAudio.FileName}' ({arquivoAudio.Length / 1024} KB) em {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC. Configure 'Gemini__ApiKey' para transcrição real via IA.]";
        }

        await using var ms = new MemoryStream();
        await arquivoAudio.CopyToAsync(ms);
        var base64Audio = Convert.ToBase64String(ms.ToArray());

        var rawMime = arquivoAudio.ContentType ?? "audio/webm";
        var mimeType = rawMime.Split(';')[0].Trim();

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new
                        {
                            text = "Você é um transcritor literal (verbatim) de áudio em português do Brasil. " +
                                   "Transcreva EXATAMENTE palavra por palavra o que é dito no áudio. " +
                                   "NÃO resuma, NÃO reescreva em linguagem técnica, NÃO complemente, NÃO omita frases, " +
                                   "NÃO adicione introduções, conclusões ou comentários e NÃO invente nenhuma informação. " +
                                   "Apenas aplique pontuação e acentuação corretas para facilitar a leitura. " +
                                   "Se algum trecho estiver inaudível, escreva [inaudível]. Retorne somente a transcrição."
                        },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = mimeType,
                                data = base64Audio
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.0
            }
        };

        var url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-goog-api-key", geminiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Falha na API Gemini ({response.StatusCode}): {json}");

        using var doc = JsonDocument.Parse(json);
        return doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? string.Empty;
    }

    public byte[] GerarProntuarioPdf(
        string nomeProfissional,
        string crp,
        string iniciaisPaciente,
        int numeroSessao,
        DateTime dataSessao,
        string transcricaoOuResumo,
        string? hipoteseDiagnostica)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("PsicoGestão — Registro Documental de Sessão")
                            .SemiBold().FontSize(15).FontColor(Colors.Teal.Darken3);
                        row.ConstantItem(120).AlignRight().Text($"Sessão Nº {numeroSessao:D2}")
                            .Bold().FontSize(12);
                    });
                    col.Item().PaddingTop(4).Text($"Profissional: {nomeProfissional} | CRP: {crp}")
                        .FontSize(10).FontColor(Colors.Grey.Darken2);
                    col.Item().Text($"Identificação Sigilosa do Paciente: {iniciaisPaciente} | Data: {dataSessao:dd/MM/yyyy HH:mm}")
                        .FontSize(10).FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingVertical(8).LineHorizontal(1).LineColor(Colors.Teal.Lighten2);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Text("1. Síntese / Transcrição Clínica da Sessão").Bold().FontSize(12);
                    col.Item().Background(Colors.Grey.Lighten4).Padding(10).Text(transcricaoOuResumo ?? string.Empty);

                    if (!string.IsNullOrWhiteSpace(hipoteseDiagnostica))
                    {
                        col.Item().Text("2. Hipótese Diagnóstica / Observações Técnicas").Bold().FontSize(12);
                        col.Item().PaddingLeft(6).Text(hipoteseDiagnostica);
                    }

                    col.Item().PaddingTop(12).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(8)
                        .Text("Conformidade Ética (CFP / LGPD): Áudio processado mediante TCLE assinado e descartado imediatamente após a transcrição textual. Documento sujeito ao sigilo profissional.")
                        .FontSize(9).Italic().FontColor(Colors.Grey.Darken1);
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Documento gerado eletronicamente pelo sistema PsicoGestão — Página ");
                    x.CurrentPageNumber();
                    x.Span(" de ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}