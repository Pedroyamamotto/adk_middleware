using CardOpsLocalAgent;
using CardOpsLocalAgent.Models;
using CardOpsLocalAgent.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
	options.ServiceName = "CardOpsLocalAgent";
});

builder.Services.Configure<AgentOptions>(builder.Configuration.GetSection(AgentOptions.SectionName));
builder.Services.Configure<SdkOptions>(builder.Configuration.GetSection(SdkOptions.SectionName));
builder.Services.AddSingleton<LocalCardExecutor>();
builder.Services.AddHttpClient();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
