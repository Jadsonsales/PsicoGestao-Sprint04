using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PsicoGestao.Api.Models;

public class Profissional
{
    public int Id { get; set; }
    [Required, MaxLength(150)] public string NomeCompleto { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Crp { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Email { get; set; } = string.Empty;
    [MaxLength(100)] public string? AbordagemTeorica { get; set; }
    public string SenhaHash { get; set; } = string.Empty;
    public string Perfil { get; set; } = "PSICOLOGO";
    public string? GoogleRefreshToken { get; set; }
    public string? ResetToken { get; set; }
    public DateTime? ResetTokenExpiracao { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public ICollection<Paciente> Pacientes { get; set; } = new List<Paciente>();
    public FinanceiroPlanejamento? PlanejamentoFinanceiro { get; set; }
}

public class Paciente
{
    public int Id { get; set; }
    public int ProfissionalId { get; set; }
    public Profissional? Profissional { get; set; }

    [Required, MaxLength(150)] public string NomeCompleto { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string IniciaisAgenda { get; set; } = string.Empty;
    public DateTime? DataNascimento { get; set; }
    [MaxLength(20)] public string? Telefone { get; set; }
    [MaxLength(150)] public string? Email { get; set; }

    public bool ConsentimentoGravacaoAtivo { get; set; } = false;
    public DateTime? DataAssinaturaTcle { get; set; }
    [MaxLength(255)] public string? CaminhoTclePdf { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public Anamnese? Anamnese { get; set; }
    public ICollection<Sessao> Sessoes { get; set; } = new List<Sessao>();
    public ICollection<PacienteAnexo> Anexos { get; set; } = new List<PacienteAnexo>();
}

public class Anamnese
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }

    [Required] public string QueixaPrincipal { get; set; } = string.Empty;
    public string? HistoricoClinico { get; set; }
    public string? HistoricoFamiliar { get; set; }
    public string? ExpectativasTerapia { get; set; }
    public string? ObservacoesGerais { get; set; }
    public DateTime AtualizadoEm { get; set; } = DateTime.UtcNow;
}

public class Sessao
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }

    public int NumeroSessao { get; set; }
    public DateTime DataSessao { get; set; }

    public bool GravacaoAutorizada { get; set; } = false;
    public bool AudioDescartado { get; set; } = true;

    public string? TranscricaoBruta { get; set; }
    [Required] public string RelatorioResumo { get; set; } = string.Empty;
    public string? HipoteseDiagnosticaLivre { get; set; }
    [MaxLength(255)] public string? CaminhoRelatorioPdf { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public ICollection<SessaoDiagnostico> SessaoDiagnosticos { get; set; } = new List<SessaoDiagnostico>();
}

public class DiagnosticoCatalogo
{
    public int Id { get; set; }
    [Required, MaxLength(20)] public string Codigo { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
}

public class SessaoDiagnostico
{
    public int SessaoId { get; set; }
    public Sessao? Sessao { get; set; }

    public int DiagnosticoId { get; set; }
    public DiagnosticoCatalogo? Diagnostico { get; set; }

    [MaxLength(255)] public string? ObservacaoEspecifica { get; set; }
}

public class DocumentoModelo
{
    public int Id { get; set; }
    public int? ProfissionalId { get; set; }
    public Profissional? Profissional { get; set; }

    [Required, MaxLength(30)] public string TipoDocumento { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Titulo { get; set; } = string.Empty;
    [Required] public string ConteudoHtmlTemplate { get; set; } = string.Empty;
    public DateTime AtualizadoEm { get; set; } = DateTime.UtcNow;
}

public class PacienteAnexo
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }

    [Required, MaxLength(40)] public string Categoria { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Titulo { get; set; } = string.Empty;
    [MaxLength(100)] public string? EspecialidadeOrigem { get; set; }
    public string? ObservacoesClinicas { get; set; }
    [Required, MaxLength(255)] public string CaminhoArquivo { get; set; } = string.Empty;
    public DateTime? DataDocumento { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

public class Agendamento
{
    public int Id { get; set; }
    public int ProfissionalId { get; set; }
    public Profissional? Profissional { get; set; }

    public int PacienteId { get; set; }
    public Paciente? Paciente { get; set; }

    public int? SessaoId { get; set; }
    public Sessao? Sessao { get; set; }

    public DateTime DataInicio { get; set; }
    public DateTime DataFim { get; set; }
    [Required, MaxLength(20)] public string Modalidade { get; set; } = "ONLINE";
    [Required, MaxLength(20)] public string Status { get; set; } = "AGENDADO";
    [Column(TypeName = "decimal(10,2)")] public decimal ValorSessao { get; set; }

    [MaxLength(255)] public string? GoogleEventId { get; set; }
    [MaxLength(255)] public string? GoogleMeetLink { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

public class FinanceiroMovimentacao
{
    public int Id { get; set; }
    public int ProfissionalId { get; set; }
    public Profissional? Profissional { get; set; }

    public int? AgendamentoId { get; set; }
    public Agendamento? Agendamento { get; set; }

    [Required, MaxLength(30)] public string Tipo { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Categoria { get; set; } = string.Empty;
    [Required, MaxLength(200)] public string Descricao { get; set; } = string.Empty;
    [Column(TypeName = "decimal(10,2)")] public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public bool Pago { get; set; } = false;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}

public class FinanceiroPlanejamento
{
    public int Id { get; set; }
    public int ProfissionalId { get; set; }
    public Profissional? Profissional { get; set; }

    [Column(TypeName = "decimal(10,2)")] public decimal MetaProLaboreMensal { get; set; }
    [Column(TypeName = "decimal(10,2)")] public decimal CustoFixoClinicaMensal { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal PercentualReserva13Ferias { get; set; } = 16.67m;
    [Column(TypeName = "decimal(5,2)")] public decimal PercentualImpostosPj { get; set; } = 6.00m;
    public int SessoesPrevistasMes { get; set; } = 60;
    public DateTime AtualizadoEm { get; set; } = DateTime.UtcNow;
}