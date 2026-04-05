namespace WebLocalNetMon.Models;

public class PpvSummaryEntry
{
    public int SequenceNumber { get; set; }
    public DateTime Timestamp { get; set; }
    public int Address { get; set; }
    public string HexString { get; set; } = string.Empty;
    public bool IsError { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}

public class PpvState
{
    public bool IsRunning { get; set; } = false;
    public bool StopOnMismatch { get; set; } = false;
    public int CurrentPatternIndex { get; set; } = 0;
    public bool FirstPatternDetected { get; set; } = false;
    public long LastMatchTicks { get; set; } = 0;
    public bool HasError { get; set; } = false;
    public List<PpvSummaryEntry> SummaryEntries { get; set; } = new();
}
