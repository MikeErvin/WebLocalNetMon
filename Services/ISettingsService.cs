using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public interface ISettingsService
{
    AppSettings Settings { get; }
    void Save(AppSettings settings);
}
