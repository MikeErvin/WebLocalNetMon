using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public interface IFilterService
{
    bool PassesCaptureFilter(byte[] packet, CaptureFilter filter);
    bool PassesDisplayFilter(byte[] packet, int? address, DisplayFilter filter);
}
