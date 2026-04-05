namespace WebLocalNetMon.Services;

public interface IPacketParserService
{
    int GetPacketLength(byte opcode, byte secondByte);
    bool ValidateChecksum(byte[] data);
    string ByteArrayToHexString(byte[] data);
}
