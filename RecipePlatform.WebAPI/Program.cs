using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RecipePlatform.Data;
using RecipePlatform.Domain.Entities;
using RecipePlatform.IoC;
using RecipePlatform.WebAPI.Seed;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Regista os Repositories, Services e ApplicationContext
builder.Services.AddRecipePlatformServices(
    builder.Configuration);

// Regista os Controllers e o OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Obtém a chave secreta JWT dos User Secrets
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "A chave JWT não está configurada.");

// Verifica se a chave tem tamanho suficiente
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "A chave JWT é demasiado curta.");
}

// Identifica quem emite e quem recebe o token
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "Jwt:Issuer não configurado.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "Jwt:Audience não configurado.");

// Configura a autenticação através de tokens JWT
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                // Verifica se o token foi emitido pela nossa API
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                // Verifica se o token se destina à nossa aplicação
                ValidateAudience = true,
                ValidAudience = jwtAudience,

                // Verifica a validade e a assinatura do token
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)),

                // Não permite tolerância após a expiração
                ClockSkew = TimeSpan.Zero
            };


        // Verificar o estado da conta sempre que um JWT é validado
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                // Obter o ID do utilizador guardado no JWT
                var userIdValue = context.Principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(userIdValue, out int userId))
                {
                    context.Fail("Token sem identificador válido.");
                    return;
                }

                // Consultar o utilizador na base de dados
                var db = context.HttpContext.RequestServices
                    .GetRequiredService<ApplicationContext>();

                try
                {
                    // Verificar se a conta continua ativa
                    bool isActive = await db.Users
                        .AsNoTracking()
                        .AnyAsync(user =>
                            user.Id == userId && !user.IsBlocked,
                            context.HttpContext.RequestAborted);

                    // Rejeitar contas inexistentes ou bloqueadas
                    if (!isActive)
                    {
                        context.Fail("Conta inexistente ou bloqueada.");
                    }
                }
                catch (OperationCanceledException)
                    when (context.HttpContext.RequestAborted.IsCancellationRequested)
                {
                    // O cliente cancelou o pedido HTTP
                    context.Fail("Pedido cancelado.");
                    return;
                }
            }
        };

    });

// Ativa as regras de autorização dos endpoints
builder.Services.AddAuthorization();


// Permitir que o Angular comunique com a WebAPI
builder.Services.AddCors(options =>
{
    options.AddPolicy("Angular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    // Obter o DbContext e o serviço que protege passwords
    var context = scope.ServiceProvider
        .GetRequiredService<ApplicationContext>();

    var passwordHasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<User>>();

    // Aplicar migrations pendentes à base de dados
    await context.Database.MigrateAsync();

    // Criar os dados iniciais sem duplicar os existentes
    await RecipeSeed.InitializeAsync(
        context, passwordHasher);

    // Criar contas de demonstração apenas em desenvolvimento
    if (app.Environment.IsDevelopment())
    {
        await RecipeSeed.SeedDemoUsersAsync(
            context, passwordHasher);
    }

}


// Disponibiliza a descrição da API em desenvolvimento
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Identificar as rotas
app.UseRouting();

// Permitir pedidos vindos do Angular
app.UseCors("Angular");

// Identifica o utilizador através do token
app.UseAuthentication();

// Verifica as permissões do utilizador
app.UseAuthorization();

// Ativa as rotas dos Controllers
app.MapControllers();

// Inicia a aplicação
app.Run();
