using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Frontend;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthStateProvider>();
// Registriamo anche la classe concreta per poterla chiamare nella pagina di Login
builder.Services.AddScoped<CustomAuthStateProvider>(s 
    => (CustomAuthStateProvider)s.GetRequiredService<AuthenticationStateProvider>());

// Registra prima l'AuthenticationHandler
builder.Services.AddScoped<AuthenticationHandler>();

// Configura l'HttpClient con l'handler
builder.Services.AddHttpClient("API", client => 
    {
        client.BaseAddress = new Uri("http://localhost:5126/");
    })
    .AddHttpMessageHandler<AuthenticationHandler>();

// Registra l'HttpClient di default che usa la configurazione sopra
builder.Services.AddScoped(sp => 
    sp.GetRequiredService<IHttpClientFactory>().CreateClient("API"));

await builder.Build().RunAsync();