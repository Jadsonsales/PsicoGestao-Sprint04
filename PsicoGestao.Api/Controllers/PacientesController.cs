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
}