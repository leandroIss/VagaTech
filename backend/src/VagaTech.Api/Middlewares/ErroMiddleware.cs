using Microsoft.AspNetCore.Mvc;
using Npgsql;
using VagaTech.Domain;

namespace VagaTech.Api.Middlewares;

/// <summary>Converte exceções em ProblemDetails (RFC 7807) com um campo "codigo" estável. Nunca devolve stack trace.</summary>
public class ErroMiddleware(RequestDelegate next, ILogger<ErroMiddleware> log)
{
    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (RegraDeNegocioException ex)
        {
            await Escrever(ctx, ex.StatusHttp, ex.Codigo, ex.Message);
        }
        catch (Exception ex) when (MapearBanco(ex) is not null)
        {
            var (status, codigo, mensagem) = MapearBanco(ex)!.Value;
            await Escrever(ctx, status, codigo, mensagem);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Erro não tratado em {Metodo} {Caminho}", ctx.Request.Method, ctx.Request.Path);
            await Escrever(ctx, 500, "ERRO_INTERNO", "Algo deu errado do nosso lado. Tente novamente em instantes.");
        }
    }

    /// <summary>Violações detectadas pelo PostgreSQL (a última linha de defesa das regras de negócio).</summary>
    private static (int Status, string Codigo, string Mensagem)? MapearBanco(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException!)
        {
            if (e is PostgresException pg)
                return pg.SqlState switch
                {
                    "23P01" => (409, "PERIODO_INDISPONIVEL", "O espaço já está reservado em parte desse período."),
                    "40001" or "40P01" => (409, "CONFLITO_CONCORRENCIA", "Outra operação alterou esses dados ao mesmo tempo. Tente novamente."),
                    "23505" => (409, "REGISTRO_DUPLICADO", "Esse registro já existe."),
                    _ => null
                };
            if (e.InnerException is null) break;
        }
        return null;
    }

    private static Task Escrever(HttpContext ctx, int status, string codigo, string mensagem)
    {
        if (ctx.Response.HasStarted) return Task.CompletedTask;
        ctx.Response.Clear();
        ctx.Response.StatusCode = status;
        var problema = new ProblemDetails { Status = status, Title = mensagem, Type = $"https://httpstatuses.io/{status}" };
        problema.Extensions["codigo"] = codigo;
        return ctx.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
    }
}
