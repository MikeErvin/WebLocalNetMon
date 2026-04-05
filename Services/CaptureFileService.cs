namespace WebLocalNetMon.Services;

public class CaptureFileService : ICaptureFileService
{
    public string Version => "1.3";
    public bool IsOpen => _writer != null;

    private BinaryWriter? _writer;
    private MemoryStream? _memoryStream;

    public void BeginCapture(Stream stream)
    {
        EndCapture();
        if (stream is MemoryStream ms)
            _memoryStream = ms;
        else
            _memoryStream = null;
        _writer = new BinaryWriter(stream);
        _writer.Write(Version);
    }

    public void BeginCaptureToMemory()
    {
        EndCapture();
        _memoryStream = new MemoryStream();
        _writer = new BinaryWriter(_memoryStream);
        _writer.Write(Version);
    }

    public void WritePacket(DateTime timestamp, byte[] data)
    {
        if (_writer == null) return;
        _writer.Write(timestamp.ToBinary());
        _writer.Write(data.Length);
        _writer.Write(data, 0, data.Length);
        _writer.Flush();
    }

    public void EndCapture()
    {
        _writer?.Flush();
        _writer?.Close();
        _writer = null;
    }

    public IEnumerable<(DateTime Timestamp, byte[] Data)> ReadCaptureFile(Stream stream)
    {
        var results = new List<(DateTime, byte[])>();
        try
        {
            using var reader = new BinaryReader(stream);
            string version = reader.ReadString();
            if (version != Version)
                throw new InvalidDataException($"Incompatible file version: {version}");

            while (true)
            {
                try
                {
                    var timestamp = DateTime.FromBinary(reader.ReadInt64());
                    int length = reader.ReadInt32();
                    byte[] data = reader.ReadBytes(length);
                    results.Add((timestamp, data));
                }
                catch (EndOfStreamException)
                {
                    break;
                }
            }
        }
        catch (EndOfStreamException) { }

        return results;
    }

    public byte[] GetBytes()
    {
        if (_memoryStream == null) return Array.Empty<byte>();
        _writer?.Flush();
        return _memoryStream.ToArray();
    }
}
