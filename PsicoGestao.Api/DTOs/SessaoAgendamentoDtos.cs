using System.ComponentModel.DataAnnotations;

namespace PsicoGestao.Api.DTOs;

public class CriarSessaoDto
{
    [Required]
    public int PacienteId { get; set; }
    public int? NumeroSessao { get; set; }
    public DateTime DataSessao { get; set; } = DateTime.UtcNow;
    public bool GravacaoAutorizada { get; set; }
    public bool AudioDescartado { get; set; }
    public string? TranscricaoBruta { get; set; }
    public string? RelatorioResumo { get; set; }
    public string? HipoteseDiagnosticaLivre { get; set; }
}

public class SessaoResponseDto
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public int NumeroSessao { get; set; }
    public DateTime DataSessao { get; set; }
    public bool GravacaoAutorizada { get; set; }
    public bool AudioDescartado { get; set; }
    public string? TranscricaoBruta { get; set; }
    public string? RelatorioResumo { get; set; }
    public string? HipoteseDiagnosticaLivre { get; set; }
}

public class CriarAgendamentoDto
{
    [Required]
    public int PacienteId { get; set; }
    [Required]
    public DateTime DataInicio { get; set; }
    [Required]
    public DateTime DataFim { get; set; }
    public string Modalidade { get; set; } = "ONLINE";
    public decimal ValorSessao { get; set; }
}