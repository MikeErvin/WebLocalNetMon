using System.Text;

namespace WebLocalNetMon.Services;

public class PacketParserService : IPacketParserService
{
    public int GetPacketLength(byte opcode, byte secondByte)
    {
        int lengthBits = opcode & 0x60;
        return lengthBits switch
        {
            0x00 => 2,
            0x20 => 4,
            0x40 => 6,
            0x60 => secondByte & 0x7F,
            _ => 2
        };
    }

    public bool ValidateChecksum(byte[] data)
    {
        byte checksum = 0x00;
        foreach (byte b in data)
            checksum ^= b;
        return checksum == 0xFF;
    }

    public string ByteArrayToHexString(byte[] data)
    {
        var sb = new StringBuilder(data.Length * 3);
        foreach (byte b in data)
            sb.Append(Convert.ToString(b, 16).PadLeft(2, '0').PadRight(3, ' '));
        return sb.ToString().ToUpper();
    }
}
