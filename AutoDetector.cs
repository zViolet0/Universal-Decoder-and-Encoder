using System.Text;
using System.Text.RegularExpressions;

namespace UDnE;

/// <summary>One possible way to decode the input.</summary>
/// <param name="Score">Higher = more likely. Format match + bonus if the output looks meaningful.</param>
/// <param name="Meaningful">True if the output is readable text (or another gzip layer).</param>
public sealed record Candidate(ICodec Codec, byte[] Output, int Score, bool Meaningful);

public static class AutoDetector
{
    // Codec name -> "how much does this input look like my format?" (0 = not at all).
    // Codecs that need a key (xor) or have no recognizable shape (caesar) are left out on purpose.
    private static readonly Dictionary<string, Func<byte[], int>> Heuristics = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gzip"] = d => d.Length > 2 && d[0] == 0x1F && d[1] == 0x8B ? 95 : 0,

        ["binary"] = d =>
        {
            string s = Compact(d);
            return s.Length > 0 && s.Length % 8 == 0 && Regex.IsMatch(s, "^[01]+$") ? 90 : 0;
        },

        ["url"] = d => Regex.IsMatch(Text(d), "%[0-9A-Fa-f]{2}") ? 90 : 0,

        ["hex"] = d =>
        {
            string s = Compact(d).Replace("0x", "");
            return s.Length >= 2 && s.Length % 2 == 0 && Regex.IsMatch(s, "^[0-9a-fA-F]+$") ? 60 : 0;
        },

        // All-uppercase letters + 2-7 is much more likely to be Base32 than Base64.
        ["base32"] = d =>
        {
            string s = Compact(d);
            return s.Length >= 8 && s.Length % 8 == 0 && Regex.IsMatch(s, "^[A-Z2-7]+=*$") ? 55 : 0;
        },

        ["base64"] = d =>
        {
            // Only newlines are allowed inside; a normal sentence with spaces is not Base64.
            string s = Text(d).Trim().Replace("\r", "").Replace("\n", "");
            if (s.Length < 4 || s.Length % 4 != 0 || !Regex.IsMatch(s, "^[A-Za-z0-9+/]+={0,2}$")) return 0;
            return s.IndexOfAny(new[] { '=', '+', '/' }) >= 0 ? 60 : 50;
        },
    };

    /// <summary>All codecs that could decode this input, best guess first.</summary>
    public static List<Candidate> Candidates(byte[] data)
    {
        var results = new List<Candidate>();

        foreach (var codec in CodecRegistry.All)
        {
            if (!Heuristics.TryGetValue(codec.Name, out var check)) continue;

            int score = check(data);
            if (score == 0) continue;

            byte[] output;
            try { output = codec.Decode(data, null); }
            catch { continue; } // looked right, but isn't actually valid

            bool meaningful = IsMeaningful(output);
            results.Add(new Candidate(codec, output, score + (meaningful ? 40 : 0), meaningful));
        }

        return results.OrderByDescending(c => c.Score).ToList();
    }

    /// <summary>
    /// Keeps decoding while the best guess produces something meaningful.
    /// Returns the final bytes and the codecs used, outermost layer first.
    /// </summary>
    public static (byte[] Output, List<string> Layers) DecodeLayers(byte[] data, int maxDepth = 5)
    {
        var layers = new List<string>();

        while (layers.Count < maxDepth)
        {
            var best = Candidates(data).FirstOrDefault(c => c.Meaningful);
            if (best is null) break;

            layers.Add(best.Codec.Name);
            data = best.Output;
        }

        return (data, layers);
    }

    // ---- helpers ----------------------------------------------------------

    private static string Text(byte[] d) => Encoding.UTF8.GetString(d);

    private static string Compact(byte[] d) => new(Text(d).Where(c => !char.IsWhiteSpace(c)).ToArray());

    /// <summary>Readable UTF-8 text, or the start of another gzip layer.</summary>
    private static bool IsMeaningful(byte[] data)
    {
        if (data.Length == 0) return false;
        if (data.Length > 2 && data[0] == 0x1F && data[1] == 0x8B) return true;

        try
        {
            string s = new UTF8Encoding(false, true).GetString(data);
            return s.All(c => !char.IsControl(c) || c is '\r' or '\n' or '\t');
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
