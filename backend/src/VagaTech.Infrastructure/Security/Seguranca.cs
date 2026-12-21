using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using VagaTech.Application.Common;
using VagaTech.Domain.Entities;

namespace VagaTech.Infrastructure.Security;

public class BCryptSenhaHasher : ISenhaHasher
{
    private const int WorkFactor = 12;
    public string Hash(string senha) => BCrypt.Net.BCrypt.HashPassword(senha, WorkFactor);
    public bool Verificar(string senha, string hash) => BCrypt.Net.BCrypt.Verify(senha, hash);
}

public class JwtTokenService(IOptions<JwtOptions> opt) : ITokenService
{
    public (string Token, DateTime ExpiraEm) Gerar(Usuario u)
    {
        var o = opt.Value;
        var expira = DateTime.UtcNow.AddMinutes(o.ExpiraMinutos);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, u.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, u.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("name", u.Nome),
            new("role", u.Perfil.ToString())
        };
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key));
        var jwt = new JwtSecurityToken(o.Issuer, o.Audience, claims, expires: expira,
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expira);
    }
}
