using CardOpsCloudApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace CardOpsCloudApi.Data;

public class OperationsDbContextFactory : IDesignTimeDbContextFactory<OperationsDbContext>
{
    public OperationsDbContext CreateDbContext(string[] args)
    {
        var basePath = Directory.GetCurrentDirectory();
        EnvBootstrap.LoadDotEnv(basePath);

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = Environment.GetEnvironmentVariable("SUPABASE_CONNECTION_STRING")
            ?? configuration.GetConnectionString("Supabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Supabase ou SUPABASE_CONNECTION_STRING não configurado.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<OperationsDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new OperationsDbContext(optionsBuilder.Options);
    }
}
