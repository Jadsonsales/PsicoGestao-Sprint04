using System.ComponentModel.DataAnnotations;

namespace PsicoGestao.Api.DTOs;

public class CadastroProfissionalDto
{
    [Required(ErrorMessage = "O nome completo é obrigatório.")]
    public string NomeCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "O CRP é obrigatório.")]
    public string Crp { get; set; } = string.Empty;

    [Required, EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6, ErrorMessage = "A senha deve ter no mínimo 6 caracteres.")]
    public string Senha { get; set; } = string.Empty;

    public string AbordagemTeorica { get; set; } = string.Empty;
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Senha { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiraEm { get; set; }
    public int ProfissionalId { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public string Crp { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}