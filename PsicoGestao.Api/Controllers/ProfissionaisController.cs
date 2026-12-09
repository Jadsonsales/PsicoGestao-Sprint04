using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProfissionaisController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProfissionaisController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Profissional>>> GetProfissionais()
    {
        return await _context.Profissionais
            .Include(p => p.PlanejamentoFinanceiro)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Profissional>> GetProfissional(int id)
    {
        var profissional = await _context.Profissionais
            .Include(p => p.PlanejamentoFinanceiro)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (profissional == null) return NotFound("Profissional não encontrado.");
        return profissional;
    }

    [HttpPost]
    public async Task<ActionResult<Profissional>> PostProfissional(Profissional profissional)
    {
        _context.Profissionais.Add(profissional);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetProfissional), new { id = profissional.Id }, profissional);
    }

    [HttpPut("{id}/planejamento-financeiro")]
    public async Task<IActionResult> SalvarPlanejamento(int id, FinanceiroPlanejamento planejamento)
    {
        var prof = await _context.Profissionais.Include(p => p.PlanejamentoFinanceiro).FirstOrDefaultAsync(p => p.Id == id);
        if (prof == null) return NotFound("Profissional não encontrado.");

        if (prof.PlanejamentoFinanceiro == null)
        {
            planejamento.ProfissionalId = id;
            _context.FinanceiroPlanejamentos.Add(planejamento);
        }
        else
        {
            prof.PlanejamentoFinanceiro.MetaProLaboreMensal = planejamento.MetaProLaboreMensal;
            prof.PlanejamentoFinanceiro.CustoFixoClinicaMensal = planejamento.CustoFixoClinicaMensal;
            prof.PlanejamentoFinanceiro.PercentualReserva13Ferias = planejamento.PercentualReserva13Ferias;
            prof.PlanejamentoFinanceiro.PercentualImpostosPj = planejamento.PercentualImpostosPj;
            prof.PlanejamentoFinanceiro.SessoesPrevistasMes = planejamento.SessoesPrevistasMes;
            prof.PlanejamentoFinanceiro.AtualizadoEm = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        var p = prof.PlanejamentoFinanceiro ?? planejamento;
        var fatorDescontos = 1m - ((p.PercentualReserva13Ferias + p.PercentualImpostosPj) / 100m);
        var faturamentoNecessario = fatorDescontos > 0 ? (p.MetaProLaboreMensal + p.CustoFixoClinicaMensal) / fatorDescontos : 0;
        var valorSugeridoSessao = p.SessoesPrevistasMes > 0 ? Math.Round(faturamentoNecessario / p.SessoesPrevistasMes, 2) : 0;

        return Ok(new
        {
            Mensagem = "Planejamento atualizado com sucesso.",
            FaturamentoBrutoNecessario = Math.Round(faturamentoNecessario, 2),
            ValorSugeridoPorSessao = valorSugeridoSessao
        });
    }
}