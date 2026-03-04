using SharedData.Context;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration; 
using Microsoft.AspNetCore.Http;

namespace Gateway.Helper;

public class Mediator
{
    public readonly ILogger<Mediator> Logger;
    public readonly SharedDbContext Context;
    public readonly IConfiguration Configuration;
    public readonly string _movieMsEndpoint;
    public readonly string _bookMsEndpoint;
    public readonly  IHttpContextAccessor HttpContextAccessor;

    public Mediator(
        ILogger<Mediator> logger, 
        SharedDbContext context, 
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor) 
    {
        Logger = logger;
        Context = context;
        Configuration = configuration;
        HttpContextAccessor = httpContextAccessor;
        _movieMsEndpoint = configuration["MovieMSEndpoint"] ?? throw new ArgumentException("MovieMSEndpoint");
        _bookMsEndpoint = configuration["BookMSEndpoint"] ?? throw new ArgumentException("BookMSEndpoint");
    }
}