using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrthancCsharpPoc.Configuration;
using OrthancCsharpPoc.DependencyInjection;
using OrthancCsharpPoc.Hosting;

var cli = CliArgs.Parse(args);
if (cli.Help)
{
    CliArgs.PrintHelp();
    return 0;
}

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOrthancClient(builder.Configuration);

if (!string.IsNullOrWhiteSpace(cli.BaseUrl))
{
    builder.Services.PostConfigure<OrthancOptions>(options => options.BaseUrl = cli.BaseUrl);
}

builder.Services.AddSingleton<DemoRunner>();

using var host = builder.Build();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var runner = host.Services.GetRequiredService<DemoRunner>();
return await runner.RunAsync(cli, cts.Token);
