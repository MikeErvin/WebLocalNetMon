namespace WebLocalNetMon.Models;

public class CaptureFilter
{
    public bool IncludeAll { get; set; } = true;
    public HashSet<byte> IncludedOpcodes { get; set; } = new();
    public bool ExcludeA0 { get; set; } = false;
    public bool UseIBitForB2Address { get; set; } = false;
}
