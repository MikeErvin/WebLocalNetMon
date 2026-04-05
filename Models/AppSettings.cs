namespace WebLocalNetMon.Models;

public class AppSettings
{
    public string LocoNetComPort { get; set; } = "COM1";
    public int BaudRate { get; set; } = 57600;
    public string DccComPort { get; set; } = "COM2";
    public string DefaultCaptureFileName { get; set; } = "LocoNet.loc";
    public string DefaultPpvFileName { get; set; } = "PatternPacketVerifier.ppv";
}
