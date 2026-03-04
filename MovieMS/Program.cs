using SharedData.Context;
using Microsoft.EntityFrameworkCore;
using Serilog;

// 1️⃣ Configura Serilog PRIMA del builder
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.File(
        "/home/andrea/Desktop/Logs/security-movie-ms-log-.txt",
        rollingInterval: RollingInterval.Day,     // nuovo file ogni giorno
        retainedFileCountLimit: 30,               // conserva ultimi 30 giorni
        fileSizeLimitBytes: 10_000_000,          // 10MB per file
        rollOnFileSizeLimit: true                 // se supera 10MB, crea un nuovo file
    )
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);

// 2️⃣ Usa Serilog per il logging dell'host
builder.Host.UseSerilog();

// 3️⃣ Configura DbContext per MySQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<SharedDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString))
);

// 4️⃣ Configura CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("Open", policy =>
        policy.WithOrigins("http://localhost:5126")
            .AllowAnyHeader()
            .AllowAnyMethod()
    );
});

// 5️⃣ Aggiungi Controllers
builder.Services.AddControllers();

var app = builder.Build();

// 6️⃣ Middleware ambiente sviluppo
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// 7️⃣ Abilita CORS
app.UseCors("Open");

// 8️⃣ Mappa i controller
app.MapControllers();

// 9️⃣ Avvia l'applicazione
app.Run();