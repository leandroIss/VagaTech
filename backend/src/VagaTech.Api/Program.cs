using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using VagaTech.Api.Extensions;
using VagaTech.Api.Filters;
using VagaTech.Api.Middlewares;
using VagaTech.Application.Common;
using VagaTech.Application.Services;
using VagaTech.Application.Validators;
using VagaTech.Infrastructure.Data;
using VagaTech.Infrastructure.Pagamentos;
using VagaTech.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// Render/Railway informam a porta pela variável PORT.
var porta = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(porta)) builder.WebHost.UseUrls($"http://0.0.0.0:{porta}");

// ---------- Configuração (segredos vêm de variáveis de ambiente) ----------
builder.Services.Configure<PlataformaOptions>(builder.Configuration.GetSection(PlataformaOptions.Secao));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Secao));
var jwt = builder.Configuration.GetSection(JwtOptions.Secao).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Defina Jwt__Key (variável de ambiente) com pelo menos 32 caracteres.");

// ---------- Banco e serviços ----------
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(ConexaoPostgres.Resolver(builder.Configuration)));
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddSingleton<ISenhaHasher, BCryptSenhaHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<IGatewayPagamento, GatewaySimulado>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioAtual>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EspacoService>();
builder.Services.AddScoped<ReservaService>();
builder.Services.AddScoped<AssinaturaService>();
builder.Services.AddScoped<PainelService>();
builder.Services.AddScoped<PublicoService>();
builder.Services.AddValidatorsFromAssemblyContaining<RegistroValidator>();

builder.Services.AddControllers(o => o.Filters.Add<ValidacaoFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ---------- Segurança ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;   // mantém "sub" e "role" como estão no token
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt.Issuer,
        ValidateAudience = true, ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
        ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = "name", RoleClaimType = "role"
    };
});
builder.Services.AddAuthorization();

var origens = (builder.Configuration["Cors:Origins"] ?? "http://localhost:4200")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(o => o.AddPolicy("front", p => p.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "anonimo",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("contato", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "anonimo",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();   // atrás do proxy do Render/Railway
    o.KnownProxies.Clear();
});

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "VagaTech API",
        Version = "v1",
        Description = "API do marketplace de espaços comerciais VagaTech: anúncios, reservas por período, planos Free/Pro e destaques."
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization", Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        In = ParameterLocation.Header, Description = "Cole o token JWT retornado em /api/auth/login (sem a palavra Bearer)."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

var app = builder.Build();

// ---------- Banco: schema, constraint anti-overbooking e (opcional) dados de demonstração ----------
using (var escopo = app.Services.CreateScope())
{
    var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = escopo.ServiceProvider.GetRequiredService<ISenhaHasher>();
    var seed = builder.Configuration.GetValue<bool>("Seed:Habilitado");
    var senhaDemo = builder.Configuration["Seed:SenhaDemo"];
    if (string.IsNullOrWhiteSpace(senhaDemo)) senhaDemo = "vaga123";

    for (var tentativa = 1; ; tentativa++)   // bancos gratuitos "dormem" e demoram a acordar
    {
        try { await DbInitializer.InicializarAsync(db, hasher, seed, senhaDemo); break; }
        catch (Exception ex) when (tentativa < 5)
        {
            app.Logger.LogWarning(ex, "Banco indisponível (tentativa {N}/5). Aguardando...", tentativa);
            await Task.Delay(TimeSpan.FromSeconds(3 * tentativa));
        }
    }
}

// ---------- Pipeline ----------
app.UseForwardedHeaders();
app.UseMiddleware<ErroMiddleware>();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
if (!app.Environment.IsDevelopment()) app.UseHsts();

if (builder.Configuration.GetValue("Swagger:Habilitado", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "VagaTech API v1"); c.RoutePrefix = "swagger"; });
}

app.UseCors("front");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();

public partial class Program;
