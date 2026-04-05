namespace WebLocalNetMon.Models;

public class LocoNetPacket
{
    public int SequenceNumber { get; set; }
    public DateTime Timestamp { get; set; }
    public byte[] RawBytes { get; set; } = Array.Empty<byte>();
    public string HexString { get; set; } = string.Empty;
    public int? DestinationAddress { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public bool IsError { get; set; }
    public byte OpCode => RawBytes.Length > 0 ? RawBytes[0] : (byte)0;
}
