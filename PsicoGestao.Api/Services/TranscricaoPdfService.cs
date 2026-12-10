using System.Net.Http.Headers;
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
        // Suporta Groq Whisper (gratuito/rápido) ou OpenAI Whisper via variável de ambiente
        var apiKey = _config["Whisper:ApiKey"];
        var apiUrl = _config["Whisper:ApiUrl"] ?? "https://api.groq.com/openai/v1/audio/transcriptions";
        var model = _config["Whisper:Model"] ?? "whisper-large-v3";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            // Fallback local/acadêmico caso a chave de IA não esteja configurada no ambiente
            return $"[Transcrição automática simulada do arquivo '{arquivoAudio.FileName}' ({arquivoAudio.Length / 1024} KB) em {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC. Configure 'Whisper__ApiKey' no Render para transcrição real via IA.]";
        }

        using var content = new MultipartFormDataContent();
        await using var stream = arquivoAudio.OpenReadStream();
        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(arquivoAudio.ContentType ?? "audio/webm");

        content.Add(fileContent, "file", arquivoAudio.FileName);
        content.Add(new StringContent(model), "model");
        content.Add(new StringContent("pt"), "language");

        using var request = new HttpRequestMessage(HttpMethod.Post, apiUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = content;

        var response = await _httpClient.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Falha na API de transcrição ({response.StatusCode}): {json}");

        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("text").GetString() ?? string.Empty;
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
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily(Fonts.Arial));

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
                    col.Item().Background(Colors.Grey.Lighten4).Padding(10).Text(transcricaoOuResumo);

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