using System.IO.Ports;
using WebLocalNetMon.Models;

namespace WebLocalNetMon.Services;

public class SerialPortService : ISerialPortService, IDisposable
{
    private readonly IPacketParserService _parser;
    private readonly IPacketDecoderService _decoder;
    private SerialPort? _port;
    private int _checksumErrors;
    private int _bytesReceived;
    private int _packetsReceived;
    private int _sequenceNumber;

    public event EventHandler<LocoNetPacket>? PacketReceived;

    public bool IsOpen => _port?.IsOpen ?? false;
    public int ChecksumErrors => _checksumErrors;
    public int BytesReceived => _bytesReceived;
    public int PacketsReceived => _packetsReceived;

    public SerialPortService(IPacketParserService parser, IPacketDecoderService decoder)
    {
        _parser = parser;
        _decoder = decoder;
    }

    public string[] GetAvailablePorts()
    {
        try
        {
            return SerialPort.GetPortNames().OrderBy(p => p).ToArray();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    public void Open(string portName, int baudRate)
    {
        if (_port?.IsOpen == true)
            _port.Close();

        _port = new SerialPort
        {
            PortName = portName,
            BaudRate = baudRate,
            RtsEnable = false,
            Handshake = Handshake.RequestToSend,
            ReadTimeout = 500
        };

        _port.DataReceived += OnDataReceived;

        try
        {
            _port.Open();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Unable to open {portName}: {ex.Message}", ex);
        }
    }

    public void Close()
    {
        if (_port?.IsOpen == true)
        {
            _port.DataReceived -= OnDataReceived;
            _port.Close();
        }
    }

    public void ResetCounters()
    {
        _checksumErrors = 0;
        _bytesReceived = 0;
        _packetsReceived = 0;
        _sequenceNumber = 0;
    }

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (_port == null || !_port.IsOpen) return;

        try
        {
            while (_port.BytesToRead > 1)
            {
                byte[] oneByte = new byte[2];

                int read = _port.Read(oneByte, 0, 1);
                if (read == 0) break;

                // Validate that this is a valid first byte (high bit set)
                if ((oneByte[0] & 0x80) == 0)
                    continue;

                // Read second byte
                int r2 = _port.Read(oneByte, 1, 1);
                if (r2 == 0) break;

                int packetLen = _parser.GetPacketLength(oneByte[0], oneByte[1]);

                byte[] buffer = new byte[packetLen];
                buffer[0] = oneByte[0];
                buffer[1] = oneByte[1];

                // Read remaining bytes
                int bytesRead = 0;
                while (bytesRead < packetLen - 2)
                {
                    int n = _port.Read(buffer, 2 + bytesRead, packetLen - 2 - bytesRead);
                    if (n == 0) break;
                    bytesRead += n;
                }

                if (!_parser.ValidateChecksum(buffer))
                {
                    Interlocked.Increment(ref _checksumErrors);
                    continue;
                }

                Interlocked.Add(ref _bytesReceived, buffer.Length);
                Interlocked.Increment(ref _packetsReceived);
                int seq = Interlocked.Increment(ref _sequenceNumber);

                var now = DateTime.Now;
                var (address, statusText, isError) = _decoder.DecodePacketSummary(buffer, useIBit: false);

                var packet = new LocoNetPacket
                {
                    SequenceNumber = seq,
                    Timestamp = now,
                    RawBytes = buffer,
                    HexString = _parser.ByteArrayToHexString(buffer),
                    DestinationAddress = address,
                    StatusText = statusText,
                    IsError = isError
                };

                PacketReceived?.Invoke(this, packet);
            }
        }
        catch (TimeoutException) { }
        catch (Exception) { }
    }

    public void Dispose()
    {
        Close();
        _port?.Dispose();
    }
}
