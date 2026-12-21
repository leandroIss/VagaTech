using Microsoft.EntityFrameworkCore;
using VagaTech.Application.Common;
using VagaTech.Application.Dtos;
using VagaTech.Domain;
using VagaTech.Domain.Entities;
using VagaTech.Domain.Enums;

namespace VagaTech.Application.Services;

public class AuthService(IAppDbContext db, ISenhaHasher hasher, ITokenService tokens, IUsuarioAtual atual)
{
    public async Task<AuthResponse> RegistrarAsync(RegistroRequest r, CancellationToken ct)
    {
        var email = Normalizar(r.Email);
        if (await db.Usuarios.AnyAsync(u => u.Email == email, ct))
            throw new RegraDeNegocioException("EMAIL_JA_CADASTRADO", "Já existe uma conta com esse e-mail.", 409);

        var usuario = new Usuario
        {
            Nome = r.Nome.Trim(),
            Email = email,
            SenhaHash = hasher.Hash(r.Senha),
            AceitouTermosEm = DateTime.UtcNow
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);
        return Resposta(usuario);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        var email = Normalizar(r.Email);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email && u.Ativo, ct);

        if (usuario is null)
        {
            hasher.Hash(r.Senha); // custo parecido com o de uma verificação: não revela se o e-mail existe
            throw CredenciaisInvalidas();
        }
        if (!hasher.Verificar(r.Senha, usuario.SenhaHash)) throw CredenciaisInvalidas();
        return Resposta(usuario);
    }

    public async Task<UsuarioDto> MeAsync(CancellationToken ct)
    {
        var uid = atual.Id;
        var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == uid && u.Ativo, ct)
            ?? throw new RegraDeNegocioException("NAO_AUTENTICADO", "Sessão inválida. Entre novamente.", 401);
        return ParaDto(usuario);
    }

    public static UsuarioDto ParaDto(Usuario u)
    {
        var pro = u.ProVigente(DateTime.UtcNow);
        return new UsuarioDto(u.Id, u.Nome, u.Email, pro ? Plano.Pro : Plano.Free, pro ? u.PlanoExpiraEm : null, u.Perfil);
    }

    private AuthResponse Resposta(Usuario u)
    {
        var (token, expira) = tokens.Gerar(u);
        return new AuthResponse(token, expira, ParaDto(u));
    }

    private static string Normalizar(string email) => email.Trim().ToLowerInvariant();

    private static RegraDeNegocioException CredenciaisInvalidas() =>
        new("CREDENCIAIS_INVALIDAS", "E-mail ou senha incorretos.", 401);
}
