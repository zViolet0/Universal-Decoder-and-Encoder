namespace UDnE;

/// <summary>
/// A chain of codecs, written like "xor:key+gzip+base64".
/// Encoding runs left to right, decoding runs right to left.
/// </summary>
public sealed class Pipeline
{
    private readonly List<(ICodec Codec, string? Arg)> _steps = new();

    public static Pipeline Parse(string chain)
    {
        var pipeline = new Pipeline();
        foreach (string part in chain.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int colon = part.IndexOf(':');
            string name = colon < 0 ? part : part[..colon];
            string? arg = colon < 0 ? null : part[(colon + 1)..];
            pipeline._steps.Add((CodecRegistry.Get(name), arg));
        }
        if (pipeline._steps.Count == 0) throw new ArgumentException("Empty codec chain.");
        return pipeline;
    }

    public byte[] Encode(byte[] data)
    {
        foreach (var (codec, arg) in _steps)
            data = codec.Encode(data, arg);
        return data;
    }

    public byte[] Decode(byte[] data)
    {
        for (int i = _steps.Count - 1; i >= 0; i--)
            data = _steps[i].Codec.Decode(data, _steps[i].Arg);
        return data;
    }
}
