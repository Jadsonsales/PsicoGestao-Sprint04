using System.Security.Claims;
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

    public SessoesController(AppDbContext context, TranscricaoPdfService pdfService)
    {
        _context = context;
        _pdfService = pdfService;
    }

    // Método auxiliar para obter o ID do profissional autenticado a partir dos claims do usuário.
    private int ObterProfissionalId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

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

    // Endpoint para registrar uma nova sessão de um paciente.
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

    // Endpoint para transcrever um arquivo de áudio enviado pelo profissional e registrar a sessão correspondente.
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

    // Endpoint para atualizar informações de uma sessão existente.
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

    // Endpoint para excluir um registro de sessão do paciente.
    [HttpDelete("{sessaoId}")]
    public async Task<IActionResult> ExcluirSessao(int sessaoId)
    {
        var profId = ObterProfissionalId();
        var sessao = await _context.Sessoes
            .Include(s => s.Paciente)
            .FirstOrDefaultAsync(s => s.Id == sessaoId && s.Paciente!.ProfissionalId == profId);

        if (sessao is null)
            return NotFound(new { mensagem = "Sessão não encontrada." });

        _context.Sessoes.Remove(sessao);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // Endpoint para baixar o relatório de uma sessão em formato PDF.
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

        var nomeArquivo = $"Prontuario_{sessao.Paciente.IniciaisAgenda}_Sessao_{sessao.NumeroSessao:D2}.pdf";
        return File(pdfBytes, "application/pdf", nomeArquivo);
    }
}