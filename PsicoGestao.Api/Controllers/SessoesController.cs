using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SessoesController : ControllerBase
{
    private readonly AppDbContext _context;

    public SessoesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("paciente/{pacienteId}")]
    public async Task<ActionResult<IEnumerable<Sessao>>> GetSessoesPorPaciente(int pacienteId)
    {
        return await _context.Sessoes
            .Where(s => s.PacienteId == pacienteId)
            .Include(s => s.SessaoDiagnosticos)
                .ThenInclude(sd => sd.Diagnostico)
            .OrderByDescending(s => s.NumeroSessao)
            .ToListAsync();
    }

    [HttpGet("catalogo-cid")]
    public async Task<ActionResult<IEnumerable<DiagnosticoCatalogo>>> GetCatalogoCid()
    {
        return await _context.DiagnosticosCatalogo.ToListAsync();
    }

    [HttpGet("modelos-documentos")]
    public async Task<ActionResult<IEnumerable<DocumentoModelo>>> GetModelosDocumentos()
    {
        return await _context.DocumentosModelos.ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Sessao>> PostSessao(Sessao sessao)
    {
        var paciente = await _context.Pacientes.FindAsync(sessao.PacienteId);
        if (paciente == null) return NotFound("Paciente não encontrado.");

        if (sessao.GravacaoAutorizada && !paciente.ConsentimentoGravacaoAtivo)
        {
            return BadRequest("Bloqueio CFP/LGPD: O paciente não possui Termo de Consentimento (TCLE) ativo para gravação ou transcrição.");
        }

        if (sessao.NumeroSessao <= 0)
        {
            var ultima = await _context.Sessoes.Where(s => s.PacienteId == sessao.PacienteId).MaxAsync(s => (int?)s.NumeroSessao) ?? 0;
            sessao.NumeroSessao = ultima + 1;
        }

        _context.Sessoes.Add(sessao);
        await _context.SaveChangesAsync();
        return Ok(sessao);
    }

    [HttpGet("{sessaoId}/gerar-documento/{modeloId}")]
    public async Task<IActionResult> GerarDocumentoPreenchido(int sessaoId, int modeloId)
    {
        var sessao = await _context.Sessoes
            .Include(s => s.Paciente)
                .ThenInclude(p => p!.Profissional)
            .FirstOrDefaultAsync(s => s.Id == sessaoId);

        if (sessao == null) return NotFound("Sessão não encontrada.");

        var modelo = await _context.DocumentosModelos.FindAsync(modeloId);
        if (modelo == null) return NotFound("Modelo de documento não encontrado.");

        var html = modelo.ConteudoHtmlTemplate
            .Replace("{{PACIENTE_NOME}}", sessao.Paciente?.NomeCompleto ?? "")
            .Replace("{{SESSAO_NUMERO}}", sessao.NumeroSessao.ToString())
            .Replace("{{DATA}}", sessao.DataSessao.ToString("dd/MM/yyyy"))
            .Replace("{{RELATORIO_RESUMO}}", sessao.RelatorioResumo)
            .Replace("{{HIPOTESE_DIAGNOSTICA}}", sessao.HipoteseDiagnosticaLivre ?? "Em avaliação")
            .Replace("{{PROFISSIONAL_NOME}}", sessao.Paciente?.Profissional?.NomeCompleto ?? "")
            .Replace("{{PROFISSIONAL_CRP}}", sessao.Paciente?.Profissional?.Crp ?? "");

        return Ok(new
        {
            Titulo = modelo.Titulo,
            Tipo = modelo.TipoDocumento,
            HtmlRenderizado = html
        });
    }
}