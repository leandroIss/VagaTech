using VagaTech.Application.Common;

namespace VagaTech.Infrastructure.Pagamentos;

/// <summary>
/// Gateway de pagamento simulado: aprova tudo. Para integrar Stripe, Mercado Pago ou Asaas, crie outra
/// implementação de IGatewayPagamento e confirme o pagamento no webhook (POST /api/assinaturas/webhook).
/// </summary>
public class GatewaySimulado : IGatewayPagamento
{
    public Task<CobrancaResultado> CobrarAsync(Guid usuarioId, decimal valor, string descricao, CancellationToken ct = default) =>
        Task.FromResult(new CobrancaResultado("simulado", $"sim_{Guid.NewGuid():N}"));
}
