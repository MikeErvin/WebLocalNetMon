namespace WebLocalNetMon.Services;

public interface ICaptureFileService
{
    string Version { get; }
    bool IsOpen { get; }
    void BeginCapture(Stream stream);
    void WritePacket(DateTime timestamp, byte[] data);
    void EndCapture();
    IEnumerable<(DateTime Timestamp, byte[] Data)> ReadCaptureFile(Stream stream);
    byte[] GetBytes();
}
