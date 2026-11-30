<div align="center">
<h1>Universal Decoder and Encoder</h1>

<h3>A lightweight and simple-to-use decoder/encoder.</h3>

<p>UDnE is a small command-line tool for encoding and decoding data in a bunch of common formats.</p>
</div>

---

## Features

- **8 built-in codecs** (more coming)
- **Chaining:** combine codecs, e.g. `xor:key+gzip+base64`
- **Two modes:** interactive prompt or one-shot commands
- **Binary-safe:** works on raw bytes internally, and prints hex if the result isn't readable text
- **Easy to extend:** every format implements one small interface

## Supported codecs

| Codec      | Argument  | Description                                      |
|------------|-----------|--------------------------------------------------|
| `base64`   |           | Base64 (RFC 4648)                                |
| `base32`   |           | Base32 (RFC 4648)                                |
| `hex`      |           | Hexadecimal                                      |
| `binary`   |           | Binary text (8 bits per byte)                    |
| `url`      |           | URL / percent-encoding                           |
| `caesar`   | `shift`   | Caesar cipher (default shift 13, i.e. ROT13)     |
| `xor`      | `key`     | XOR with a repeating key                         |
| `gzip`     |           | GZip compression                                 |

Run `udne list` to see the current list at any time.

## Getting started

### Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download)

### Build and run

```bash
git clone https://github.com/zViolet0/Universal-Decoder-and-Encoder
cd UDnE
dotnet run
```

To pass arguments through `dotnet run`, put `--` before them:

```bash
dotnet run -- encode base64 hello world
```

To build a standalone executable:

```bash
dotnet publish -c Release
```

## Usage

### Interactive mode

Run `udne` with no arguments to get a prompt:

```
UDnE (Universal Decoder and Encoder) v0.1.0-beta
Type 'help' for commands, 'exit' to quit.

udne> encode base64 hello world
aGVsbG8gd29ybGQ=
udne> decode hex 68656c6c6f
hello
udne> list
```

### One-shot mode

```
udne encode <chain> <text>
udne decode <chain> <text>
udne list
udne help
```

### Examples

```bash
# Simple encode / decode
udne encode base64 hello world
udne decode base64 aGVsbG8gd29ybGQ=

# Hex
udne decode hex 68656c6c6f

# Caesar cipher with a custom shift
udne encode caesar:3 hello

# Chain several codecs together
udne encode xor:key+gzip+base64 secret message
udne decode xor:key+gzip+base64 <output from above>
```

## Chaining

Codecs are joined with `+`. Arguments are attached with `:`.

```
xor:secret+gzip+base64
```

- **Encoding** runs the chain **left to right**.
- **Decoding** runs the chain **right to left**.

That means the same chain string works for both directions.

## Project structure

| File               | Purpose                                              |
|--------------------|------------------------------------------------------|
| `ICodec.cs`        | The interface every codec implements                 |
| `Codecs.cs`        | All built-in codec classes                           |
| `CodecRegistry.cs` | Registers codecs so they can be looked up by name    |
| `Pipeline.cs`      | Parses and runs codec chains                         |
| `Program.cs`       | Console front end                                    |

## Adding your own codec

1. Create a class that implements `ICodec`:

```csharp
public sealed class ReverseCodec : ICodec
{
    public string Name => "reverse";
    public string Description => "Reverses the bytes";

    public byte[] Encode(byte[] data, string? arg) => data.Reverse().ToArray();
    public byte[] Decode(byte[] data, string? arg) => data.Reverse().ToArray();
}
```

2. Register it in `CodecRegistry.cs`:

```csharp
Register(new ReverseCodec());
```

That's it. It will show up in `list` and can be used in chains right away.

## Contributing

Suggestions, bug reports and new codecs are welcome. Feel free to open an issue or reach out through any of the links below.

## Contact

Made by **Violet**.

- YouTube: [@zViolet0](https://www.youtube.com/@zViolet0)
- GitHub: [zViolet0](https://github.com/zViolet0)
- Discord: `zviolet0`
