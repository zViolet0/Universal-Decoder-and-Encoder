namespace UDnE;

public static class CodecRegistry
{
    private static readonly Dictionary<string, ICodec> Codecs = new(StringComparer.OrdinalIgnoreCase);

    static CodecRegistry()
    {
        // To add a new format: write a class that implements ICodec and register it here.
        Register(new Base64Codec());
        Register(new Base32Codec());
        Register(new HexCodec());
        Register(new BinaryCodec());
        Register(new UrlCodec());
        Register(new CaesarCodec());
        Register(new XorCodec());
        Register(new GzipCodec());
    }

    public static void Register(ICodec codec) => Codecs[codec.Name] = codec;

    public static IEnumerable<ICodec> All => Codecs.Values;

    public static ICodec Get(string name) =>
        Codecs.TryGetValue(name, out var codec)
            ? codec
            : throw new ArgumentException($"Unknown codec '{name}'. Type 'list' to see available codecs.");
}
