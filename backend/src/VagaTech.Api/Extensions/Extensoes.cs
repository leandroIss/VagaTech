using System.Security.Claims;
using Npgsql;
using VagaTech.Application.Common;
using VagaTech.Domain;

namespace VagaTech.Api.Extensions;

/// <summary>Aceita DATABASE_URL (formato postgresql://, usado por Neon/Render/Railway) ou ConnectionStrings:Default.</summary>
public static class ConexaoPostgres
{
    public static string Resolver(IConfiguration cfg)
    {
        var url = cfg["DATABASE_URL"];
        if (!string.IsNullOrWhiteSpace(url) && (url.StartsWith("postgres://") || url.StartsWith("postgresql://")))
        {
            var uri = new Uri(url);
            var credenciais = uri.UserInfo.Split(':', 2);
            var sb = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = uri.AbsolutePath.TrimStart('/'),
                Username = Uri.UnescapeDataString(credenciais[0]),
                Password = credenciais.Length > 1 ? Uri.UnescapeDataString(credenciais[1]) : "",
                SslMode = SslMode.Require
            };
            // Supabase usa uma CA própria: defina DB_TRUST_SERVER_CERTIFICATE=true se o handshake SSL falhar.
            if (cfg.GetValue<bool>("DB_TRUST_SERVER_CERTIFICATE")) sb.TrustServerCertificate = true;
            return sb.ConnectionString;
        }

        var padrao = cfg.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(padrao))
            throw new InvalidOperationException("Configure DATABASE_URL ou ConnectionStrings__Default.");
        return padrao;
    }
}

public class UsuarioAtual(IHttpContextAccessor http) : IUsuarioAtual
{
    private ClaimsPrincipal? User => http.HttpContext?.User;

    public Guid Id => Guid.TryParse(User?.FindFirst("sub")?.Value, out var id)
        ? id
        : throw new RegraDeNegocioException("NAO_AUTENTICADO", "Entre na sua conta para continuar.", 401);

    public bool EhAdmin => User?.FindFirst("role")?.Value == "Admin";
}
