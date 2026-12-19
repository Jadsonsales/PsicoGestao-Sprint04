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
            return Content(GerarHtmlResultado(
                false,
                "Link inválido",
                "Identificador do profissional inválido. Tente conectar novamente pelo sistema."
            ), "text/html");

        var profissional = await _context.Profissionais.FindAsync(profId);
        if (profissional is null)
            return Content(GerarHtmlResultado(
                false,
                "Profissional não encontrado",
                "Não foi possível localizar sua conta no PsicoGestão."
            ), "text/html");

        try
        {
            var refreshToken = await _googleCalendar.TrocarCodigoPorRefreshTokenAsync(code);
            profissional.GoogleRefreshToken = refreshToken;
            await _context.SaveChangesAsync();

            return Content(GerarHtmlResultado(
                true,
                "Google Calendar conectado!",
                "Sua conta foi sincronizada com sucesso ao <strong>PsicoGestão</strong>. Você já pode fechar esta aba e voltar para o sistema."
            ), "text/html");
        }
        catch
        {
            return Content(GerarHtmlResultado(
                false,
                "Erro ao conectar",
                "Não foi possível concluir a autorização com o Google. Feche esta aba e tente novamente."
            ), "text/html");
        }
    }

    private static string GerarHtmlResultado(bool sucesso, string titulo, string mensagem)
    {
        var corPrincipal = sucesso ? "#059669" : "#dc2626";
        var corFundoIcone = sucesso ? "#d1fae5" : "#fee2e2";
        var icone = sucesso ? "✓" : "✕";

        return $$"""
        <!DOCTYPE html>
        <html lang="pt-BR">
        <head>
          <meta charset="UTF-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1.0" />
          <title>PsicoGestão - {{titulo}}</title>
          <style>
            * { box-sizing: border-box; }
            body {
              margin: 0;
              font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
              background: linear-gradient(135deg, #f0f9f4 0%, #e5e7eb 100%);
              display: flex; align-items: center; justify-content: center;
              min-height: 100vh; padding: 16px; color: #1f2937;
            }
            .card {
              background: #fff; border-radius: 20px; padding: 36px 28px;
              max-width: 400px; width: 100%; text-align: center;
              box-shadow: 0 12px 30px rgba(0,0,0,0.08);
            }
            .icon {
              width: 68px; height: 68px; background: {{corFundoIcone}}; color: {{corPrincipal}};
              border-radius: 50%; display: flex; align-items: center; justify-content: center;
              font-size: 34px; font-weight: bold; margin: 0 auto 20px;
            }
            h1 { font-size: 22px; margin: 0 0 10px; color: #111827; }
            p { font-size: 15px; color: #6b7280; margin: 0 0 28px; line-height: 1.5; }
            button {
              background: {{corPrincipal}}; color: #fff; border: none; border-radius: 12px;
              padding: 14px 24px; font-size: 15px; font-weight: 600; cursor: pointer;
              width: 100%; transition: opacity 0.2s;
            }
            button:active { opacity: 0.85; }
            .brand { margin-top: 20px; font-size: 12px; color: #9ca3af; }
          </style>
        </head>
        <body>
          <div class="card">
            <div class="icon">{{icone}}</div>
            <h1>{{titulo}}</h1>
            <p>{{mensagem}}</p>
            <button onclick="window.close()">Fechar aba</button>
            <div class="brand">PsicoGestão</div>
          </div>
        </body>
        </html>
        """;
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

        // Tenta sincronizar com o Google Calendar sem impedir o agendamento local se o token expirar
        if (!string.IsNullOrWhiteSpace(profissional.GoogleRefreshToken))
        {
            try
            {
                var (eventId, meetLink) = await _googleCalendar.CriarEventoSincronizadoAsync(profissional, paciente, agendamento);
                agendamento.GoogleEventId = eventId;
                agendamento.GoogleMeetLink = meetLink;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Aviso: erro ao criar evento no Google Calendar: {ex.Message}");
            }
        }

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

        // Tenta remover do Google Calendar sem impedir o cancelamento local se falhar
        if (!string.IsNullOrWhiteSpace(agendamento.GoogleEventId) && agendamento.Profissional is not null)
        {
            try
            {
                await _googleCalendar.CancelarEventoAsync(agendamento.Profissional, agendamento.GoogleEventId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Aviso: erro ao cancelar evento no Google Calendar: {ex.Message}");
            }
        }

        // Remove a receita pendente gerada automaticamente por este agendamento
        var movsPendentes = await _context.FinanceiroMovimentacoes
            .Where(f => f.AgendamentoId == id && f.ProfissionalId == profId && !f.Pago)
            .ToListAsync();

        if (movsPendentes.Any())
            _context.FinanceiroMovimentacoes.RemoveRange(movsPendentes);

        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Agendamento cancelado com sucesso." });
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

    [HttpDelete("{id}")]
    public async Task<IActionResult> ExcluirMovimentacao(int id)
    {
        var profId = ObterProfissionalId();
        var mov = await _context.FinanceiroMovimentacoes
            .FirstOrDefaultAsync(f => f.Id == id && f.ProfissionalId == profId);

        if (mov is null)
            return NotFound(new { mensagem = "Lançamento não encontrado." });

        _context.FinanceiroMovimentacoes.Remove(mov);
        await _context.SaveChangesAsync();

        return Ok(new { mensagem = "Lançamento excluído com sucesso." });
    }
}