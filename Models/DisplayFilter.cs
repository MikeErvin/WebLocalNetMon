namespace WebLocalNetMon.Models;

public class DisplayFilter
{
    public bool ShowAll { get; set; } = true;
    public HashSet<byte> VisibleOpcodes { get; set; } = new();
    public bool ShowAllAddresses { get; set; } = true;
    public List<(bool Enabled, int Address)> AddressFilters { get; set; } = new List<(bool, int)>
    {
        (false, 0), (false, 0), (false, 0), (false, 0),
        (false, 0), (false, 0), (false, 0), (false, 0)
    };
}
