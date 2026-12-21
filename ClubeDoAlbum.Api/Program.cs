using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ClubeDoAlbum.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Database Context (PostgreSQL / Supabase)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Caching em memória (para tokens do Spotify e buscas frequentes)
builder.Services.AddMemoryCache();

// Configurações e Serviço da API do Spotify
builder.Services.Configure<ClubeDoAlbum.Api.Services.Spotify.SpotifySettings>(
    builder.Configuration.GetSection("Spotify"));
builder.Services.AddHttpClient<ClubeDoAlbum.Api.Services.Spotify.ISpotifyService, ClubeDoAlbum.Api.Services.Spotify.SpotifyService>();
builder.Services.AddHttpClient<ClubeDoAlbum.Api.Services.MusicBrainz.IMusicBrainzService, ClubeDoAlbum.Api.Services.MusicBrainz.MusicBrainzService>();

// Serviço de Token JWT
builder.Services.AddScoped<ClubeDoAlbum.Api.Services.Auth.ITokenService, ClubeDoAlbum.Api.Services.Auth.TokenService>();

// Autenticação JWT
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException("A configuração 'Jwt:Key' (ou variável de ambiente 'Jwt__Key') é obrigatória e deve ter no mínimo 32 caracteres.");
}
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ClubeDoAlbumApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ClubeDoAlbumWeb";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtKey))
    };
});
builder.Services.AddAuthorization();

// Forwarded Headers (necessário atrás de proxy reverso como Render/Railway para obter IP real no Rate Limiter)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
});

// Rate Limiting para proteção contra brute-force, spam de contas e abuso de escrita
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente." },
            cancellationToken: token);
    };

    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("write", context =>
    {
        var userKey = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var partitionKey = !string.IsNullOrWhiteSpace(userKey)
            ? $"user:{userKey}"
            : $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: partitionKey,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// CORS configurável via 'Cors:AllowedOrigins' (string separada por vírgula/ponto-e-vírgula ou array)
var allowedOriginsRaw = builder.Configuration["Cors:AllowedOrigins"];
var allowedOriginsSection = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
var allowedOrigins = (allowedOriginsSection ?? Array.Empty<string>())
    .Concat(string.IsNullOrWhiteSpace(allowedOriginsRaw)
        ? Array.Empty<string>()
        : allowedOriginsRaw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
    .Select(o => o.Trim().TrimEnd('/'))
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.SetIsOriginAllowed(_ => true)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

if (allowedOrigins.Length == 0)
{
    app.Logger.LogWarning("CORS está liberado para qualquer origem. Configure 'Cors:AllowedOrigins' (ou 'Cors__AllowedOrigins') em produção.");
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

// Sincroniza e garante que todas as médias ponderadas dos álbuns estejam calculadas de acordo com a regra de peso 0.5 para o curador
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var albuns = await db.Albums
            .Include(a => a.Avaliacoes)
            .ToListAsync();

        bool houveAlteracao = false;
        foreach (var alb in albuns)
        {
            var mediaPonderada = ClubeDoAlbum.Api.Common.CalculoNotaHelper.CalcularMediaPonderada(
                alb.Avaliacoes.Select(av => (av.UserId, av.Nota)),
                alb.IndicadoPorUserId
            );

            if (alb.NotaMedia != mediaPonderada)
            {
                alb.NotaMedia = mediaPonderada;
                houveAlteracao = true;
            }
        }

        if (houveAlteracao)
        {
            await db.SaveChangesAsync();
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Aviso: Não foi possível verificar médias no startup.");
    }
}

app.Run();

