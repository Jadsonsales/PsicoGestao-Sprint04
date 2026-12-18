using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PsicoGestao.Api.Services;

public class SupabaseStorageService
{
    private readonly HttpClient _httpClient;
    private readonly string _supabaseUrl;
    private readonly string _serviceRoleKey;
    private readonly string _bucket;

    public SupabaseStorageService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _supabaseUrl = (config["Supabase:Url"] ?? "").TrimEnd('/');
        _serviceRoleKey = config["Supabase:ServiceRoleKey"] ?? "";
        _bucket = config["Supabase:Bucket"] ?? "prontuarios";
    }

    public async Task<string> UploadPdfAsync(byte[] conteudoPdf, string caminhoArquivo)
    {
        var url = $"{_supabaseUrl}/storage/v1/object/{_bucket}/{caminhoArquivo}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _serviceRoleKey);
        request.Headers.Add("apikey", _serviceRoleKey);
        request.Headers.Add("x-upsert", "true");

        request.Content = new ByteArrayContent(conteudoPdf);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var erro = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Erro ao enviar PDF para o Supabase Storage ({response.StatusCode}): {erro}");
        }

        return caminhoArquivo;
    }

    public async Task<string> GerarUrlAssinadaAsync(string caminhoArquivo, int expiraEmSegundos = 300)
    {
        var url = $"{_supabaseUrl}/storage/v1/object/sign/{_bucket}/{caminhoArquivo}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _serviceRoleKey);
        request.Headers.Add("apikey", _serviceRoleKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new { expiresIn = expiraEmSegundos }),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Erro ao gerar link assinado ({response.StatusCode}): {json}");

        using var doc = JsonDocument.Parse(json);
        var signedUrl = doc.RootElement.GetProperty("signedURL").GetString();
        return $"{_supabaseUrl}/storage/v1{signedUrl}";
    }

    public async Task<List<object>> ListarArquivosAsync(string prefixoPasta)
    {
        var url = $"{_supabaseUrl}/storage/v1/object/list/{_bucket}";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _serviceRoleKey);
        request.Headers.Add("apikey", _serviceRoleKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                prefix = prefixoPasta,
                limit = 100,
                offset = 0,
                sortBy = new { column = "created_at", order = "desc" }
            }),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Erro ao listar PDFs ({response.StatusCode}): {json}");

        var resultado = new List<object>();
        using var doc = JsonDocument.Parse(json);

        foreach (var item in doc.RootElement.EnumerateArray())
        {
            var nome = item.GetProperty("name").GetString() ?? "";
            if (string.IsNullOrWhiteSpace(nome) || nome == ".emptyFolderPlaceholder")
                continue;

            var caminhoCompleto = $"{prefixoPasta.TrimEnd('/')}/{nome}";
            resultado.Add(new
            {
                nome,
                caminho = caminhoCompleto,
                criadoEm = item.TryGetProperty("created_at", out var c) ? c.GetString() : null
            });
        }

        return resultado;
    }

    public async Task RemoverArquivoAsync(string caminhoArquivo)
    {
        var url = $"{_supabaseUrl}/storage/v1/object/{_bucket}/{caminhoArquivo}";

        using var request = new HttpRequestMessage(HttpMethod.Delete, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _serviceRoleKey);
        request.Headers.Add("apikey", _serviceRoleKey);

        await _httpClient.SendAsync(request);
    }
}