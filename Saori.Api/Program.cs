using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Saori.Api;
using Saori.Infrastructure.Data;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<SaoriDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("SaoriDb"))
    .UseSnakeCaseNamingConvention());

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

builder.Services.AddAuthentication(options =>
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
});

builder.Services.AddHttpClient<SupabaseStorageService>();

var app = builder.Build();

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