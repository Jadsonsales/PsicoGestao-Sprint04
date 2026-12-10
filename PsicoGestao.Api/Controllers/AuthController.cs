using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PsicoGestao.Api.Data;
using PsicoGestao.Api.DTOs;
using PsicoGestao.Api.Models;

namespace PsicoGestao.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<Profissional> _hasher = new();

    public AuthController(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    [HttpPost("cadastro")]
    public async Task<ActionResult<AuthResponseDto>> Cadastro(CadastroProfissionalDto dto)
    {
        if (await _context.Profissionais.AnyAsync(p => p.Email == dto.Email))
            return BadRequest(new { mensagem = "Já existe um profissional cadastrado com este e-mail." });

        var profissional = new Profissional
        {
            NomeCompleto = dto.NomeCompleto,
            Crp = dto.Crp,
            Email = dto.Email,
            AbordagemTeorica = dto.AbordagemTeorica,
            Perfil = "PSICOLOGO"
        };

        profissional.SenhaHash = _hasher.HashPassword(profissional, dto.Senha);

        _context.Profissionais.Add(profissional);
        await _context.SaveChangesAsync();

        return Ok(GerarTokenResponse(profissional));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var profissional = await _context.Profissionais.FirstOrDefaultAsync(p => p.Email == dto.Email);
        if (profissional is null)
            return Unauthorized(new { mensagem = "E-mail ou senha inválidos." });

        var resultado = _hasher.VerifyHashedPassword(profissional, profissional.SenhaHash, dto.Senha);
        if (resultado == PasswordVerificationResult.Failed)
            return Unauthorized(new { mensagem = "E-mail ou senha inválidos." });

        return Ok(GerarTokenResponse(profissional));
    }

    private AuthResponseDto GerarTokenResponse(Profissional profissional)
    {
        var jwtKey = _config["Jwt:Key"] ?? "ChaveSuperSecretaPsicoGestao2026_Minimo32Chars!";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiraEm = DateTime.UtcNow.AddHours(8);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, profissional.Id.ToString()),
            new Claim(ClaimTypes.Email, profissional.Email),
            new Claim(ClaimTypes.Name, profissional.NomeCompleto),
            new Claim(ClaimTypes.Role, profissional.Perfil),
            new Claim("crp", profissional.Crp)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "PsicoGestaoApi",
            audience: _config["Jwt:Audience"] ?? "PsicoGestaoWeb",
            claims: claims,
            expires: expiraEm,
            signingCredentials: creds
        );

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiraEm = expiraEm,
            ProfissionalId = profissional.Id,
            NomeCompleto = profissional.NomeCompleto,
            Crp = profissional.Crp,
            Email = profissional.Email
        };
    }
}