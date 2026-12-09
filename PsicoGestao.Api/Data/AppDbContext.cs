using Microsoft.EntityFrameworkCore;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Profissional> Profissionais => Set<Profissional>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Anamnese> Anamneses => Set<Anamnese>();
    public DbSet<Sessao> Sessoes => Set<Sessao>();
    public DbSet<DiagnosticoCatalogo> DiagnosticosCatalogo => Set<DiagnosticoCatalogo>();
    public DbSet<SessaoDiagnostico> SessaoDiagnosticos => Set<SessaoDiagnostico>();
    public DbSet<DocumentoModelo> DocumentosModelos => Set<DocumentoModelo>();
    public DbSet<PacienteAnexo> PacienteAnexos => Set<PacienteAnexo>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();
    public DbSet<FinanceiroMovimentacao> FinanceiroMovimentacoes => Set<FinanceiroMovimentacao>();
    public DbSet<FinanceiroPlanejamento> FinanceiroPlanejamentos => Set<FinanceiroPlanejamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SessaoDiagnostico>()
            .HasKey(sd => new { sd.SessaoId, sd.DiagnosticoId });

        modelBuilder.Entity<Profissional>().HasIndex(p => p.Crp).IsUnique();
        modelBuilder.Entity<Profissional>().HasIndex(p => p.Email).IsUnique();
        modelBuilder.Entity<DiagnosticoCatalogo>().HasIndex(d => d.Codigo).IsUnique();

        modelBuilder.Entity<DiagnosticoCatalogo>().HasData(
            new DiagnosticoCatalogo { Id = 1, Codigo = "F32.0", Nome = "Episódio depressivo leve", Descricao = "Humor deprimido, perda de interesse e fatigabilidade reduzida." },
            new DiagnosticoCatalogo { Id = 2, Codigo = "F32.1", Nome = "Episódio depressivo moderado", Descricao = "Dificuldade continuada para desempenhar atividades sociais e profissionais." },
            new DiagnosticoCatalogo { Id = 3, Codigo = "F41.0", Nome = "Transtorno de pânico", Descricao = "Ataques recorrentes de ansiedade grave imprevisíveis." },
            new DiagnosticoCatalogo { Id = 4, Codigo = "F41.1", Nome = "Ansiedade generalizada", Descricao = "Ansiedade generalizada e persistente não restrita a circunstâncias específicas." },
            new DiagnosticoCatalogo { Id = 5, Codigo = "F43.0", Nome = "Reação aguda ao estresse", Descricao = "Transtorno transitório em resposta a estresse físico ou mental excepcional." },
            new DiagnosticoCatalogo { Id = 6, Codigo = "F51.0", Nome = "Insônia não-orgânica", Descricao = "Quantidade e/ou qualidade insatisfatória de sono por período considerável." },
            new DiagnosticoCatalogo { Id = 7, Codigo = "F90.0", Nome = "Distúrbios da atividade e da atenção (TDAH)", Descricao = "Falta de perseverança em atividades que exigem envolvimento cognitivo." }
        );

        modelBuilder.Entity<DocumentoModelo>().HasData(
            new DocumentoModelo
            {
                Id = 1,
                TipoDocumento = "PRONTUARIO",
                Titulo = "Evolução Semanal de Atendimento (Padrão)",
                ConteudoHtmlTemplate = "<h3>REGISTRO DE EVOLUÇÃO CLÍNICA</h3><p><strong>Paciente:</strong> {{PACIENTE_NOME}} | <strong>Sessão nº:</strong> {{SESSAO_NUMERO}} | <strong>Data:</strong> {{DATA}}</p><hr/><p><strong>1. Síntese dos relatos:</strong><br/>{{RELATORIO_RESUMO}}</p><p><strong>2. Hipóteses diagnósticas:</strong><br/>{{HIPOTESE_DIAGNOSTICA}}</p>"
            },
            new DocumentoModelo
            {
                Id = 2,
                TipoDocumento = "DECLARACAO",
                Titulo = "Declaração de Comparecimento em Sessão",
                ConteudoHtmlTemplate = "<h3>DECLARAÇÃO DE COMPARECIMENTO</h3><p>Declaro que <strong>{{PACIENTE_NOME}}</strong> compareceu a atendimento psicológico nesta data, das {{HORA_INICIO}} às {{HORA_FIM}}.</p><p>{{PROFISSIONAL_NOME}} - CRP {{PROFISSIONAL_CRP}}</p>"
            },
            new DocumentoModelo
            {
                Id = 3,
                TipoDocumento = "ATESTADO",
                Titulo = "Atestado Psicológico (Afastamento / Justificativa)",
                ConteudoHtmlTemplate = "<h3>ATESTADO PSICOLÓGICO</h3><p>Atesto que <strong>{{PACIENTE_NOME}}</strong> encontra-se em acompanhamento psicológico, necessitando de afastamento de suas atividades por {{DIAS_AFASTAMENTO}} dia(s) (CID: {{CODIGO_CID}}).</p><p>{{PROFISSIONAL_NOME}} - CRP {{PROFISSIONAL_CRP}}</p>"
            },
            new DocumentoModelo
            {
                Id = 4,
                TipoDocumento = "LAUDO",
                Titulo = "Laudo Psicológico (Estrutura Base CFP)",
                ConteudoHtmlTemplate = "<h3>LAUDO PSICOLÓGICO</h3><p><strong>1. Identificação:</strong> {{PACIENTE_NOME}}</p><p><strong>2. Demanda:</strong> {{QUEIXA_PRINCIPAL}}</p><p><strong>3. Procedimento:</strong> {{TOTAL_SESSOES}} sessões sob abordagem {{ABORDAGEM_TEORICA}}.</p><p><strong>4. Análise e Conclusão:</strong> [Espaço técnico]</p>"
            }
        );
    }
}
