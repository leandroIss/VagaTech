using FluentValidation;
using Microsoft.Extensions.Options;
using VagaTech.Application.Common;
using VagaTech.Application.Dtos;

namespace VagaTech.Application.Validators;

public class RegistroValidator : AbstractValidator<RegistroRequest>
{
    public RegistroValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Senha).NotEmpty().MinimumLength(8).MaximumLength(72)   // 72 = limite do BCrypt
            .WithMessage("A senha deve ter entre 8 e 72 caracteres.");
        RuleFor(x => x.AceitouTermos).Equal(true).WithMessage("É preciso aceitar os Termos de Uso e a Política de Privacidade.");
    }
}

public class LoginValidator : AbstractValidator<LoginRequest>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254);
        RuleFor(x => x.Senha).NotEmpty().MaximumLength(72);
    }
}

public class EspacoValidator : AbstractValidator<EspacoRequest>
{
    public EspacoValidator()
    {
        RuleFor(x => x.Titulo).NotEmpty().MinimumLength(4).MaximumLength(120);
        RuleFor(x => x.Local).NotEmpty().MinimumLength(4).MaximumLength(200);
        RuleFor(x => x.Cidade).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Uf).NotEmpty().Length(2).Matches("^[A-Za-z]{2}$").WithMessage("Informe a sigla do estado com 2 letras.");
        RuleFor(x => x.Tipo).IsInEnum();
        RuleFor(x => x.AreaM2).InclusiveBetween(1m, 10_000m);
        RuleFor(x => x.FluxoDiario).InclusiveBetween(0, 1_000_000);
        RuleFor(x => x.ValorMensal).GreaterThan(0m).LessThanOrEqualTo(1_000_000m);
        RuleFor(x => x.ImagemUrl).MaximumLength(500)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .When(x => !string.IsNullOrWhiteSpace(x.ImagemUrl))
            .WithMessage("A URL da imagem deve começar com https://.");
    }
}

public class ReservaValidator : AbstractValidator<ReservaRequest>
{
    public ReservaValidator(IOptions<PlataformaOptions> opt)
    {
        var o = opt.Value;
        RuleFor(x => x.EspacoId).NotEmpty();
        RuleFor(x => x.Meses).InclusiveBetween(o.MesesMinimo, o.MesesMaximo)
            .WithMessage($"A reserva deve ter entre {o.MesesMinimo} e {o.MesesMaximo} meses.");
        RuleFor(x => x.DataInicio).Must(d => d >= Relogio.Hoje).WithMessage("A data de início não pode estar no passado.");
    }
}

public class DestaqueValidator : AbstractValidator<DestaqueRequest>
{
    public DestaqueValidator() =>
        RuleFor(x => x.Dias).Must(d => d is 7 or 15 or 30).WithMessage("Escolha 7, 15 ou 30 dias.");
}

public class UpgradeValidator : AbstractValidator<UpgradeRequest>
{
    public UpgradeValidator()
    {
        RuleFor(x => x.Plano).Equal(VagaTech.Domain.Enums.Plano.Pro).WithMessage("Só é possível fazer upgrade para o plano Pro.");
        RuleFor(x => x.Periodo).IsInEnum();
    }
}

public class ContatoValidator : AbstractValidator<ContatoRequest>
{
    public ContatoValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Perfil).MaximumLength(30);
        RuleFor(x => x.Mensagem).NotEmpty().MinimumLength(10).MaximumLength(2000);
    }
}

public class MotivoValidator : AbstractValidator<MotivoRequest>
{
    public MotivoValidator() => RuleFor(x => x.Motivo).MaximumLength(300);
}
