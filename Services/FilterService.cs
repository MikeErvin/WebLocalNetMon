using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public class FilterService : IFilterService
{
    private static readonly HashSet<byte> KnownOpcodes = new()
    {
        0xB0, 0xB1, 0xB2, 0xB4, 0xB5, 0xBB, 0xBF, 0xE5, 0xE7, 0xEE, 0xEF
    };

    public bool PassesCaptureFilter(byte[] packet, CaptureFilter filter)
    {
        if (packet == null || packet.Length == 0) return false;

        byte opcode = packet[0];

        bool included = filter.IncludeAll
            || (filter.IncludedOpcodes.Contains(0xB0) && opcode == 0xB0)
            || (filter.IncludedOpcodes.Contains(0xB1) && opcode == 0xB1)
            || (filter.IncludedOpcodes.Contains(0xB2) && opcode == 0xB2)
            || (filter.IncludedOpcodes.Contains(0xB4) && opcode == 0xB4)
            || (filter.IncludedOpcodes.Contains(0xB5) && opcode == 0xB5)
            || (filter.IncludedOpcodes.Contains(0xBB) && opcode == 0xBB)
            || (filter.IncludedOpcodes.Contains(0xBF) && opcode == 0xBF)
            || (filter.IncludedOpcodes.Contains(0xE5) && opcode == 0xE5)
            || (filter.IncludedOpcodes.Contains(0xE7) && opcode == 0xE7)
            || (filter.IncludedOpcodes.Contains(0xEE) && (opcode == 0xEE || opcode == 0xEF));

        if (!included) return false;

        // Check exclude filter
        if (filter.ExcludeA0 && opcode == 0xA0) return false;

        return true;
    }

    public bool PassesDisplayFilter(byte[] packet, int? address, DisplayFilter filter)
    {
        if (packet == null || packet.Length == 0) return false;

        byte opcode = packet[0];

        bool opcodeVisible = filter.ShowAll
            || (filter.VisibleOpcodes.Contains(0xB0) && opcode == 0xB0)
            || (filter.VisibleOpcodes.Contains(0xB1) && opcode == 0xB1)
            || (filter.VisibleOpcodes.Contains(0xB2) && opcode == 0xB2)
            || (filter.VisibleOpcodes.Contains(0xB4) && opcode == 0xB4)
            || (filter.VisibleOpcodes.Contains(0xB5) && opcode == 0xB5)
            || (filter.VisibleOpcodes.Contains(0xBB) && opcode == 0xBB)
            || (filter.VisibleOpcodes.Contains(0xBF) && opcode == 0xBF)
            || (filter.VisibleOpcodes.Contains(0xE5) && opcode == 0xE5)
            || (filter.VisibleOpcodes.Contains(0xE7) && opcode == 0xE7)
            || (filter.VisibleOpcodes.Contains(0xEE) && (opcode == 0xEE || opcode == 0xEF));

        if (!opcodeVisible) return false;

        if (filter.ShowAllAddresses) return true;

        // Check address filters
        foreach (var (enabled, addr) in filter.AddressFilters)
        {
            if (enabled && address.HasValue && addr == address.Value)
                return true;
        }

        return false;
    }
}
