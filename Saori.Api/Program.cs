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
builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication(); // confirma QUEM é o usuário
app.UseAuthorization();  // confirma O QUE ele pode fazer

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

// Serve para verificar facilmente se a API está online
app.MapGet("/", () => "Saori API online");

app.Run();