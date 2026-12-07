using Barbershop.Api.Data;
using Barbershop.Api.Middleware;
using Barbershop.Api.Models;
using Barbershop.Api.Repositories;
using Barbershop.Api.Services;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Text;

var arquivoEnv = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(arquivoEnv))
{
    Env.Load(arquivoEnv);
}

var arquivoNeon = Path.Combine(Directory.GetCurrentDirectory(), ".env.local");
if (!File.Exists(arquivoNeon))
    arquivoNeon = Path.Combine(Directory.GetCurrentDirectory(), "..", ".env.local");
if (File.Exists(arquivoNeon))
{
    var variaveisNeon = Env.NoEnvVars().Load(arquivoNeon);
    foreach (var variavel in variaveisNeon.Where(v => v.Key.StartsWith("AWS_", StringComparison.Ordinal)))
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(variavel.Key)))
            Environment.SetEnvironmentVariable(variavel.Key, variavel.Value);
    }
}

var builder = WebApplication.CreateBuilder(args);

var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (string.IsNullOrWhiteSpace(databaseUrl))
    {
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"));
    }
    else
    {
        options.UseNpgsql(MontarConexaoPostgres(databaseUrl));
    }
});
builder.Services.AddSingleton(_ => TimeZoneInfo.FindSystemTimeZoneById(builder.Configuration["Barbershop:TimeZone"]!));
builder.Services.AddScoped<IBarbeiroRepository, BarbeiroRepository>();
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<ICodigoAutenticacaoRepository, CodigoAutenticacaoRepository>();
builder.Services.AddScoped<IBarbeariaRepository, BarbeariaRepository>();
builder.Services.AddScoped<IAvaliacaoRepository, AvaliacaoRepository>();
builder.Services.AddScoped<IAvaliacaoService, AvaliacaoService>();
builder.Services.AddScoped<IProfissionalRepository, ProfissionalRepository>();
builder.Services.AddScoped<IServicoRepository, ServicoRepository>();
builder.Services.AddScoped<IAgendaRepository, AgendaRepository>();
builder.Services.AddScoped<AgendaService>();
builder.Services.AddScoped<AgendamentoService>();
builder.Services.AddScoped<AgendaBarbeiroService>();
builder.Services.AddScoped<BarbeariaService>();
builder.Services.AddScoped<ServicoService>();
builder.Services.AddScoped<IImagemStorage, ImagemStorage>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddHttpClient<IEmailService, EmailJsService>();
builder.Services.AddHttpClient<IEnderecoService, EnderecoService>(client => client.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddSingleton<TokenService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Emissor"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audiencia"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Chave"]!)),
            ValidateLifetime = true
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

using (var escopo = app.Services.CreateScope())
{
    var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

static string MontarConexaoPostgres(string url)
{
    var uri = new Uri(url);
    var credenciais = uri.UserInfo.Split(':');
    return new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(credenciais[0]),
        Password = Uri.UnescapeDataString(credenciais[1]),
        SslMode = SslMode.Require
    }.ConnectionString;
}

public partial class Program { }
