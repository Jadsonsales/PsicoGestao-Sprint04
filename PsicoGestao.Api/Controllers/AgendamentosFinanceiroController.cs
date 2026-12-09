using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgendamentosController : ControllerBase
{
    private readonly AppDbContext _context;

    public AgendamentosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetAgendamentos([FromQuery] int? profissionalId)
    {
        var query = _context.Agendamentos.Include(a => a.Paciente).AsQueryable();
        if (profissionalId.HasValue)
            query = query.Where(a => a.ProfissionalId == profissionalId.Value);

        return await query.Select(a => new
        {
            a.Id,
            a.DataInicio,
            a.DataFim,
            PacienteIniciais = a.Paciente != null ? a.Paciente.IniciaisAgenda : "N/I",
            a.PacienteId,
            a.Modalidade,
            a.Status,
            a.ValorSessao,
            a.GoogleMeetLink
        }).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<Agendamento>> PostAgendamento(Agendamento agendamento)
    {
        var paciente = await _context.Pacientes.FindAsync(agendamento.PacienteId);
        if (paciente == null) return NotFound("Paciente não encontrado.");

        if (agendamento.Modalidade.ToUpper() == "ONLINE" && string.IsNullOrEmpty(agendamento.GoogleMeetLink))
        {
            agendamento.GoogleMeetLink = $"https://meet.google.com/psico-{Guid.NewGuid().ToString()[..8]}";
        }

        _context.Agendamentos.Add(agendamento);
        await _context.SaveChangesAsync();

        if (agendamento.ValorSessao > 0)
        {
            _context.FinanceiroMovimentacoes.Add(new FinanceiroMovimentacao
            {
                ProfissionalId = agendamento.ProfissionalId,
                AgendamentoId = agendamento.Id,
                Tipo = "RECEITA",
                Categoria = "Atendimento Clínico",
                Descricao = $"Sessão - {paciente.IniciaisAgenda}",
                Valor = agendamento.ValorSessao,
                DataVencimento = agendamento.DataInicio,
                Pago = false
            });
            await _context.SaveChangesAsync();
        }

        return Ok(agendamento);
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> AtualizarStatus(int id, [FromBody] string novoStatus)
    {
        var agendamento = await _context.Agendamentos.FindAsync(id);
        if (agendamento == null) return NotFound();

        agendamento.Status = novoStatus.ToUpper();
        await _context.SaveChangesAsync();
        return Ok(agendamento);
    }
}

[ApiController]
[Route("api/[controller]")]
public class FinanceiroController : ControllerBase
{
    private readonly AppDbContext _context;

    public FinanceiroController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("resumo/{profissionalId}")]
    public async Task<IActionResult> GetResumoFinanceiro(int profissionalId)
    {
        var movimentacoes = await _context.FinanceiroMovimentacoes
            .Where(m => m.ProfissionalId == profissionalId)
            .ToListAsync();

        var receitasPagas = movimentacoes.Where(m => m.Tipo == "RECEITA" && m.Pago).Sum(m => m.Valor);
        var receitasPendentes = movimentacoes.Where(m => m.Tipo == "RECEITA" && !m.Pago).Sum(m => m.Valor);
        var despesasClinica = movimentacoes.Where(m => m.Tipo == "DESPESA_CLINICA").Sum(m => m.Valor);
        var despesasPessoais = movimentacoes.Where(m => m.Tipo == "DESPESA_PESSOAL").Sum(m => m.Valor);

        return Ok(new
        {
            ReceitasRecebidas = receitasPagas,
            ReceitasAReceber = receitasPendentes,
            DespesasClinica = despesasClinica,
            DespesasPessoais = despesasPessoais,
            SaldoLiquidoClinica = receitasPagas - despesasClinica,
            Movimentacoes = movimentacoes.OrderByDescending(m => m.DataVencimento)
        });
    }

    [HttpPost("movimentacao")]
    public async Task<ActionResult<FinanceiroMovimentacao>> PostMovimentacao(FinanceiroMovimentacao mov)
    {
        _context.FinanceiroMovimentacoes.Add(mov);
        await _context.SaveChangesAsync();
        return Ok(mov);
    }

    [HttpPatch("movimentacao/{id}/pagar")]
    public async Task<IActionResult> MarcarComoPago(int id)
    {
        var mov = await _context.FinanceiroMovimentacoes.FindAsync(id);
        if (mov == null) return NotFound();

        mov.Pago = true;
        await _context.SaveChangesAsync();
        return Ok(mov);
    }
}