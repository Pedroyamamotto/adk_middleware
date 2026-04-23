using PmsCardMiddleware.Models;
using PmsCardMiddleware.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5000");

builder.Services.Configure<SdkOptions>(builder.Configuration.GetSection(SdkOptions.SectionName));
builder.Services.AddScoped<ICardService, CardService>();
builder.Services.AddControllers();

var app = builder.Build();

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(new CardOperationResponse
        {
            Status = "error",
            Message = "Erro interno inesperado no middleware."
        });
    });
});

app.UseAuthorization();
app.MapControllers();

app.Run();
