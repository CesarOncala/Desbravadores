using Desbravadores.Data;
using Desbravadores.models;
using Desbravadores.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---- Data -----------------------------------------------------------------------------------
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---- Security -------------------------------------------------------------------------------
// JWT secret: validated at startup so a missing/short secret fails fast with a clear message.
builder.Services.AddOptions<JwtSettings>()
    .BindConfiguration(JwtSettings.SectionName)
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<JwtSettings>, JwtSettingsValidator>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<IUsuarioPasswordHasher, UsuarioPasswordHasher>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtSettings>>((options, jwt) =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = TokenService.CreateValidationParameters(jwt.Value);
    });

// Every endpoint requires a valid token unless it explicitly opts out with [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// The API is consumed by a mobile app with Bearer tokens (no cookies), so any origin may call it.
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// ---- MVC + errors -----------------------------------------------------------------------------
// The mobile app (TCCDBV) sometimes sends null for collections/navigations; only explicit
// [Required] attributes should make a property mandatory.
builder.Services.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddNewtonsoftJson();

builder.Services.AddProblemDetails();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    var defaultFactory = options.InvalidModelStateResponseFactory;
    options.InvalidModelStateResponseFactory = context =>
    {
        var result = defaultFactory(context);
        if (result is ObjectResult { Value: ValidationProblemDetails problem })
        {
            // Same extra fields as business errors, so the app can show the message.
            problem.Extensions["message"] = string.Join(" ", problem.Errors.SelectMany(e => e.Value));
            problem.Extensions["sucess"] = false;
        }

        return result;
    };
});

builder.Services.AddHealthChecks().AddDbContextCheck<DataContext>("database");

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Desbravadores API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "JWT obtido em POST /api/Usuario/authenticate.",
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

var app = builder.Build();

// Optional: creates the first Lider when BootstrapLider:* is configured and no Lider exists yet.
var bootstrap = app.Configuration.GetSection(BootstrapLiderSettings.SectionName).Get<BootstrapLiderSettings>();
if (bootstrap is { IsConfigured: true })
{
    using var scope = app.Services.CreateScope();
    await LiderBootstrapper.EnsureLiderAsync(
        scope.ServiceProvider.GetRequiredService<DataContext>(),
        scope.ServiceProvider.GetRequiredService<IUsuarioPasswordHasher>(),
        bootstrap,
        app.Logger);
}

// Unhandled exceptions and bare status codes (401, 403, 404...) become ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Desbravadores API v1"));
}

app.UseHttpsRedirection();
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();

public partial class Program;
