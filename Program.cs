using WebLocalNetMon.Models;
using WebLocalNetMon.Services;

var builder = WebApplication.CreateBuilder(args);

// Add Razor components with interactive server rendering
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Register services
builder.Services.AddSingleton<IPacketParserService, PacketParserService>();
builder.Services.AddSingleton<IPacketDecoderService, PacketDecoderService>();
builder.Services.AddSingleton<IFilterService, FilterService>();
builder.Services.AddSingleton<ICaptureFileService, CaptureFileService>();
builder.Services.AddSingleton<IPpvService, PpvService>();
builder.Services.AddSingleton<ISerialPortService, SerialPortService>();
builder.Services.AddSingleton<ISettingsService, SettingsService>();

// Configure AppSettings from "LocoNetMon" section
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("LocoNetMon"));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseAntiforgery();

// Minimal API: download capture file
app.MapGet("/api/capture/download", (ICaptureFileService captureService) =>
{
    byte[] bytes = captureService.GetBytes();
    return Results.File(bytes, "application/octet-stream", "LocoNet.loc");
});

app.MapRazorComponents<WebLocalNetMon.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();
