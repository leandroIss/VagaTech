using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace VagaTech.Api.Filters;

/// <summary>Executa o validador (FluentValidation) de cada argumento da action e responde 400 com os erros por campo.</summary>
public class ValidacaoFilter(IServiceProvider sp) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var erros = new Dictionary<string, List<string>>();

        foreach (var arg in ctx.ActionArguments.Values)
        {
            if (arg is null) continue;
            var tipo = typeof(IValidator<>).MakeGenericType(arg.GetType());
            if (sp.GetService(tipo) is not IValidator validador) continue;

            var resultado = await validador.ValidateAsync(new ValidationContext<object>(arg), ctx.HttpContext.RequestAborted);
            foreach (var f in resultado.Errors)
            {
                var campo = string.IsNullOrEmpty(f.PropertyName) ? "" : char.ToLowerInvariant(f.PropertyName[0]) + f.PropertyName[1..];
                if (!erros.TryGetValue(campo, out var lista)) erros[campo] = lista = new();
                lista.Add(f.ErrorMessage);
            }
        }

        if (erros.Count > 0)
        {
            var problema = new ValidationProblemDetails(erros.ToDictionary(k => k.Key, k => k.Value.ToArray()))
            {
                Status = 400,
                Title = "Confira os campos destacados."
            };
            problema.Extensions["codigo"] = "VALIDACAO";
            ctx.Result = new BadRequestObjectResult(problema);
            return;
        }
        await next();
    }
}
