using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.DTOs;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PacientesController : ControllerBase
{
    private readonly AppDbContext _context;

    public PacientesController(AppDbContext context) => _context = context;

    private int ObterProfissionalId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PacienteResponseDto>>> ListarMeusPacientes()
    {
        var profId = ObterProfissionalId();
        var pacientes = await _context.Pacientes
            .Where(p => p.ProfissionalId == profId && p.Ativo)
            .Select(p => new PacienteResponseDto
            {
                Id = p.Id,
                NomeCompleto = p.NomeCompleto,
                IniciaisAgenda = p.IniciaisAgenda,
                Telefone = p.Telefone ?? string.Empty,
                Email = p.Email ?? string.Empty,
                ConsentimentoGravacaoAtivo = p.ConsentimentoGravacaoAtivo,
                DataAssinaturaTcle = p.DataAssinaturaTcle,
                Ativo = p.Ativo
            })
            .ToListAsync();

        return Ok(pacientes);
    }

    [HttpPost]
    public async Task<ActionResult<PacienteResponseDto>> Criar(CriarPacienteDto dto)
    {
        var profId = ObterProfissionalId();

        var paciente = new Paciente
        {
            ProfissionalId = profId,
            NomeCompleto = dto.NomeCompleto,
            IniciaisAgenda = dto.IniciaisAgenda.ToUpperInvariant(),
            DataNascimento = dto.DataNascimento,
            Telefone = dto.Telefone,
            Email = dto.Email,
            ConsentimentoGravacaoAtivo = dto.ConsentimentoGravacaoAtivo,
            DataAssinaturaTcle = dto.ConsentimentoGravacaoAtivo ? DateTime.UtcNow : null,
            Ativo = true
        };

        _context.Pacientes.Add(paciente);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(ListarMeusPacientes), new { id = paciente.Id }, new PacienteResponseDto
        {
            Id = paciente.Id,
            NomeCompleto = paciente.NomeCompleto,
            IniciaisAgenda = paciente.IniciaisAgenda,
            Telefone = paciente.Telefone ?? string.Empty,
            Email = paciente.Email ?? string.Empty,
            ConsentimentoGravacaoAtivo = paciente.ConsentimentoGravacaoAtivo,
            DataAssinaturaTcle = paciente.DataAssinaturaTcle,
            Ativo = paciente.Ativo
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> ExcluirPaciente(int id)
    {
        var profId = ObterProfissionalId();

        var paciente = await _context.Pacientes
            .FirstOrDefaultAsync(p => p.Id == id && p.ProfissionalId == profId);

        if (paciente is null)
            return NotFound(new { mensagem = "Paciente não encontrado." });

        // 1. Remove agendamentos e movimentações financeiras ligadas a eles
        var agendamentoIds = await _context.Agendamentos
            .Where(a => a.PacienteId == id && a.ProfissionalId == profId)
            .Select(a => a.Id)
            .ToListAsync();

        if (agendamentoIds.Any())
        {
            var movs = await _context.FinanceiroMovimentacoes
                .Where(f => f.ProfissionalId == profId &&
                            f.AgendamentoId != null &&
                            agendamentoIds.Contains(f.AgendamentoId.Value))
                .ToListAsync();

            if (movs.Any())
                _context.FinanceiroMovimentacoes.RemoveRange(movs);

            var agendamentos = await _context.Agendamentos
                .Where(a => agendamentoIds.Contains(a.Id))
                .ToListAsync();

            _context.Agendamentos.RemoveRange(agendamentos);
        }

        // 2. Remove sessões e diagnósticos vinculados a elas
        var sessaoIds = await _context.Sessoes
            .Where(s => s.PacienteId == id)
            .Select(s => s.Id)
            .ToListAsync();

        if (sessaoIds.Any())
        {
            var sessaoDiags = await _context.SessaoDiagnosticos
                .Where(sd => sessaoIds.Contains(sd.SessaoId))
                .ToListAsync();

            if (sessaoDiags.Any())
                _context.SessaoDiagnosticos.RemoveRange(sessaoDiags);

            var sessoes = await _context.Sessoes
                .Where(s => sessaoIds.Contains(s.Id))
                .ToListAsync();

            _context.Sessoes.RemoveRange(sessoes);
        }

        // 3. Remove anamneses e anexos do paciente
        var anamneses = await _context.Anamneses
            .Where(a => a.PacienteId == id)
            .ToListAsync();

        if (anamneses.Any())
            _context.Anamneses.RemoveRange(anamneses);

        var anexos = await _context.PacienteAnexos
            .Where(a => a.PacienteId == id)
            .ToListAsync();

        if (anexos.Any())
            _context.PacienteAnexos.RemoveRange(anexos);

        // 4. Remove o paciente definitivamente da base
        _context.Pacientes.Remove(paciente);
        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Paciente excluído da base com sucesso." });
    }
}