using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Saori.Api;
using Saori.Api.Controllers;
using Saori.Api.Push;
using Saori.Infrastructure.Data;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Push: toda notificação salva no banco também vai para o celular (Firebase).
// No Render, defina Firebase__CredenciaisJson com o conteúdo do JSON da conta de serviço.
builder.Services.AddSingleton<FilaPush>();
builder.Services.AddSingleton<NotificacaoPushInterceptor>();
builder.Services.AddHostedService<EnvioPushWorker>();

builder.Services.AddDbContext<SaoriDbContext>((sp, options) =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("SaoriDb"))
    .UseSnakeCaseNamingConvention()
    .AddInterceptors(sp.GetRequiredService<NotificacaoPushInterceptor>()));

// Política da conta de biblioteca (site das bibliotecas)
builder.Services.AddAuthorization(o =>
    o.AddPolicy("Biblioteca", p => p.RequireClaim("biblioteca_id")));

// CORS: o site em Angular. Em produção, defina Cors__Origins no Render (separado por vírgula)
builder.Services.AddCors(o => o.AddPolicy("Site", p => p
    .WithOrigins((builder.Configuration["Cors:Origins"] ?? "http://localhost:4200")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    .AllowAnyHeader()
    .AllowAnyMethod()));

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Configuração 'Jwt:Key' não encontrada no appsettings.json.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Configuração 'Jwt:Issuer' não encontrada no appsettings.json.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Configuração 'Jwt:Audience' não encontrada no appsettings.json.");

// O Render atende em HTTPS e repassa para a API em HTTP. Sem isto, o Google e o Facebook
// recebem um endereço de retorno "http://" e recusam o login.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var autenticacao = builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
})
// Cookie temporário só para a volta do Google/Facebook (dura 5 minutos)
.AddCookie(LoginSocialController.EsquemaExterno, o =>
{
    o.Cookie.Name = "saori_externo";
    o.Cookie.SameSite = SameSiteMode.None;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromMinutes(5);
});

// Login com Google: no Render, defina Autenticacao__Google__ClientId e Autenticacao__Google__ClientSecret
var googleId = builder.Configuration["Autenticacao:Google:ClientId"];
var googleSegredo = builder.Configuration["Autenticacao:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleId) && !string.IsNullOrWhiteSpace(googleSegredo))
{
    autenticacao.AddGoogle(o =>
    {
        o.SignInScheme = LoginSocialController.EsquemaExterno;
        o.ClientId = googleId;
        o.ClientSecret = googleSegredo;
        // Foto de perfil da conta Google (vem no campo "picture")
        o.ClaimActions.MapJsonKey(LoginSocialController.ClaimFoto, "picture", "url");
    });
}

// Login com Facebook: no Render, defina Autenticacao__Facebook__AppId e Autenticacao__Facebook__AppSecret
var facebookId = builder.Configuration["Autenticacao:Facebook:AppId"];
var facebookSegredo = builder.Configuration["Autenticacao:Facebook:AppSecret"];
if (!string.IsNullOrWhiteSpace(facebookId) && !string.IsNullOrWhiteSpace(facebookSegredo))
{
    autenticacao.AddFacebook(o =>
    {
        o.SignInScheme = LoginSocialController.EsquemaExterno;
        o.AppId = facebookId;
        o.AppSecret = facebookSegredo;
        o.Scope.Add("email");
        o.Fields.Add("email");
        // Foto de perfil da conta Facebook (ignora a silhueta padrão de quem não tem foto)
        o.Fields.Add("picture.type(large)");
        o.ClaimActions.MapCustomJson(LoginSocialController.ClaimFoto, usuario =>
        {
            if (!usuario.TryGetProperty("picture", out var foto) ||
                !foto.TryGetProperty("data", out var dados)) return null;
            if (dados.TryGetProperty("is_silhouette", out var silhueta) &&
                silhueta.ValueKind == System.Text.Json.JsonValueKind.True) return null;
            return dados.TryGetProperty("url", out var url) ? url.GetString() : null;
        });
    });
}

builder.Services.AddHttpClient<SupabaseStorageService>();

var app = builder.Build();

// Primeira coisa do pipeline: faz a API saber que, por fora, o acesso é HTTPS
app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // No Render o HTTPS já é feito por fora; redirecionar aqui causaria loop
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseCors("Site");      // antes da autenticação

app.UseAuthentication();  // confirma QUEM é o usuário
app.UseAuthorization();   // confirma O QUE ele pode fazer

// Uma conta de biblioteca só acessa /api/biblioteca; as rotas de leitor respondem 403.
// Precisa vir DEPOIS de UseAuthentication, senão ctx.User ainda está vazio.
app.Use(async (ctx, next) =>
{
    if (ctx.User.FindFirst("biblioteca_id") is not null &&
        !ctx.Request.Path.StartsWithSegments("/api/biblioteca"))
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});

// Registra "visto por último": no máximo 1 gravação a cada 30 s por usuário
var ultimosRegistros = new System.Collections.Concurrent.ConcurrentDictionary<int, DateTime>();

app.Use(async (context, next) =>
{
    await next();

    var claim = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!int.TryParse(claim, out var leitorId)) return;

    var agora = DateTime.UtcNow;
    if (ultimosRegistros.TryGetValue(leitorId, out var ultimo) && agora - ultimo < TimeSpan.FromSeconds(30))
        return;
    ultimosRegistros[leitorId] = agora;

    try
    {
        var db = context.RequestServices.GetRequiredService<SaoriDbContext>();
        await db.Leitores.Where(l => l.IdLeitor == leitorId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.UltimoAcesso, (DateTime?)agora));
    }
    catch { /* presença é secundária: nunca derruba a requisição */ }
});

app.MapControllers();

// O Render usa este endereço para saber se a API está viva
app.MapGet("/saude", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
