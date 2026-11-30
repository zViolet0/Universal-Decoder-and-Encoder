namespace UDnE;

public interface ICodec
{
    /// <summary>Name used on the command line, e.g. "base64".</summary>
    string Name { get; }

    string Description { get; }

    /// <summary>Describes the optional argument ("key", "shift"...) or null if the codec takes none.</summary>
    string? ArgHint => null;

    byte[] Encode(byte[] data, string? arg);
    byte[] Decode(byte[] data, string? arg);

    /// <summary>Cheap check used by auto-detect later on.</summary>
    bool CanDecode(byte[] data) => true;
}
