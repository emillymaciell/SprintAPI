using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Lanchonete.Api.DTOs;
using Lanchonete.Api.Models;
using Lanchonete.Api.Repositories;
using Lanchonete.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySqlConnector;

namespace Lanchonete.Api.Security;

public sealed record JwtConfig(string Issuer, string Audience, string Chave)
{
    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Chave));
}
public sealed class AuthService(IUsuarioRepository usuarios, IPasswordHasher<Usuario> hasher, JwtConfig jwt)
{
    public async Task Registrar(Credenciais dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await usuarios.Buscar(email, ct) is not null) throw Duplicado();
        var usuario = new Usuario { Email = email, Perfil = "Cliente" };
        usuario.SenhaHash = hasher.HashPassword(usuario, dto.Senha);
        try { await usuarios.Adicionar(usuario, ct); }
        catch (DbUpdateException e) when (e.InnerException is MySqlException { Number: 1062 }) { throw Duplicado(); }
    }

    public async Task<TokenSaida> Login(Credenciais dto, CancellationToken ct)
    {
        var usuario = await usuarios.Buscar(dto.Email.Trim().ToLowerInvariant(), ct);
        if (usuario is null || hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, dto.Senha) == PasswordVerificationResult.Failed)
            throw new RegraException(401, "E-mail ou senha inválidos.");
        const int minutos = 60;
        var token = new JwtSecurityToken(jwt.Issuer, jwt.Audience,
            [new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()), new Claim("role", usuario.Perfil)],
            expires: DateTime.UtcNow.AddMinutes(minutos),
            signingCredentials: new SigningCredentials(jwt.SigningKey, SecurityAlgorithms.HmacSha256));
        return new TokenSaida(new JwtSecurityTokenHandler().WriteToken(token), usuario.Perfil, minutos);
    }

    public async Task CriarAdmin(string email, string senha, CancellationToken ct)
    {
        email = email.Trim().ToLowerInvariant();
        if (await usuarios.Buscar(email, ct) is not null) return;
        var usuario = new Usuario { Email = email, Perfil = "Administrador" };
        usuario.SenhaHash = hasher.HashPassword(usuario, senha);
        await usuarios.Adicionar(usuario, ct);
    }
    private static RegraException Duplicado() => new(409, "Já existe um cadastro para esse e-mail.");
}