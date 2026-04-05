namespace WebLocalNetMon.Models;

public class PpvPattern
{
    public string OpCode { get; set; } = string.Empty;
    public int Address { get; set; } = 0;
    public bool IsOn { get; set; } = false;
    public int DurationSeconds { get; set; } = 180;
}
