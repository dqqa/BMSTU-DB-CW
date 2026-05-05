using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Supermarket.Infrastructure.DependencyInjection;

namespace Supermarket.TechnologicalUI;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);

        builder.Services.AddSupermarketApplication(builder.Configuration);
        builder.Services.AddScoped<DemoDataSeeder>();
        builder.Services.AddScoped<TechnologicalConsoleApp>();

        using var host = builder.Build();
        var application = host.Services.GetRequiredService<TechnologicalConsoleApp>();
        return await application.RunAsync();
    }
}
