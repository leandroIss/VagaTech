using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VagaTech.Application.Common;
using VagaTech.Application.Dtos;
using VagaTech.Application.Services;

namespace VagaTech.Api.Controllers;

[ApiController, Route("api/auth"), Produces("application/json")]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Cria a conta (plano Free) e já devolve o token.</summary>
    [HttpPost("registro"), EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), 201)]
    public async Task<ActionResult<AuthResponse>> Registro(RegistroRequest req, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await auth.RegistrarAsync(req, ct));

    [HttpPost("login"), EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req, CancellationToken ct) =>
        await auth.LoginAsync(req, ct);

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UsuarioDto>> Me(CancellationToken ct) => await auth.MeAsync(ct);
}

[ApiController, Route("api/espacos"), Produces("application/json")]
public class EspacosController(EspacoService espacos) : ControllerBase
{
    /// <summary>Lista com filtros e paginação. Destacados primeiro (Pro antes de Free), depois os mais recentes.</summary>
    [HttpGet]
    public async Task<ActionResult<Paginado<EspacoResponse>>> Listar([FromQuery] EspacoFiltro filtro, CancellationToken ct) =>
        Ok(await espacos.ListarAsync(filtro, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EspacoDetalheResponse>> Obter(Guid id, CancellationToken ct) =>
        await espacos.ObterAsync(id, ct);

    /// <summary>Valor mensal sugerido (regra de negócio): R$ por m² + R$ por pessoa/dia.</summary>
    [HttpGet("sugestao-valor")]
    public ActionResult<SugestaoValorResponse> SugestaoValor([FromQuery] decimal areaM2, [FromQuery] int fluxoDiario) =>
        espacos.SugerirValor(areaM2, fluxoDiario);

    [HttpGet("meus"), Authorize]
    public async Task<ActionResult<IReadOnlyList<MeuEspacoResponse>>> Meus(CancellationToken ct) =>
        Ok(await espacos.MeusAsync(ct));

    /// <summary>Plano Free: 1 espaço ativo. No segundo, responde 403 LIMITE_PLANO_FREE.</summary>
    [HttpPost, Authorize]
    [ProducesResponseType(typeof(EspacoResponse), 201)]
    public async Task<ActionResult<EspacoResponse>> Criar(EspacoRequest req, CancellationToken ct)
    {
        var criado = await espacos.CriarAsync(req, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:guid}"), Authorize]
    public async Task<ActionResult<EspacoResponse>> Atualizar(Guid id, EspacoRequest req, CancellationToken ct) =>
        await espacos.AtualizarAsync(id, req, ct);

    /// <summary>Soft delete (Ativo = false). Dono ou Admin.</summary>
    [HttpDelete("{id:guid}"), Authorize]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        await espacos.ExcluirAsync(id, ct);
        return NoContent();
    }

    /// <summary>Pro: destaque incluso (até 3 ao mesmo tempo). Free: compra avulsa simulada (1 por vez).</summary>
    [HttpPost("{id:guid}/destaque"), Authorize]
    public async Task<ActionResult<DestaqueResponse>> Destacar(Guid id, DestaqueRequest req, CancellationToken ct) =>
        await espacos.DestacarAsync(id, req.Dias, ct);

    [HttpDelete("{id:guid}/destaque"), Authorize]
    public async Task<IActionResult> RemoverDestaque(Guid id, CancellationToken ct)
    {
        await espacos.RemoverDestaqueAsync(id, ct);
        return NoContent();
    }
}

[ApiController, Route("api/reservas"), Authorize, Produces("application/json")]
public class ReservasController(ReservaService reservas) : ControllerBase
{
    /// <summary>Cria a reserva (Pendente). Valida overbooking e calcula bruto, taxa e líquido.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ReservaResponse), 201)]
    public async Task<ActionResult<ReservaResponse>> Criar(ReservaRequest req, CancellationToken ct)
    {
        var criada = await reservas.CriarAsync(req, ct);
        return CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada);
    }

    [HttpGet("minhas")]
    public async Task<ActionResult<Paginado<ReservaResponse>>> Minhas([FromQuery] ReservaFiltro f, CancellationToken ct) =>
        Ok(await reservas.MinhasAsync(f, ct));

    [HttpGet("recebidas")]
    public async Task<ActionResult<Paginado<ReservaResponse>>> Recebidas([FromQuery] ReservaFiltro f, CancellationToken ct) =>
        Ok(await reservas.RecebidasAsync(f, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReservaResponse>> Obter(Guid id, CancellationToken ct) =>
        await reservas.ObterAsync(id, ct);

    [HttpPost("{id:guid}/confirmar")]
    public async Task<ActionResult<ReservaResponse>> Confirmar(Guid id, CancellationToken ct) =>
        await reservas.ConfirmarAsync(id, ct);

    [HttpPost("{id:guid}/recusar")]
    public async Task<ActionResult<ReservaResponse>> Recusar(Guid id, MotivoRequest? body, CancellationToken ct) =>
        await reservas.RecusarAsync(id, body?.Motivo, ct);

    [HttpPost("{id:guid}/cancelar")]
    public async Task<ActionResult<ReservaResponse>> Cancelar(Guid id, MotivoRequest? body, CancellationToken ct) =>
        await reservas.CancelarAsync(id, body?.Motivo, ct);
}

[ApiController, Route("api/planos"), Produces("application/json")]
public class PlanosController(AssinaturaService assinaturas) : ControllerBase
{
    [HttpGet]
    public ActionResult<PlanosResponse> Listar() => assinaturas.Planos();
}

[ApiController, Route("api/assinaturas"), Produces("application/json")]
public class AssinaturasController(AssinaturaService assinaturas, IConfiguration cfg, ILogger<AssinaturasController> log) : ControllerBase
{
    [HttpGet("minha"), Authorize]
    public async Task<ActionResult<MinhaAssinaturaResponse>> Minha(CancellationToken ct) =>
        await assinaturas.MinhaAsync(ct);

    /// <summary>Checkout simulado. A integração real chega pelo webhook do gateway.</summary>
    [HttpPost("upgrade"), Authorize]
    [ProducesResponseType(typeof(AssinaturaResponse), 201)]
    public async Task<ActionResult<AssinaturaResponse>> Upgrade(UpgradeRequest req, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await assinaturas.UpgradeAsync(req, ct));

    [HttpPost("cancelar"), Authorize]
    public async Task<ActionResult<AssinaturaResponse>> Cancelar(CancellationToken ct) =>
        await assinaturas.CancelarAsync(ct);

    /// <summary>Esqueleto do webhook (Stripe/Mercado Pago/Asaas): valida a assinatura HMAC-SHA256 do corpo.</summary>
    [HttpPost("webhook"), AllowAnonymous, RequestSizeLimit(65_536)]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        var segredo = cfg["Webhook:Secret"];
        if (string.IsNullOrWhiteSpace(segredo))
            return StatusCode(StatusCodes.Status501NotImplemented, new { codigo = "WEBHOOK_NAO_CONFIGURADO" });

        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(segredo));
        var esperado = Convert.ToHexString(hmac.ComputeHash(ms.ToArray())).ToLowerInvariant();
        var recebido = Request.Headers["X-Signature"].ToString().ToLowerInvariant();

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(esperado), Encoding.UTF8.GetBytes(recebido)))
            return Unauthorized();

        log.LogInformation("Webhook de pagamento recebido ({Bytes} bytes). Processamento real: a implementar com o gateway.", ms.Length);
        return Accepted();
    }
}

[ApiController, Route("api/painel"), Authorize, Produces("application/json")]
public class PainelController(PainelService painel) : ControllerBase
{
    /// <summary>Métricas do proprietário: faturamento líquido, taxas, reservas ativas e uso do plano.</summary>
    [HttpGet("resumo")]
    public async Task<ActionResult<PainelResumoResponse>> Resumo([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, CancellationToken ct) =>
        await painel.ResumoAsync(de, ate, ct);
}

[ApiController, Produces("application/json")]
public class PublicoController(PublicoService publico) : ControllerBase
{
    [HttpGet("api/estatisticas/publicas")]
    public async Task<ActionResult<EstatisticasPublicasResponse>> Estatisticas(CancellationToken ct) =>
        await publico.EstatisticasAsync(ct);

    [HttpPost("api/contato"), EnableRateLimiting("contato")]
    public async Task<IActionResult> Contato(ContatoRequest req, CancellationToken ct)
    {
        await publico.RegistrarContatoAsync(req, ct);
        return Accepted();
    }
}
