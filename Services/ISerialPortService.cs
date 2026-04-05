using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public interface ISerialPortService
{
    event EventHandler<LocoNetPacket> PacketReceived;
    bool IsOpen { get; }
    int ChecksumErrors { get; }
    int BytesReceived { get; }
    int PacketsReceived { get; }
    string[] GetAvailablePorts();
    void Open(string portName, int baudRate);
    void Close();
    void ResetCounters();
}
