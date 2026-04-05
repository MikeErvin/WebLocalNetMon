using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public class PpvService : IPpvService
{
    private const int MaxPatterns = 20;
    private readonly IPacketParserService _parser;

    public List<PpvPattern> Patterns { get; } = new();
    public PpvState State { get; } = new();
    public event EventHandler? StateChanged;

    public PpvService(IPacketParserService parser)
    {
        _parser = parser;
        for (int i = 0; i < MaxPatterns; i++)
        {
            Patterns.Add(new PpvPattern
            {
                DurationSeconds = i == 0 ? 0 : 180  // First pattern has 0 duration (ignore)
            });
        }
    }

    public void Start()
    {
        State.IsRunning = true;
        State.HasError = false;
        State.CurrentPatternIndex = 0;
        State.FirstPatternDetected = false;
        State.LastMatchTicks = 0;
        RaiseStateChanged();
    }

    public void Stop()
    {
        State.IsRunning = false;
        RaiseStateChanged();
    }

    public void Reset()
    {
        State.IsRunning = false;
        State.HasError = false;
        State.CurrentPatternIndex = 0;
        State.FirstPatternDetected = false;
        State.LastMatchTicks = 0;
        State.SummaryEntries.Clear();

        for (int i = 0; i < MaxPatterns; i++)
        {
            Patterns[i] = new PpvPattern
            {
                DurationSeconds = i == 0 ? 0 : 180
            };
        }

        RaiseStateChanged();
    }

    public void ProcessPacket(int seq, DateTime ts, int? address, byte[] packet)
    {
        if (!State.IsRunning) return;
        if (packet == null || packet.Length < 7) return;

        string hexString = _parser.ByteArrayToHexString(packet);
        string opCodeHex = hexString.Substring(0, 2);

        // Get the on/off bit from byte[2] bit 4 (same as original: (GetHexValue(msg.Substring(6, 2)) & 0x10) >> 4)
        bool packetOnOff = packet.Length > 2 && ((packet[2] & 0x10) >> 4) == 1;

        long currentTicks = ts.Ticks;
        int idx = State.CurrentPatternIndex;
        var pattern = Patterns[idx];

        // Check duration timeout
        if (pattern.DurationSeconds != 0 && State.FirstPatternDetected)
        {
            long durationSecs = (currentTicks - State.LastMatchTicks) / 10_000_000L;
            if (durationSecs > pattern.DurationSeconds)
            {
                IndicatePatternError("Pattern Duration Time Exceeded!", seq, ts, address ?? -1, hexString);
                if (State.StopOnMismatch) return;
            }
        }

        // Check if current pattern matches
        if (string.Equals(pattern.OpCode, opCodeHex, StringComparison.OrdinalIgnoreCase)
            && pattern.Address == (address ?? -1)
            && pattern.IsOn == packetOnOff)
        {
            if (!State.FirstPatternDetected)
                State.FirstPatternDetected = true;

            State.SummaryEntries.Add(new PpvSummaryEntry
            {
                SequenceNumber = seq,
                Timestamp = ts,
                Address = address ?? -1,
                HexString = hexString,
                IsError = false,
                ErrorMessage = string.Empty
            });

            State.LastMatchTicks = currentTicks;

            // Advance to next pattern
            State.CurrentPatternIndex++;
            if (State.CurrentPatternIndex >= MaxPatterns)
                State.CurrentPatternIndex = 0;

            // Skip to 0 if next pattern is empty
            if (string.IsNullOrEmpty(Patterns[State.CurrentPatternIndex].OpCode))
                State.CurrentPatternIndex = 0;

            RaiseStateChanged();
            return;
        }

        // Does not match current pattern - check if it matches any other pattern
        for (int i = 0; i < MaxPatterns; i++)
        {
            if (i == idx) continue;
            if (string.IsNullOrEmpty(Patterns[i].OpCode)) break;

            if (string.Equals(Patterns[i].OpCode, opCodeHex, StringComparison.OrdinalIgnoreCase)
                && Patterns[i].Address == (address ?? -1)
                && Patterns[i].IsOn == packetOnOff)
            {
                // Out-of-order pattern packet
                IndicatePatternError("Packet Pattern Mismatch!", seq, ts, address ?? -1, hexString);
                RaiseStateChanged();
                return;
            }
        }
    }

    private void IndicatePatternError(string errorMsg, int seq, DateTime ts, int address, string hexString)
    {
        State.HasError = true;

        State.SummaryEntries.Add(new PpvSummaryEntry
        {
            SequenceNumber = seq,
            Timestamp = ts,
            Address = address,
            HexString = hexString,
            IsError = true,
            ErrorMessage = $"****** {errorMsg} ******"
        });

        if (State.StopOnMismatch)
        {
            State.IsRunning = false;
            State.CurrentPatternIndex = 0;
            State.FirstPatternDetected = false;
        }
    }

    public byte[] SavePatterns()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write("1.3"); // version
        for (int i = 0; i < MaxPatterns; i++)
        {
            writer.Write(Patterns[i].OpCode.ToUpper());
            writer.Write((decimal)Patterns[i].Address);
            writer.Write(Patterns[i].IsOn);
            writer.Write((decimal)Patterns[i].DurationSeconds);
        }

        writer.Flush();
        return ms.ToArray();
    }

    public void LoadPatterns(Stream stream)
    {
        using var reader = new BinaryReader(stream);
        string version = reader.ReadString();
        if (version != "1.3")
            throw new InvalidDataException($"Incompatible PPV file version: {version}");

        for (int i = 0; i < MaxPatterns; i++)
        {
            Patterns[i].OpCode = reader.ReadString();
            Patterns[i].Address = (int)reader.ReadDecimal();
            Patterns[i].IsOn = reader.ReadBoolean();
            Patterns[i].DurationSeconds = (int)reader.ReadDecimal();
        }

        RaiseStateChanged();
    }

    private void RaiseStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
