namespace WebLocalNetMon.Services;

public record DecodeEntry(string Text, string CssClass);

public interface IPacketDecoderService
{
    (int? address, string statusText, bool isError) DecodePacketSummary(byte[] packet, bool useIBit);
    List<DecodeEntry> DecodePacketDetail(byte[] packet);
}
