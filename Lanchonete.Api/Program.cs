using System.Text.Json.Serialization;
using Lanchonete.Api.Data;
using Lanchonete.Api.Models;
using Lanchonete.Api.Repositories;
using Lanchonete.Api.Security;
using Lanchonete.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var chave = config["Jwt:Chave"];
if (string.IsNullOrWhiteSpace(chave) && builder.Environment.IsDevelopment())
    chave = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
if (string.IsNullOrWhiteSpace(chave) || System.Text.Encoding.UTF8.GetByteCount(chave) < 32)
    throw new InvalidOperationException("Configure Jwt:Chave com pelo menos 32 bytes.");
var jwt = new JwtConfig(config["Jwt:Issuer"]!, config["Jwt:Audience"]!, chave);
builder.Services.AddSingleton(jwt);
builder.Services.AddDbContext<AppDbContext>(opts => opts.UseMySql(
    config.GetConnectionString("Lanchonete") ?? "Server=localhost;Database=lanchonete_sprint3;User=lanchonete;",
    new MySqlServerVersion(new Version(8, 0, 0)), mysql => mysql.TranslateParameterizedCollectionsToConstants()));

builder.Services.AddScoped<IProdutoRepository, ProdutoRepository>();
builder.Services.AddScoped<IPedidoRepository, PedidoRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<ProdutoService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
    new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt.Issuer,
        ValidateAudience = true, ValidAudience = jwt.Audience,
        ValidateIssuerSigningKey = true, IssuerSigningKey = jwt.SigningKey,
        ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(15),
        RoleClaimType = "role", NameClaimType = "sub", ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
    };
});
builder.Services.AddAuthorization();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Ifome | API", Version = "v1",
        Description = "API REST de cardápio e pedidos. Faça login e cole o token em Authorize para testar rotas protegidas." });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] });
});

var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(async ctx =>
{
    var erro = ctx.Features.Get<IExceptionHandlerFeature>()?.Error;
    var regra = erro as RegraException;
    await Results.Problem(statusCode: regra?.Status ?? 500, detail: regra?.Message ?? "Não foi possível concluir a operação.",
        instance: ctx.Request.Path).ExecuteAsync(ctx);
}));
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}
else app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (config.GetValue<bool>("Banco:AplicarMigracoes"))
{
    if (string.IsNullOrWhiteSpace(config.GetConnectionString("Lanchonete")))
        throw new InvalidOperationException("Configure ConnectionStrings:Lanchonete antes de aplicar migrações.");
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    var email = config["Admin:Email"];
    var senha = config["Admin:Senha"];
    if (!string.IsNullOrWhiteSpace(email) && senha is { Length: >= 8 })
        await scope.ServiceProvider.GetRequiredService<AuthService>().CriarAdmin(email, senha, CancellationToken.None);
}
app.Run();