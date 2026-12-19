using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.DTOs;
using PsicoGestao.Api.Models;
using PsicoGestao.Api.Services;

namespace PsicoGestao.Api.Controllers;

// Controller responsável por gerenciar as sessões de pacientes.
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class SessoesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly TranscricaoPdfService _pdfService;
    private readonly SupabaseStorageService _storageService;

    public SessoesController(
        AppDbContext context,
        TranscricaoPdfService pdfService,
        SupabaseStorageService storageService)
    {
        _context = context;
        _pdfService = pdfService;
        _storageService = storageService;
    }

    private int ObterProfissionalId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static string SanitizarNomeArquivo(string nomeOriginal)
    {
        var nomeSemExt = Path.GetFileNameWithoutExtension(nomeOriginal);

        // Separa letras dos acentos/cedilha e remove os diacríticos
        var normalizado = nomeSemExt.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        // Troca qualquer caractere que não seja letra, número, hífen ou underline por "_"
        var limpo = Regex.Replace(sb.ToString(), @"[^a-zA-Z0-9_-]+", "_").Trim('_');

        return string.IsNullOrEmpty(limpo) ? "documento" : limpo;
    }

    [HttpGet("paciente/{pacienteId}")]
    public async Task<ActionResult<IEnumerable<SessaoResponseDto>>> ListarPorPaciente(int pacienteId)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        var sessoes = await _context.Sessoes
            .Where(s => s.PacienteId == pacienteId)
            .OrderByDescending(s => s.NumeroSessao)
            .Select(s => new SessaoResponseDto
            {
                Id = s.Id,
                PacienteId = s.PacienteId,
                NumeroSessao = s.NumeroSessao,
                DataSessao = s.DataSessao,
                GravacaoAutorizada = s.GravacaoAutorizada,
                AudioDescartado = s.AudioDescartado,
                TranscricaoBruta = s.TranscricaoBruta,
                RelatorioResumo = s.RelatorioResumo,
                HipoteseDiagnosticaLivre = s.HipoteseDiagnosticaLivre
            })
            .ToListAsync();

        return Ok(sessoes);
    }

    [HttpPost]
    public async Task<ActionResult<SessaoResponseDto>> RegistrarSessao(CriarSessaoDto dto)
    {
        var profId = ObterProfissionalId();
        var paciente = await _context.Pacientes
            .FirstOrDefaultAsync(p => p.Id == dto.PacienteId && p.ProfissionalId == profId);

        if (paciente is null)
            return NotFound(new { mensagem = "Paciente não encontrado para este profissional." });

        if (dto.GravacaoAutorizada && !paciente.ConsentimentoGravacaoAtivo)
            return BadRequest(new { mensagem = "Bloqueio Ético (CFP/LGPD): Gravação não permitida sem TCLE assinado." });

        var totalAnteriores = await _context.Sessoes.CountAsync(s => s.PacienteId == dto.PacienteId);

        var sessao = new Sessao
        {
            PacienteId = dto.PacienteId,
            NumeroSessao = dto.NumeroSessao ?? (totalAnteriores + 1),
            DataSessao = dto.DataSessao,
            GravacaoAutorizada = dto.GravacaoAutorizada,
            AudioDescartado = true,
            TranscricaoBruta = dto.TranscricaoBruta,
            RelatorioResumo = dto.RelatorioResumo ?? dto.TranscricaoBruta ?? "Sessão registrada.",
            HipoteseDiagnosticaLivre = dto.HipoteseDiagnosticaLivre
        };

        _context.Sessoes.Add(sessao);
        await _context.SaveChangesAsync();

        return Ok(new SessaoResponseDto
        {
            Id = sessao.Id,
            PacienteId = sessao.PacienteId,
            NumeroSessao = sessao.NumeroSessao,
            DataSessao = sessao.DataSessao,
            GravacaoAutorizada = sessao.GravacaoAutorizada,
            AudioDescartado = sessao.AudioDescartado,
            TranscricaoBruta = sessao.TranscricaoBruta,
            RelatorioResumo = sessao.RelatorioResumo,
            HipoteseDiagnosticaLivre = sessao.HipoteseDiagnosticaLivre
        });
    }

    [HttpPost("{pacienteId}/transcrever-audio")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<SessaoResponseDto>> TranscreverAudioSessao(
        int pacienteId,
        IFormFile audio,
        [FromForm] string? hipoteseDiagnosticaLivre)
    {
        var profId = ObterProfissionalId();
        var paciente = await _context.Pacientes
            .FirstOrDefaultAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);

        if (paciente is null)
            return NotFound(new { mensagem = "Paciente não encontrado." });

        if (!paciente.ConsentimentoGravacaoAtivo)
            return BadRequest(new { mensagem = "Bloqueio Ético (CFP/LGPD): Paciente não possui TCLE ativo para gravação." });

        if (audio is null || audio.Length == 0)
            return BadRequest(new { mensagem = "Nenhum arquivo de áudio válido foi enviado." });

        try
        {
            var textoTranscrito = await _pdfService.TranscreverAudioAsync(audio);
            var numeroSessao = await _context.Sessoes.CountAsync(s => s.PacienteId == pacienteId) + 1;

            var sessao = new Sessao
            {
                PacienteId = pacienteId,
                NumeroSessao = numeroSessao,
                DataSessao = DateTime.UtcNow,
                GravacaoAutorizada = true,
                AudioDescartado = true,
                TranscricaoBruta = textoTranscrito,
                RelatorioResumo = textoTranscrito,
                HipoteseDiagnosticaLivre = hipoteseDiagnosticaLivre
            };

            _context.Sessoes.Add(sessao);
            await _context.SaveChangesAsync();

            return Ok(new SessaoResponseDto
            {
                Id = sessao.Id,
                PacienteId = sessao.PacienteId,
                NumeroSessao = sessao.NumeroSessao,
                DataSessao = sessao.DataSessao,
                GravacaoAutorizada = sessao.GravacaoAutorizada,
                AudioDescartado = sessao.AudioDescartado,
                TranscricaoBruta = sessao.TranscricaoBruta,
                RelatorioResumo = sessao.RelatorioResumo,
                HipoteseDiagnosticaLivre = sessao.HipoteseDiagnosticaLivre
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
    }

    [HttpPut("{sessaoId}")]
    public async Task<ActionResult<SessaoResponseDto>> AtualizarSessao(int sessaoId, CriarSessaoDto dto)
    {
        var profId = ObterProfissionalId();
        var sessao = await _context.Sessoes
            .Include(s => s.Paciente)
            .FirstOrDefaultAsync(s => s.Id == sessaoId && s.Paciente!.ProfissionalId == profId);

        if (sessao is null)
            return NotFound(new { mensagem = "Sessão não encontrada." });

        sessao.RelatorioResumo = dto.RelatorioResumo ?? sessao.RelatorioResumo;
        sessao.HipoteseDiagnosticaLivre = dto.HipoteseDiagnosticaLivre;

        await _context.SaveChangesAsync();

        return Ok(new SessaoResponseDto
        {
            Id = sessao.Id,
            PacienteId = sessao.PacienteId,
            NumeroSessao = sessao.NumeroSessao,
            DataSessao = sessao.DataSessao,
            GravacaoAutorizada = sessao.GravacaoAutorizada,
            AudioDescartado = sessao.AudioDescartado,
            TranscricaoBruta = sessao.TranscricaoBruta,
            RelatorioResumo = sessao.RelatorioResumo,
            HipoteseDiagnosticaLivre = sessao.HipoteseDiagnosticaLivre
        });
    }

    [HttpDelete("{sessaoId}")]
    public async Task<IActionResult> ExcluirSessao(int sessaoId)
    {
        var profId = ObterProfissionalId();
        var sessao = await _context.Sessoes
            .Include(s => s.Paciente)
            .FirstOrDefaultAsync(s => s.Id == sessaoId && s.Paciente!.ProfissionalId == profId);

        if (sessao is null)
            return NotFound(new { mensagem = "Sessão não encontrada." });

        var caminhoPdf = $"paciente-{sessao.PacienteId}/sessao-{sessao.NumeroSessao:D2}.pdf";
        await _storageService.RemoverArquivoAsync(caminhoPdf);

        _context.Sessoes.Remove(sessao);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // Gera o PDF, salva cópia no Supabase Storage privado e devolve para download
    [HttpGet("{sessaoId}/pdf")]
    public async Task<IActionResult> BaixarRelatorioPdf(int sessaoId)
    {
        var profId = ObterProfissionalId();
        var sessao = await _context.Sessoes
            .Include(s => s.Paciente)
            .ThenInclude(p => p!.Profissional)
            .FirstOrDefaultAsync(s => s.Id == sessaoId && s.Paciente!.ProfissionalId == profId);

        if (sessao is null)
            return NotFound(new { mensagem = "Sessão não encontrada." });

        var prof = sessao.Paciente!.Profissional!;
        var pdfBytes = _pdfService.GerarProntuarioPdf(
            prof.NomeCompleto,
            prof.Crp,
            sessao.Paciente.IniciaisAgenda,
            sessao.NumeroSessao,
            sessao.DataSessao,
            sessao.RelatorioResumo,
            sessao.HipoteseDiagnosticaLivre
        );

        var caminhoNoBucket = $"paciente-{sessao.PacienteId}/sessao-{sessao.NumeroSessao:D2}.pdf";
        await _storageService.UploadPdfAsync(pdfBytes, caminhoNoBucket);

        var nomeArquivo = $"Prontuario_{sessao.Paciente.IniciaisAgenda}_Sessao_{sessao.NumeroSessao:D2}.pdf";
        return File(pdfBytes, "application/pdf", nomeArquivo);
    }

    // Gera um link temporário assinado (5 minutos) direto do Supabase Storage privado
    [HttpGet("{sessaoId}/pdf-url")]
    public async Task<IActionResult> ObterUrlPdfAssinada(int sessaoId)
    {
        var profId = ObterProfissionalId();
        var sessao = await _context.Sessoes
            .Include(s => s.Paciente)
            .FirstOrDefaultAsync(s => s.Id == sessaoId && s.Paciente!.ProfissionalId == profId);

        if (sessao is null)
            return NotFound(new { mensagem = "Sessão não encontrada." });

        var caminhoNoBucket = $"paciente-{sessao.PacienteId}/sessao-{sessao.NumeroSessao:D2}.pdf";
        var urlAssinada = await _storageService.GerarUrlAssinadaAsync(caminhoNoBucket, 300);
        return Ok(new { url = urlAssinada, expiraEmSegundos = 300 });
    }

    // Upload manual de qualquer PDF (TCLE assinado, laudos, prontuários externos)
    [HttpPost("paciente/{pacienteId}/upload-pdf")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadPdfPaciente(int pacienteId, IFormFile arquivo)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        if (arquivo is null || arquivo.Length == 0)
            return BadRequest(new { mensagem = "Selecione um arquivo PDF válido." });

        if (!arquivo.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) &&
            !arquivo.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { mensagem = "Apenas arquivos PDF são permitidos." });

        try
        {
            using var ms = new MemoryStream();
            await arquivo.CopyToAsync(ms);
            var pdfBytes = ms.ToArray();

            var nomeLimpo = SanitizarNomeArquivo(arquivo.FileName);
            var caminhoNoBucket = $"paciente-{pacienteId}/anexos/{DateTime.UtcNow:yyyyMMddHHmmss}_{nomeLimpo}.pdf";

            await _storageService.UploadPdfAsync(pdfBytes, caminhoNoBucket);
            var urlTemporaria = await _storageService.GerarUrlAssinadaAsync(caminhoNoBucket, 300);

            return Ok(new
            {
                mensagem = "PDF enviado com sucesso!",
                caminho = caminhoNoBucket,
                url = urlTemporaria
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensagem = ex.Message });
        }
    }

    // Lista todos os PDFs enviados manualmente para o paciente
    [HttpGet("paciente/{pacienteId}/anexos")]
    public async Task<IActionResult> ListarAnexosPdf(int pacienteId)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        try
        {
            var lista = await _storageService.ListarArquivosAsync($"paciente-{pacienteId}/anexos");
            return Ok(lista);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensagem = ex.Message });
        }
    }

    // Gera link assinado temporário (5 min) para abrir/baixar qualquer anexo
    [HttpGet("paciente/{pacienteId}/anexos/url")]
    public async Task<IActionResult> ObterUrlAnexo(int pacienteId, [FromQuery] string caminho)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        if (!caminho.StartsWith($"paciente-{pacienteId}/"))
            return Forbid();

        try
        {
            var url = await _storageService.GerarUrlAssinadaAsync(caminho, 300);
            return Ok(new { url, expiraEmSegundos = 300 });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensagem = ex.Message });
        }
    }

    // Exclui um PDF anexo do paciente no Supabase Storage privado
    [HttpDelete("paciente/{pacienteId}/anexos")]
    public async Task<IActionResult> ExcluirAnexoPdf(int pacienteId, [FromQuery] string caminho)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        if (string.IsNullOrWhiteSpace(caminho) ||
            !caminho.StartsWith($"paciente-{pacienteId}/anexos/") ||
            caminho.Contains(".."))
            return Forbid();

        try
        {
            await _storageService.RemoverArquivoAsync(caminho);
            return Ok(new { mensagem = "Documento PDF excluído com sucesso." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensagem = ex.Message });
        }
    }
}