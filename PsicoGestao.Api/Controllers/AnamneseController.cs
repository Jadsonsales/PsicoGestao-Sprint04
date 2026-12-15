using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

public class SalvarAnamneseDto
{
    [Required]
    public string QueixaPrincipal { get; set; } = string.Empty;
    public string? HistoricoClinico { get; set; }
    public string? HistoricoFamiliar { get; set; }
    public string? ExpectativasTerapia { get; set; }
    public string? ObservacoesGerais { get; set; }
}

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AnamneseController : ControllerBase
{
    private readonly AppDbContext _context;

    public AnamneseController(AppDbContext context) => _context = context;

    private int ObterProfissionalId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("paciente/{pacienteId}")]
    public async Task<IActionResult> ObterPorPaciente(int pacienteId)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        var anamnese = await _context.Anamneses.FirstOrDefaultAsync(a => a.PacienteId == pacienteId);
        return Ok(anamnese);
    }

    [HttpPut("paciente/{pacienteId}")]
    public async Task<IActionResult> SalvarAnamnese(int pacienteId, [FromBody] SalvarAnamneseDto dto)
    {
        var profId = ObterProfissionalId();
        var pertence = await _context.Pacientes.AnyAsync(p => p.Id == pacienteId && p.ProfissionalId == profId);
        if (!pertence) return Forbid();

        var existente = await _context.Anamneses.FirstOrDefaultAsync(a => a.PacienteId == pacienteId);

        if (existente is null)
        {
            existente = new Anamnese
            {
                PacienteId = pacienteId,
                QueixaPrincipal = dto.QueixaPrincipal,
                HistoricoClinico = dto.HistoricoClinico,
                HistoricoFamiliar = dto.HistoricoFamiliar,
                ExpectativasTerapia = dto.ExpectativasTerapia,
                ObservacoesGerais = dto.ObservacoesGerais,
                AtualizadoEm = DateTime.UtcNow
            };
            _context.Anamneses.Add(existente);
        }
        else
        {
            existente.QueixaPrincipal = dto.QueixaPrincipal;
            existente.HistoricoClinico = dto.HistoricoClinico;
            existente.HistoricoFamiliar = dto.HistoricoFamiliar;
            existente.ExpectativasTerapia = dto.ExpectativasTerapia;
            existente.ObservacoesGerais = dto.ObservacoesGerais;
            existente.AtualizadoEm = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return Ok(existente);
    }
}