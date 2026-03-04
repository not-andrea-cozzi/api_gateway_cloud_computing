using SharedData.Context;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.File(
        path: "/home/andrea/Desktop/Logs/security-book-ms-log-.txt", 
        rollingInterval: RollingInterval.Day, // Crea un nuovo file ogni giorno
        retainedFileCountLimit: 30,           // Mantiene solo gli ultimi 30 giorni di log
        fileSizeLimitBytes: 10_000_000,      // Limite di 10MB per file
        rollOnFileSizeLimit: true             // Se supera i 10MB, crea un nuovo file nello stesso giorno
    )
    .CreateLogger();

builder.Host.UseSerilog();

// 1. DATABASE
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<SharedDbContext>(options =>
{
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Open", policy => 
        policy.WithOrigins("http://localhost:5126") 
            .AllowAnyHeader()
            .AllowAnyMethod()); 
});

// ======================================================================================
// 5. CONTROLLERS
builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}



app.UseCors("Open");  // PRIMA DI TUTTO

app.UseRouting();

app.MapControllers();  // QUESTO MANCAVA! Serve per mappare i tuoi controller



app.Run();