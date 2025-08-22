using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(rb => rb
        .AddService(
            serviceName: "OtelDemo.Service",
            serviceVersion: "1.0.0"))
    .WithMetrics(mb =>
    {
        mb.AddMeter("OtelDemo")
          .AddRuntimeInstrumentation()
          .AddProcessInstrumentation()
          .AddOtlpExporter()
          .AddConsoleExporter();
    })
    .WithTracing(tb =>
    {
        tb.AddSource("OtelDemo")
          .AddOtlpExporter()
          .AddConsoleExporter();
    });

builder.Logging.ClearProviders();
builder.Logging.AddOpenTelemetry(otlp =>
{
    otlp.IncludeFormattedMessage = true;
    otlp.IncludeScopes = true;
    otlp.AddOtlpExporter();
    otlp.AddConsoleExporter();
});

using var host = builder.Build();

var meter = new Meter("OtelDemo", "1.0.0");
var requests = meter.CreateCounter<long>("demo.requests", description: "Number of demo requests");

var activitySource = new ActivitySource("OtelDemo");

var logger = host.Services
    .GetRequiredService<ILoggerFactory>()
    .CreateLogger("OtelDemo");

for (int i = 1; i <= 3; i++)
{
    using var activity = activitySource.StartActivity("MyActivity", ActivityKind.Internal);
    activity?.SetTag("demo.iteration", i);

    logger.LogInformation("Processing iteration {Iteration}", i);

    requests.Add(1, KeyValuePair.Create<string, object?>("iteration", i));

    await Task.Delay(250);
}

logger.LogInformation("Done");

await host.RunAsync();