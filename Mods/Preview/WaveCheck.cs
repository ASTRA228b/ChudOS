// SPDX-License-Identifier: GPL-3.0-only
using System.IO;

namespace ChudOS.Mods.Preview;
internal static class WaveCheck
{
    internal static string Validate(Stream input)
    {
        if (!input.CanSeek || input.Length < 44 || input.Length > 8 * 1024 * 1024)
            throw new FormatException("WAV size outside bounds");
        using var reader = new BinaryReader(input, System.Text.Encoding.UTF8, true);
        if (reader.ReadUInt32() != 0x46464952)
            throw new FormatException("RIFF header missing");
        long end = reader.ReadUInt32() + 8L;
        if (end > input.Length || end < 44 || reader.ReadUInt32() != 0x45564157)
            throw new FormatException("Invalid WAVE container bounds");
        bool format = false, data = false;
        int channels = 0, bits = 0, alignment = 0;
        uint rate = 0;
        while (input.Position + 8 <= end)
        {
            uint id = reader.ReadUInt32(), length = reader.ReadUInt32();
            long next = input.Position + length;
            if (next > end)
                throw new FormatException("WAV chunk exceeds container bounds");
            if (id == 0x20746D66)
            {
                if (length < 16)
                    throw new FormatException("Short WAV format chunk");
                int codec = reader.ReadUInt16();
                channels = reader.ReadUInt16();
                rate = reader.ReadUInt32();
                uint byteRate = reader.ReadUInt32();
                alignment = reader.ReadUInt16();
                bits = reader.ReadUInt16();
                if (channels is < 1 or > 2 || rate is < 8000 or > 192000 || !(codec == 1 && bits is 8 or 16 or 24 or 32 || codec == 3 && bits == 32) || alignment != channels * bits / 8 || byteRate != rate * alignment)
                    throw new FormatException("Unsupported or inconsistent PCM/float WAV format");
                format = true;
            }
            else if (id == 0x61746164)
            {
                if (!format || length == 0 || length % alignment != 0)
                    throw new FormatException("WAV data requires a valid format and whole sample frames");
                data = true;
            }

            input.Position = next + (length & 1);
        }

        if (!format || !data || input.Position != end)
            throw new FormatException("Missing WAV data or invalid chunk padding");
        return channels + " channels, " + rate + " Hz, " + bits + " bit WAV validated";
    }
}
