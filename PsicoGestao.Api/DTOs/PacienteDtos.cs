using System.ComponentModel.DataAnnotations;

namespace PsicoGestao.Api.DTOs;

public class CriarPacienteDto
{
    [Required]
    public string NomeCompleto { get; set; } = string.Empty;

    [Required, MaxLength(15)]
    public string IniciaisAgenda { get; set; } = string.Empty;

    public DateTime? DataNascimento { get; set; }
    public string Telefone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool ConsentimentoGravacaoAtivo { get; set; }
}

public class PacienteResponseDto
{
    public int Id { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public string IniciaisAgenda { get; set; } = string.Empty;
    public string Telefone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool ConsentimentoGravacaoAtivo { get; set; }
    public DateTime? DataAssinaturaTcle { get; set; }
    public bool Ativo { get; set; }
}