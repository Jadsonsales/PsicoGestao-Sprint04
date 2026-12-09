using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PacientesController : ControllerBase
{
    private readonly AppDbContext _context;

    public PacientesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Paciente>>> GetPacientes([FromQuery] int? profissionalId)
    {
        var query = _context.Pacientes.Include(p => p.Anamnese).AsQueryable();
        if (profissionalId.HasValue)
            query = query.Where(p => p.ProfissionalId == profissionalId.Value);

        return await query.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Paciente>> GetPaciente(int id)
    {
        var paciente = await _context.Pacientes
            .Include(p => p.Anamnese)
            .Include(p => p.Sessoes)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (paciente == null) return NotFound("Paciente não encontrado.");
        return paciente;
    }

    [HttpPost]
    public async Task<ActionResult<Paciente>> PostPaciente(Paciente paciente)
    {
        if (paciente.ConsentimentoGravacaoAtivo && !paciente.DataAssinaturaTcle.HasValue)
            paciente.DataAssinaturaTcle = DateTime.UtcNow;

        _context.Pacientes.Add(paciente);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPaciente), new { id = paciente.Id }, paciente);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> PutPaciente(int id, Paciente paciente)
    {
        if (id != paciente.Id) return BadRequest("ID divergente.");

        _context.Entry(paciente).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}/anamnese")]
    public async Task<IActionResult> SalvarAnamnese(int id, Anamnese anamnese)
    {
        var paciente = await _context.Pacientes.Include(p => p.Anamnese).FirstOrDefaultAsync(p => p.Id == id);
        if (paciente == null) return NotFound("Paciente não encontrado.");

        if (paciente.Anamnese == null)
        {
            anamnese.PacienteId = id;
            _context.Anamneses.Add(anamnese);
        }
        else
        {
            paciente.Anamnese.QueixaPrincipal = anamnese.QueixaPrincipal;
            paciente.Anamnese.HistoricoClinico = anamnese.HistoricoClinico;
            paciente.Anamnese.HistoricoFamiliar = anamnese.HistoricoFamiliar;
            paciente.Anamnese.ExpectativasTerapia = anamnese.ExpectativasTerapia;
            paciente.Anamnese.ObservacoesGerais = anamnese.ObservacoesGerais;
            paciente.Anamnese.AtualizadoEm = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return Ok(paciente.Anamnese ?? anamnese);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePaciente(int id)
    {
        var paciente = await _context.Pacientes.FindAsync(id);
        if (paciente == null) return NotFound();

        _context.Pacientes.Remove(paciente);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}