using Gateway.Service;
using SharedData.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Gateway.Common;
using Gateway.Helper;
using Gateway.Security;
using Serilog;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Gateway.Dto;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();

Serilog.Debugging.SelfLog.Enable(Console.Error);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console() 
    .WriteTo.File(
        path: "/home/andrea/Desktop/Logs/log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        fileSizeLimitBytes: 10_000_000,
        rollOnFileSizeLimit: true
    )
    .CreateLogger();
builder.Host.UseSerilog();
// 1. DATABASE
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<SharedDbContext>(options =>
{
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});


// ================ DEFINIZIONE DELL'OGGETTO PER ELEMENTI GLOBALI HTTP ==================

// Registra il wrapper e configura la base address se necessario
builder.Services.AddHttpClient<ApiClient>(client => 
{
    // Qui puoi impostare timeout o header globali
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ======================================================================================
// 2. CORS - PRIMA VERSIONE PERMISSIVA PER TEST
builder.Services.AddCors(options =>
{
    options.AddPolicy("Open", policy => 
        policy.AllowAnyOrigin()  // Specifica l'origin esatto, non "*"
            .AllowAnyHeader()
            .AllowAnyMethod()); 
});

// 3. AUTENTICAZIONE JWT
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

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

builder.Services.AddAuthorization();

// 4. SERVIZI
builder.Services.AddScoped<IGatewayAuthService, AuthenticationService>();
builder.Services.AddScoped<IBookGatewayService, BookGatewayService>();
builder.Services.AddScoped<IMovieGatewayService, MovieGatewayService>();

builder.Services.AddScoped<Mediator>();
builder.Services.AddScoped<IHealthGatewayService, HealthGatewayService>();
builder.Services.AddScoped<IClaimFactory, ClaimFactory>();


builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("IpBased", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10, // Numero massimo di richieste
                Window = TimeSpan.FromSeconds(60), // Arco temporale
                QueueLimit = 2, // Richieste in coda oltre il limite prima del rifiuto
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            }));
    
        options.OnRejected = async (context, token) =>
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.HttpContext.Response.ContentType = "application/json";
            var response = new ApiAuthResponse
            {
                StatusCode = (ushort)StatusCodes.Status429TooManyRequests,
                Message = "Limite di richieste superato. Riprova più tardi.",
                AccessToken = "",
                RedirectUrl = null
            };
            await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken: token);
        };
});


builder.Services.AddHttpClient<ApiClient>(client => 
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddGatewayResilience(builder.Configuration);

// 5. CONTROLLERS
builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}



app.UseCors("Open");  // PRIMA DI TUTTO
app.UseRateLimiter();
app.UseRouting();

app.UseAuthentication();  // PRIMA di UseAuthorization
app.UseAuthorization();

app.MapControllers().RequireRateLimiting("IpBased");

app.UseWhen(context => context.Request.Path.StartsWithSegments("/api/book"), appBuilder =>
{
    appBuilder.UseAuthentication(); 
    appBuilder.UseAuthorization(); 
});
app.UseWhen(context => context.Request.Path.StartsWithSegments("/api/movie"), appBuilder =>
{
    appBuilder.UseAuthentication(); 
    appBuilder.UseAuthorization(); 
});

app.Run();