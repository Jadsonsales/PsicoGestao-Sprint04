using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.DTOs;
using PsicoGestao.Api.Models;
using PsicoGestao.Api.Services;

namespace PsicoGestao.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AgendamentosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly GoogleCalendarService _googleCalendar;

    public AgendamentosController(AppDbContext context, GoogleCalendarService googleCalendar)
    {
        _context = context;
        _googleCalendar = googleCalendar;
    }

    private int ObterProfissionalId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ==========================================
    // INTEGRAÇÃO OAUTH2 GOOGLE CALENDAR
    // ==========================================

    [HttpGet("google-auth-url")]
    public IActionResult ObterUrlConexaoGoogle()
    {
        var profId = ObterProfissionalId();
        var url = _googleCalendar.ObterUrlAutorizacao(profId);
        return Ok(new { urlAutorizacao = url });
    }

    [AllowAnonymous]
    [HttpGet("google-callback")]
    public async Task<IActionResult> GoogleCallback([FromQuery] string code, [FromQuery] string state)
    {
        if (!int.TryParse(state, out var profId))
            return BadRequest("Identificador do profissional inválido.");

        var profissional = await _context.Profissionais.FindAsync(profId);
        if (profissional is null) return NotFound("Profissional não encontrado.");

        var refreshToken = await _googleCalendar.TrocarCodigoPorRefreshTokenAsync(code);
        profissional.GoogleRefreshToken = refreshToken;
        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Google Calendar conectado e sincronizado com sucesso! Pode fechar esta aba." });
    }

    // ==========================================
    // AGENDAMENTOS (SIGILO POR INICIAIS + MEET)
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> ListarAgenda()
    {
        var profId = ObterProfissionalId();

        var agenda = await _context.Agendamentos
            .Include(a => a.Paciente)
            .Where(a => a.ProfissionalId == profId && a.Status != "CANCELADO")
            .OrderBy(a => a.DataInicio)
            .Select(a => new
            {
                a.Id,
                a.PacienteId,
                IniciaisPaciente = a.Paciente!.IniciaisAgenda,
                a.DataInicio,
                a.DataFim,
                a.Modalidade,
                a.Status,
                a.ValorSessao,
                a.GoogleEventId,
                a.GoogleMeetLink,
                SincronizadoGoogle = a.GoogleEventId != null
            })
            .ToListAsync();

        return Ok(agenda);
    }

    [HttpPost]
    public async Task<IActionResult> CriarAgendamento(CriarAgendamentoDto dto)
    {
        var profId = ObterProfissionalId();
        var profissional = await _context.Profissionais.FindAsync(profId);
        var paciente = await _context.Pacientes
            .FirstOrDefaultAsync(p => p.Id == dto.PacienteId && p.ProfissionalId == profId);

        if (profissional is null || paciente is null)
            return NotFound(new { mensagem = "Paciente não encontrado para este profissional." });

        var conflito = await _context.Agendamentos.AnyAsync(a =>
            a.ProfissionalId == profId &&
            a.Status != "CANCELADO" &&
            dto.DataInicio < a.DataFim &&
            dto.DataFim > a.DataInicio);

        if (conflito)
            return BadRequest(new { mensagem = "Já existe um agendamento neste intervalo de horário." });

        var agendamento = new Agendamento
        {
            ProfissionalId = profId,
            PacienteId = dto.PacienteId,
            DataInicio = dto.DataInicio,
            DataFim = dto.DataFim,
            Modalidade = dto.Modalidade.ToUpperInvariant(),
            Status = "AGENDADO",
            ValorSessao = dto.ValorSessao
        };

        var (eventId, meetLink) = await _googleCalendar.CriarEventoSincronizadoAsync(profissional, paciente, agendamento);
        agendamento.GoogleEventId = eventId;
        agendamento.GoogleMeetLink = meetLink;

        _context.Agendamentos.Add(agendamento);
        await _context.SaveChangesAsync();

        if (dto.ValorSessao > 0)
        {
            _context.FinanceiroMovimentacoes.Add(new FinanceiroMovimentacao
            {
                ProfissionalId = profId,
                AgendamentoId = agendamento.Id,
                Tipo = "RECEITA",
                Categoria = "Sessão Clínica",
                Descricao = $"Sessão agendada ({paciente.IniciaisAgenda})",
                Valor = dto.ValorSessao,
                DataVencimento = dto.DataInicio,
                Pago = false
            });
            await _context.SaveChangesAsync();
        }

        return Ok(new
        {
            agendamento.Id,
            IniciaisPaciente = paciente.IniciaisAgenda,
            agendamento.DataInicio,
            agendamento.DataFim,
            agendamento.Modalidade,
            agendamento.GoogleEventId,
            agendamento.GoogleMeetLink,
            SincronizadoGoogle = agendamento.GoogleEventId != null
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> CancelarAgendamento(int id)
    {
        var profId = ObterProfissionalId();
        var agendamento = await _context.Agendamentos
            .Include(a => a.Profissional)
            .FirstOrDefaultAsync(a => a.Id == id && a.ProfissionalId == profId);

        if (agendamento is null) return NotFound();

        agendamento.Status = "CANCELADO";
        await _googleCalendar.CancelarEventoAsync(agendamento.Profissional!, agendamento.GoogleEventId);
        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Agendamento cancelado localmente e removido do Google Calendar." });
    }
}

// ==========================================
// MÓDULO FINANCEIRO
// ==========================================

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FinanceiroController : ControllerBase
{
    private readonly AppDbContext _context;

    public FinanceiroController(AppDbContext context) => _context = context;

    private int ObterProfissionalId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> ListarMovimentacoes()
    {
        var profId = ObterProfissionalId();
        var lista = await _context.FinanceiroMovimentacoes
            .Where(f => f.ProfissionalId == profId)
            .OrderByDescending(f => f.DataVencimento)
            .ToListAsync();

        var totalReceitasPagas = lista.Where(f => f.Tipo == "RECEITA" && f.Pago).Sum(f => f.Valor);
        var totalReceitasPendentes = lista.Where(f => f.Tipo == "RECEITA" && !f.Pago).Sum(f => f.Valor);
        var totalDespesas = lista.Where(f => f.Tipo == "DESPESA").Sum(f => f.Valor);

        return Ok(new
        {
            Resumo = new
            {
                ReceitasPagas = totalReceitasPagas,
                ReceitasPendentes = totalReceitasPendentes,
                Despesas = totalDespesas,
                SaldoLiquido = totalReceitasPagas - totalDespesas
            },
            Movimentacoes = lista
        });
    }

    [HttpPost]
    public async Task<IActionResult> CriarMovimentacao(CriarMovimentacaoDto dto)
    {
        var mov = new FinanceiroMovimentacao
        {
            ProfissionalId = ObterProfissionalId(),
            Tipo = dto.Tipo.ToUpperInvariant(),
            Categoria = dto.Categoria,
            Descricao = dto.Descricao,
            Valor = dto.Valor,
            DataVencimento = dto.DataVencimento,
            Pago = dto.Pago
        };

        _context.FinanceiroMovimentacoes.Add(mov);
        await _context.SaveChangesAsync();
        return Ok(mov);
    }

    [HttpPatch("{id}/pagar")]
    public async Task<IActionResult> MarcarComoPago(int id)
    {
        var profId = ObterProfissionalId();
        var mov = await _context.FinanceiroMovimentacoes
            .FirstOrDefaultAsync(f => f.Id == id && f.ProfissionalId == profId);

        if (mov is null) return NotFound();

        mov.Pago = true;
        await _context.SaveChangesAsync();
        return Ok(mov);
    }
}