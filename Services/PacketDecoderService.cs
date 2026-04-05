namespace WebLocalNetMon.Services;

public class PacketDecoderService : IPacketDecoderService
{
    private const string Green = "text-success";
    private const string Red = "text-danger";
    private const string Orange = "text-warning";
    private const string Blue = "text-primary";
    private const string Gray = "text-secondary";
    private const string Dark = "text-dark";

    public (int? address, string statusText, bool isError) DecodePacketSummary(byte[] packet, bool useIBit)
    {
        if (packet == null || packet.Length == 0)
            return (null, "        ", false);

        byte opcode = packet[0];
        int? address = null;
        string status = "        ";
        bool isError = false;

        int lengthBits = opcode & 0x60;

        switch (lengthBits)
        {
            case 0x00: // 2-byte packets
                switch (opcode)
                {
                    case 0x85: status = "EmrgSTOP"; break;
                    case 0x83: status = "POWER on"; break;
                    case 0x82: status = "POWERoff"; break;
                }
                break;

            case 0x20: // 4-byte packets
                if (packet.Length < 4) break;
                switch (opcode)
                {
                    case 0xBF:
                        status = "REQaddr ";
                        break;
                    case 0xBD:
                        address = ((packet[2] & 0x0F) << 7) | ((packet[1] & 0x7F)) + 1;
                        status = (packet[2] & 0x20) != 0 ? "closed  " : "thrown  ";
                        break;
                    case 0xBC:
                        status = "REQsw   ";
                        break;
                    case 0xBB:
                        address = packet[1];
                        status = "REQdata ";
                        break;
                    case 0xBA:
                        status = "MOVEslot";
                        break;
                    case 0xB9:
                        status = "LINK    ";
                        break;
                    case 0xB8:
                        status = "UNLINK  ";
                        break;
                    case 0xB6:
                        status = "Set Func";
                        break;
                    case 0xB4:
                        status = "Long ACK";
                        break;
                    case 0xB2:
                        if (useIBit)
                        {
                            int addr = (packet[2] & 0x0F) << 7;
                            addr |= (packet[1] & 0x7F);
                            addr <<= 1;
                            addr |= (packet[2] >> 5) & 0x01;
                            addr += 1;
                            address = addr;
                        }
                        else
                        {
                            address = ((packet[2] & 0x0F) << 7) | ((packet[1] & 0x7F)) + 1;
                        }
                        status = (packet[2] & 0x10) != 0 ? "(HI)    " : "(LO)    ";
                        break;
                    case 0xB1:
                        address = ((packet[2] & 0x0F) << 7) | ((packet[1] << 1)) + 1;
                        if ((packet[2] & 0x20) == 0)
                            address |= 0x01;
                        if ((packet[2] & 0x40) != 0)
                            status = (packet[2] & 0x10) != 0 ? "(HI)    " : "(LO)    ";
                        else
                            status = (packet[2] & 0x10) != 0 ? "closed  " : "thrown  ";
                        break;
                    case 0xB0:
                        address = ((packet[2] & 0x0F) << 7) | ((packet[1] & 0x7F)) + 1;
                        status = (packet[2] & 0x20) != 0 ? "closed  " : "thrown  ";
                        break;
                    case 0xA2:
                        address = packet[1];
                        status = "SetSound";
                        break;
                    case 0xA1:
                        address = packet[1];
                        status = "Set Dir ";
                        break;
                    case 0xA0:
                        address = packet[1];
                        status = "SetSpeed";
                        break;
                }
                break;

            case 0x40: // 6-byte packets
                status = "Reserved";
                break;

            case 0x60: // Variable-length packets
                if (packet.Length < 2) break;
                int varLen = packet[1] & 0x7F;
                switch (opcode)
                {
                    case 0xEF:
                        if (varLen != 14) { status = "BAD pkt "; isError = true; break; }
                        if (packet.Length > 2) address = packet[2];
                        status = "WRT Slot";
                        break;
                    case 0xE7:
                        if (varLen != 14) { status = "BAD pkt "; isError = true; break; }
                        if (packet.Length > 2) address = packet[2];
                        status = "RD slot ";
                        break;
                    case 0xED:
                        status = "SND pkt ";
                        break;
                    case 0xE5:
                        status = "PEER msg";
                        break;
                }
                break;
        }

        return (address, status, isError);
    }

    public List<DecodeEntry> DecodePacketDetail(byte[] packet)
    {
        var entries = new List<DecodeEntry>();

        if (packet == null || packet.Length == 0)
        {
            entries.Add(new DecodeEntry("No packet data", Red));
            return entries;
        }

        byte opcode = packet[0];
        int lengthBits = opcode & 0x60;

        switch (lengthBits)
        {
            case 0x00: // 2-byte packets
                DecodeDetail2Byte(packet, opcode, entries);
                break;
            case 0x20: // 4-byte packets
                DecodeDetail4Byte(packet, opcode, entries);
                break;
            case 0x40: // 6-byte packets
                entries.Add(new DecodeEntry("Six byte packet (Reserved)", Green));
                break;
            case 0x60: // Variable-length packets
                DecodeDetailVariable(packet, opcode, entries);
                break;
        }

        return entries;
    }

    private void DecodeDetail2Byte(byte[] p, byte opcode, List<DecodeEntry> entries)
    {
        switch (opcode)
        {
            case 0x85:
                entries.Add(new DecodeEntry("Force Idle state, Emergency Stop!", Red));
                break;
            case 0x83:
                entries.Add(new DecodeEntry("GLOBAL power ON", Green));
                break;
            case 0x82:
                entries.Add(new DecodeEntry("GLOBAL power OFF", Green));
                break;
            default:
                entries.Add(new DecodeEntry($"Unknown OpCode: 0x{opcode:X2}", Red));
                break;
        }
    }

    private void DecodeDetail4Byte(byte[] p, byte opcode, List<DecodeEntry> entries)
    {
        if (p.Length < 4)
        {
            entries.Add(new DecodeEntry("Packet too short for 4-byte opcode", Red));
            return;
        }

        switch (opcode)
        {
            case 0xBF:
                entries.Add(new DecodeEntry("Request LocoNet Address", Green));
                entries.Add(new DecodeEntry($"Address Requested = {p[1]:X2} {p[2]:X2}", Red));
                break;

            case 0xBD:
                entries.Add(new DecodeEntry("Request State of Switch with Acknowledgement", Green));
                int bdAddr = ((p[2] & 0x0F) << 7) | ((p[1] & 0x7F)) + 1;
                entries.Add(new DecodeEntry($"Switch Address = {bdAddr}", Red));
                entries.Add((p[2] & 0x20) == 0
                    ? new DecodeEntry("Switch is Thrown", Red)
                    : new DecodeEntry("Switch is Closed", Green));
                break;

            case 0xBC:
                entries.Add(new DecodeEntry("Request State of Switch", Green));
                int bcAddr = ((p[2] & 0x0F) << 7) | ((p[1] & 0x7F)) + 1;
                entries.Add(new DecodeEntry($"Switch Address = {bcAddr}", Red));
                entries.Add((p[2] & 0x20) == 0
                    ? new DecodeEntry("Switch is Thrown", Red)
                    : new DecodeEntry("Switch is Closed", Green));
                break;

            case 0xBB:
                entries.Add(new DecodeEntry("Request Slot Data/Status Block", Green));
                entries.Add(new DecodeEntry($"Slot = {p[1]}", Red));
                break;

            case 0xBA:
                entries.Add(new DecodeEntry("Move Source Slot to Destination Slot", Green));
                entries.Add(new DecodeEntry($"Source Slot = {p[1]}", Red));
                entries.Add(new DecodeEntry($"Destination Slot = {p[2]}", Red));
                break;

            case 0xB9:
                entries.Add(new DecodeEntry("Link Source Slot to Destination Slot", Green));
                entries.Add(new DecodeEntry($"Source Slot = {p[1]}", Red));
                entries.Add(new DecodeEntry($"Destination Slot = {p[2]}", Red));
                break;

            case 0xB8:
                entries.Add(new DecodeEntry("UnLink Source Slot from Destination Slot", Green));
                entries.Add(new DecodeEntry($"Source Slot = {p[1]}", Red));
                entries.Add(new DecodeEntry($"Destination Slot = {p[2]}", Red));
                break;

            case 0xB6:
                entries.Add(new DecodeEntry("Set Function Bits in a CONSIST UpLink Element", Green));
                entries.Add(new DecodeEntry($"Slot = {p[1]}", Red));
                AppendDirf(p[2], entries);
                break;

            case 0xB5:
                entries.Add(new DecodeEntry("Write Status into Specified Slot", Green));
                entries.Add(new DecodeEntry($"Slot = {p[1]}", Red));
                entries.Add(new DecodeEntry($"Status bits = 0x{p[2]:X2}", Red));
                break;

            case 0xB4:
                entries.Add(new DecodeEntry("Long Acknowledge", Green));
                entries.Add(new DecodeEntry($"OpCode Responding to = 0x{p[1]:X2}", Red));
                entries.Add(new DecodeEntry($"Response to OpCode = 0x{p[2]:X2}", Red));
                break;

            case 0xB2:
                entries.Add(new DecodeEntry("General Sensor Input Codes", Green));
                int b2Addr = ((p[2] & 0x0F) << 7) | ((p[1] & 0x7F)) + 1;
                entries.Add(new DecodeEntry($"Address = {b2Addr}", Red));
                entries.Add((p[2] & 0x20) == 0
                    ? new DecodeEntry("Control bit (X) = 0", Red)
                    : new DecodeEntry("Control bit (X) = 1", Red));
                entries.Add((p[2] & 0x10) == 0
                    ? new DecodeEntry("Sensor Input Low (0v)", Red)
                    : new DecodeEntry("Sensor Input High (>+6V)", Red));
                break;

            case 0xB1:
                entries.Add(new DecodeEntry("Turnout Sensor State Report", Green));
                int b1Addr = ((p[2] & 0x0F) << 7) | ((p[1] << 1)) + 1;
                if ((p[2] & 0x20) == 0) b1Addr |= 0x01;
                entries.Add(new DecodeEntry($"Address = {b1Addr}", Red));
                if ((p[2] & 0x40) != 0)
                    entries.Add((p[2] & 0x10) == 0
                        ? new DecodeEntry("Turnout Sensor is Low (0v)", Red)
                        : new DecodeEntry("Turnout Sensor is High (>6v)", Red));
                else
                    entries.Add((p[2] & 0x10) == 0
                        ? new DecodeEntry("Turnout output line is Low (0v)", Red)
                        : new DecodeEntry("Turnout output line is High (>6v)", Red));
                break;

            case 0xB0:
                entries.Add(new DecodeEntry("Request Switch Function", Green));
                int b0Addr = ((p[2] & 0x0F) << 7) | ((p[1] & 0x7F)) + 1;
                entries.Add(new DecodeEntry($"Address = {b0Addr}", Red));
                entries.Add((p[2] & 0x20) == 0
                    ? new DecodeEntry("Thrown/Red", Red)
                    : new DecodeEntry("Closed/Green", Green));
                entries.Add((p[2] & 0x10) == 0
                    ? new DecodeEntry("Output Off", Green)
                    : new DecodeEntry("Output On", Green));
                break;

            case 0xA2:
                entries.Add(new DecodeEntry("Set Slot Sound Value", Green));
                entries.Add(new DecodeEntry($"Slot = {p[1]}", Red));
                entries.Add(new DecodeEntry($"Sound Value = {p[2]}", Blue));
                break;

            case 0xA1:
                entries.Add(new DecodeEntry("Set Slot Direction and F0 - F4 State", Green));
                entries.Add(new DecodeEntry($"Slot = {p[1]}", Red));
                AppendDirf(p[2], entries);
                break;

            case 0xA0:
                entries.Add(new DecodeEntry("Set Slot Speed Value", Green));
                entries.Add(new DecodeEntry($"Slot = {p[1]}", Red));
                entries.Add(new DecodeEntry($"Speed Value = {p[2]}", Blue));
                break;

            default:
                entries.Add(new DecodeEntry($"Unknown OpCode: 0x{opcode:X2}", Red));
                break;
        }
    }

    private void DecodeDetailVariable(byte[] p, byte opcode, List<DecodeEntry> entries)
    {
        if (p.Length < 2)
        {
            entries.Add(new DecodeEntry("Packet too short", Red));
            return;
        }

        int packetCount = p[1] & 0x7F;

        switch (opcode)
        {
            case 0xEF:
            case 0xE7:
                if (packetCount != 14)
                {
                    entries.Add(new DecodeEntry($"OpCode 0x{opcode:X2} has an invalid packet count", Red));
                    entries.Add(new DecodeEntry($"  Total Packet count should be 14, actual value = {packetCount}", Red));
                    return;
                }

                entries.Add(opcode == 0xEF
                    ? new DecodeEntry("Write 10 bytes of Slot Data", Green)
                    : new DecodeEntry("Read 10 bytes of Slot Data", Green));

                if (p.Length < 14)
                {
                    entries.Add(new DecodeEntry("Packet data incomplete", Red));
                    return;
                }

                int slot = p[2];
                entries.Add(new DecodeEntry($"Slot = {slot}", Red));

                int stat = p[3];
                AppendSlotStatus(stat, entries);

                int addrLow = p[4] & 0x7F;
                int addrHigh = p[9] & 0x7F;
                if (addrHigh == 0)
                    entries.Add(new DecodeEntry($"Address (Short) = {addrLow}", Red));
                else
                    entries.Add(new DecodeEntry($"Address (Long) = {addrLow | (addrHigh << 7)}", Red));

                int speed = p[5] & 0x7F;
                if (speed == 0)
                    entries.Add(new DecodeEntry("Speed = 0 (Rolling Stop)", Gray));
                else if (speed == 1)
                    entries.Add(new DecodeEntry("Speed = 1 (Emergency Stop)", Gray));
                else
                    entries.Add(new DecodeEntry($"Speed = {speed}", Gray));

                int dirf = p[6];
                AppendDirf(dirf, entries);

                int trackStatus = p[7] & 0x7F;
                entries.Add(new DecodeEntry("Track Status:", Green));
                if ((trackStatus & 0x08) != 0) entries.Add(new DecodeEntry("  Programming TRACK in this Master is BUSY", Green));
                if ((trackStatus & 0x04) != 0) entries.Add(new DecodeEntry("  This Master IMPLEMENTS LocoNet 1.1 capability", Green));
                else entries.Add(new DecodeEntry("  Master is DT200", Green));
                if ((trackStatus & 0x02) != 0) entries.Add(new DecodeEntry("  TRACK is PAUSED, Broadcast EMERGENCY STOP", Green));
                if ((trackStatus & 0x01) != 0) entries.Add(new DecodeEntry("  DCC packets are ON in MASTER, Global POWER up", Green));

                int stat2 = p[8];
                entries.Add(new DecodeEntry("Slot Status 2:", Green));
                if ((stat2 & 0x04) != 0) entries.Add(new DecodeEntry("  Expansion in ID1/ID2", Green));
                else entries.Add(new DecodeEntry("  ENCODED alias", Green));
                if ((stat2 & 0x02) != 0) entries.Add(new DecodeEntry("  Expansion ID1/ID2 is not ID usage", Green));
                if ((stat2 & 0x01) != 0) entries.Add(new DecodeEntry("  This slot has SUPPRESSED ADV consist", Green));

                int slotSound = p[10] & 0x0F;
                entries.Add(new DecodeEntry("Active Sound Functions:", Green));
                if (slotSound == 0)
                    entries.Add(new DecodeEntry("  No Slot Sounds active", Green));
                else
                {
                    if ((slotSound & 0x08) != 0) entries.Add(new DecodeEntry("  Slot Sound 4 (F8) active", Green));
                    if ((slotSound & 0x04) != 0) entries.Add(new DecodeEntry("  Slot Sound 3 (F7) active", Green));
                    if ((slotSound & 0x02) != 0) entries.Add(new DecodeEntry("  Slot Sound 2 (F6) active", Green));
                    if ((slotSound & 0x01) != 0) entries.Add(new DecodeEntry("  Slot Sound 1 (F5) active", Green));
                }

                int id1 = p[11] & 0x7F;
                int id2 = p[12] & 0x7F;
                entries.Add(new DecodeEntry("Device ID:", Green));
                if (id1 == 0 && id2 == 0)
                    entries.Add(new DecodeEntry("  No ID being used (ID = 0)", Green));
                else
                    entries.Add(new DecodeEntry($"  Device ID = {(id2 << 7) | id1}", Green));
                break;

            case 0xED:
                entries.Add(new DecodeEntry("SEND n-byte packet immediate (see Hex Value)", Green));
                break;

            case 0xE5:
                entries.Add(new DecodeEntry("Move 8 bytes PEER to PEER, SRC->DST (see Hex Value)", Green));
                break;

            default:
                entries.Add(new DecodeEntry($"Unknown OpCode: 0x{opcode:X2}", Red));
                break;
        }
    }

    private void AppendDirf(int dirf, List<DecodeEntry> entries)
    {
        entries.Add((dirf & 0x20) == 0
            ? new DecodeEntry("Locomotive Direction = REVERSE", Blue)
            : new DecodeEntry("Locomotive Direction = FORWARD", Blue));
        entries.Add((dirf & 0x10) == 0
            ? new DecodeEntry("Directional Lighting = OFF", Blue)
            : new DecodeEntry("Directional Lighting = ON", Blue));
        entries.Add((dirf & 0x08) == 0
            ? new DecodeEntry("F4 = OFF", Blue)
            : new DecodeEntry("F4 = ON", Blue));
        entries.Add((dirf & 0x04) == 0
            ? new DecodeEntry("F3 = OFF", Blue)
            : new DecodeEntry("F3 = ON", Blue));
        entries.Add((dirf & 0x02) == 0
            ? new DecodeEntry("F2 = OFF", Blue)
            : new DecodeEntry("F2 = ON", Blue));
        entries.Add((dirf & 0x01) == 0
            ? new DecodeEntry("F1 = OFF", Blue)
            : new DecodeEntry("F1 = ON", Blue));
    }

    private void AppendSlotStatus(int status, List<DecodeEntry> entries)
    {
        if ((status & 0x80) != 0)
            entries.Add(new DecodeEntry("Slot Purge bit set", Blue));

        int con = ((status & 0x40) >> 5) | ((status & 0x08) >> 3);
        entries.Add(con switch
        {
            0x3 => new DecodeEntry("LOGICAL MID CONSIST, Linked up AND down", Blue),
            0x2 => new DecodeEntry("LOGICAL CONSIST TOP, Only linked downwards", Blue),
            0x1 => new DecodeEntry("LOGICAL CONSIST SUB-MEMBER, Only linked upwards", Blue),
            _ => new DecodeEntry("FREE locomotive, no CONSIST indirection/linking", Blue)
        });

        int busyActive = ((status & 0x20) >> 4) | ((status & 0x10) >> 4);
        entries.Add(busyActive switch
        {
            0x3 => new DecodeEntry("IN_USE LocoNet address in use. Address is in Slot - REFRESHED", Blue),
            0x2 => new DecodeEntry("IDLE LocoNet Address is in SLOT - NOT refreshed", Blue),
            0x1 => new DecodeEntry("COMMON LocoNet address is in Slot - refreshed", Blue),
            _ => new DecodeEntry("FREE SLOT, no valid DATA - not refreshed", Blue)
        });

        int decoderType = status & 0x07;
        entries.Add(decoderType switch
        {
            0x7 => new DecodeEntry("128 Step decoder, allow advanced DCC consisting", Blue),
            0x4 => new DecodeEntry("28 Step decoder, allow advanced DCC consisting", Blue),
            0x3 => new DecodeEntry("Send 128 speed mode packets", Blue),
            0x2 => new DecodeEntry("14 step MODE", Blue),
            0x1 => new DecodeEntry("28 step. Generate Trinary packets for this Mobile ADR", Blue),
            _ => new DecodeEntry("28 step/3 BYTE PKT regular mode", Blue)
        });
    }
}
