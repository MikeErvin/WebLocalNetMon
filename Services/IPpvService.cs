using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public interface IPpvService
{
    List<PpvPattern> Patterns { get; }
    PpvState State { get; }
    event EventHandler StateChanged;
    void Start();
    void Stop();
    void Reset();
    void ProcessPacket(int seq, DateTime ts, int? address, byte[] packet);
    byte[] SavePatterns();
    void LoadPatterns(Stream stream);
}
