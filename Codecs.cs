using System.IO.Compression;
using System.Text;

namespace UDnE;

internal static class Util
{
    public static string Text(byte[] data) => Encoding.UTF8.GetString(data);
    public static byte[] Bytes(string s) => Encoding.UTF8.GetBytes(s);
    public static string StripWhitespace(string s) => new(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
}

public sealed class Base64Codec : ICodec
{
    public string Name => "base64";
    public string Description => "Base64 (RFC 4648)";

    public byte[] Encode(byte[] data, string? arg) => Util.Bytes(Convert.ToBase64String(data));
    public byte[] Decode(byte[] data, string? arg) => Convert.FromBase64String(Util.StripWhitespace(Util.Text(data)));

    public bool CanDecode(byte[] data)
    {
        try { Decode(data, null); return true; } catch { return false; }
    }
}

public sealed class Base32Codec : ICodec
{
    private const string Alpha = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string Name => "base32";
    public string Description => "Base32 (RFC 4648)";

    public byte[] Encode(byte[] data, string? arg)
    {
        var sb = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (byte b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(Alpha[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
            buffer &= (1 << bits) - 1;
        }
        if (bits > 0) sb.Append(Alpha[(buffer << (5 - bits)) & 31]);
        while (sb.Length % 8 != 0) sb.Append('=');
        return Util.Bytes(sb.ToString());
    }

    public byte[] Decode(byte[] data, string? arg)
    {
        string s = Util.StripWhitespace(Util.Text(data)).TrimEnd('=').ToUpperInvariant();
        var output = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (char c in s)
        {
            int idx = Alpha.IndexOf(c);
            if (idx < 0) throw new FormatException($"Invalid Base32 character '{c}'.");
            buffer = (buffer << 5) | idx;
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
            buffer &= (1 << bits) - 1;
        }
        return output.ToArray();
    }
}

public sealed class HexCodec : ICodec
{
    public string Name => "hex";
    public string Description => "Hexadecimal";

    public byte[] Encode(byte[] data, string? arg) => Util.Bytes(Convert.ToHexString(data).ToLowerInvariant());

    public byte[] Decode(byte[] data, string? arg)
    {
        string s = Util.StripWhitespace(Util.Text(data)).Replace("0x", "").Replace("-", "").Replace(",", "");
        return Convert.FromHexString(s);
    }
}

public sealed class BinaryCodec : ICodec
{
    public string Name => "binary";
    public string Description => "Binary text (8 bits per byte)";

    public byte[] Encode(byte[] data, string? arg) =>
        Util.Bytes(string.Join(' ', data.Select(b => Convert.ToString(b, 2).PadLeft(8, '0'))));

    public byte[] Decode(byte[] data, string? arg)
    {
        string s = Util.StripWhitespace(Util.Text(data));
        if (s.Length % 8 != 0) throw new FormatException("Binary length must be a multiple of 8.");
        var result = new byte[s.Length / 8];
        for (int i = 0; i < result.Length; i++)
            result[i] = Convert.ToByte(s.Substring(i * 8, 8), 2);
        return result;
    }
}

public sealed class UrlCodec : ICodec
{
    public string Name => "url";
    public string Description => "URL / percent-encoding";

    public byte[] Encode(byte[] data, string? arg) => Util.Bytes(Uri.EscapeDataString(Util.Text(data)));
    public byte[] Decode(byte[] data, string? arg) => Util.Bytes(Uri.UnescapeDataString(Util.Text(data)));
}

public sealed class CaesarCodec : ICodec
{
    public string Name => "caesar";
    public string Description => "Caesar cipher (default shift 13 = ROT13)";
    public string? ArgHint => "shift";

    public byte[] Encode(byte[] data, string? arg) => Util.Bytes(Shift(Util.Text(data), ParseShift(arg)));
    public byte[] Decode(byte[] data, string? arg) => Util.Bytes(Shift(Util.Text(data), -ParseShift(arg)));

    private static int ParseShift(string? arg) =>
        string.IsNullOrEmpty(arg) ? 13 : int.Parse(arg);

    private static string Shift(string text, int shift)
    {
        shift = ((shift % 26) + 26) % 26;
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            if (c is >= 'a' and <= 'z') sb.Append((char)('a' + (c - 'a' + shift) % 26));
            else if (c is >= 'A' and <= 'Z') sb.Append((char)('A' + (c - 'A' + shift) % 26));
            else sb.Append(c);
        }
        return sb.ToString();
    }
}

public sealed class XorCodec : ICodec
{
    public string Name => "xor";
    public string Description => "XOR with a repeating key (encode and decode are the same)";
    public string? ArgHint => "key";

    public byte[] Encode(byte[] data, string? arg) => Apply(data, arg);
    public byte[] Decode(byte[] data, string? arg) => Apply(data, arg);

    private static byte[] Apply(byte[] data, string? key)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentException("xor needs a key, e.g. xor:secret");
        byte[] k = Util.Bytes(key);
        var result = new byte[data.Length];
        for (int i = 0; i < data.Length; i++)
            result[i] = (byte)(data[i] ^ k[i % k.Length]);
        return result;
    }
}

public sealed class GzipCodec : ICodec
{
    public string Name => "gzip";
    public string Description => "GZip compression";

    public byte[] Encode(byte[] data, string? arg)
    {
        using var output = new MemoryStream();
        using (var gz = new GZipStream(output, CompressionLevel.Optimal))
            gz.Write(data, 0, data.Length);
        return output.ToArray();
    }

    public byte[] Decode(byte[] data, string? arg)
    {
        using var input = new MemoryStream(data);
        using var gz = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gz.CopyTo(output);
        return output.ToArray();
    }

    public bool CanDecode(byte[] data) => data.Length > 2 && data[0] == 0x1F && data[1] == 0x8B;
}
