using CardOpsCloudApi;
using CardOpsCloudApi.Data;
using CardOpsCloudApi.Models;
using CardOpsCloudApi.Swagger;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

EnvBootstrap.LoadDotEnv(AppContext.BaseDirectory);

var builder = WebApplication.CreateBuilder(args);

// Google Cloud Run injeta a variável PORT em runtime
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://+:{port}");

var supabaseConnectionString = Environment.GetEnvironmentVariable("SUPABASE_CONNECTION_STRING");
var integrationApiKey = Environment.GetEnvironmentVariable("INTEGRATION_API_KEY");
var agentApiKey = Environment.GetEnvironmentVariable("AGENT_API_KEY");

if (!string.IsNullOrWhiteSpace(supabaseConnectionString))
{
    builder.Configuration["ConnectionStrings:Supabase"] = supabaseConnectionString;
}

if (!string.IsNullOrWhiteSpace(integrationApiKey))
{
    builder.Configuration[$"{ApiSecurityOptions.SectionName}:IntegrationApiKey"] = integrationApiKey;
}

if (!string.IsNullOrWhiteSpace(agentApiKey))
{
    builder.Configuration[$"{ApiSecurityOptions.SectionName}:AgentApiKey"] = agentApiKey;
}

builder.Services.Configure<ApiSecurityOptions>(builder.Configuration.GetSection(ApiSecurityOptions.SectionName));
builder.Services.AddDbContext<OperationsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Supabase")));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CardOps Cloud API v1",
        Version = "v1",
        Description = "Documentação de rotas e requisitos para integração CardOps.\n\nAutenticação:\n- x-api-key para rotas /operations\n- x-agent-key para rotas /agent"
    });

    options.AddSecurityDefinition("IntegrationApiKey", new OpenApiSecurityScheme
    {
        Name = "x-api-key",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Obrigatório para endpoints /operations"
    });

    options.AddSecurityDefinition("AgentApiKey", new OpenApiSecurityScheme
    {
        Name = "x-agent-key",
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Obrigatório para endpoints /agent"
    });

    options.OperationFilter<ApiKeyOperationFilter>();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OperationsDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler(handler =>
{
    handler.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { status = "error", message = "Erro interno da API" });
    });
});

app.UseSwagger(options =>
{
    options.RouteTemplate = "docs/{documentName}/swagger.json";
});
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "docs";
    options.SwaggerEndpoint("/docs/v1/swagger.json", "CardOps Cloud API v1");
    options.DocumentTitle = "CardOps API - Docs";
    options.DisplayRequestDuration();
    options.EnablePersistAuthorization();
});

app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/docs"));

app.Run();
