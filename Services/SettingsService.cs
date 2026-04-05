using System.Text.Json;
using System.Text.Json.Nodes;
using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public class SettingsService : ISettingsService
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _env;
    private AppSettings _settings;

    public AppSettings Settings => _settings;

    public SettingsService(IConfiguration configuration, IWebHostEnvironment env)
    {
        _configuration = configuration;
        _env = env;
        _settings = new AppSettings();
        _configuration.GetSection("LocoNetMon").Bind(_settings);
    }

    public void Save(AppSettings settings)
    {
        _settings = settings;

        try
        {
            string appSettingsPath = Path.Combine(_env.ContentRootPath, "appsettings.json");
            string json = File.Exists(appSettingsPath) ? File.ReadAllText(appSettingsPath) : "{}";

            var node = JsonNode.Parse(json) ?? new JsonObject();

            var locoNetNode = new JsonObject
            {
                ["LocoNetComPort"] = settings.LocoNetComPort,
                ["BaudRate"] = settings.BaudRate,
                ["DccComPort"] = settings.DccComPort,
                ["DefaultCaptureFileName"] = settings.DefaultCaptureFileName,
                ["DefaultPpvFileName"] = settings.DefaultPpvFileName
            };

            node["LocoNetMon"] = locoNetNode;

            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(appSettingsPath, node.ToJsonString(options));
        }
        catch (Exception)
        {
            // Non-fatal; settings remain in memory
        }
    }
}
