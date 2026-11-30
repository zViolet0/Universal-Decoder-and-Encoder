using System.Text;
using UDnE;

const string Version = "1.0-beta.1";

if (args.Length == 0)
{
    RunInteractive();
    return 0;
}

return RunCommand(args[0], args.Skip(1).ToArray());

// ---------------------------------------------------------------------------

int RunCommand(string command, string[] rest)
{
    try
    {
        switch (command.ToLowerInvariant())
        {
            case "encode":
            case "decode":
                if (rest.Length < 2)
                {
                    Console.Error.WriteLine($"Usage: udne {command} <chain> <text>");
                    return 1;
                }
                string text = string.Join(' ', rest.Skip(1));
                var pipeline = Pipeline.Parse(rest[0]);
                byte[] input = Encoding.UTF8.GetBytes(text);
                byte[] output = command.Equals("encode", StringComparison.OrdinalIgnoreCase)
                    ? pipeline.Encode(input)
                    : pipeline.Decode(input);
                PrintOutput(output);
                return 0;

            case "list":
                PrintList();
                return 0;

            case "help":
            case "-h":
            case "--help":
                PrintHelp();
                return 0;

            default:
                Console.Error.WriteLine($"Unknown command '{command}'. Try 'help'.");
                return 1;
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Error: {ex.Message}");
        return 1;
    }
}

void RunInteractive()
{
    Console.WriteLine($"UDnE (Universal Decoder and Encoder) v{Version}");
    Console.WriteLine("Type 'help' for commands, 'exit' to quit.\n");

    while (true)
    {
        Console.Write("udne> ");
        string? line = Console.ReadLine();
        if (line is null) break;
        line = line.Trim();
        if (line.Length == 0) continue;
        if (line is "exit" or "quit") break;

        // command, chain, then everything else is the text (spaces allowed)
        string[] parts = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        RunCommand(parts[0], parts.Skip(1).ToArray());
    }
}

void PrintOutput(byte[] data)
{
    try
    {
        // Strict UTF-8: throws if the bytes aren't valid text.
        string s = new UTF8Encoding(false, true).GetString(data);
        Console.WriteLine(s);
    }
    catch (DecoderFallbackException)
    {
        Console.WriteLine($"[binary data, {data.Length} bytes, shown as hex]");
        Console.WriteLine(Convert.ToHexString(data).ToLowerInvariant());
    }
}

void PrintList()
{
    Console.WriteLine("Available codecs:");
    foreach (var c in CodecRegistry.All)
    {
        string name = c.ArgHint is null ? c.Name : $"{c.Name}:<{c.ArgHint}>";
        Console.WriteLine($"  {name,-16} {c.Description}");
    }
}

void PrintHelp()
{
    Console.WriteLine($"UDnE v{Version}\n");
    Console.WriteLine("Usage:");
    Console.WriteLine("  udne                         start interactive mode");
    Console.WriteLine("  udne encode <chain> <text>   encode text");
    Console.WriteLine("  udne decode <chain> <text>   decode text");
    Console.WriteLine("  udne list                    show all codecs");
    Console.WriteLine();
    Console.WriteLine("Chains join codecs with '+'. Encoding goes left to right, decoding right to left.");
    Console.WriteLine("Codecs with an argument use ':', e.g. xor:secret or caesar:3");
    Console.WriteLine();
    Console.WriteLine("Examples:");
    Console.WriteLine("  udne encode base64 hello world");
    Console.WriteLine("  udne decode hex 68656c6c6f");
    Console.WriteLine("  udne encode xor:key+base64 secret message");
    Console.WriteLine("  udne decode xor:key+base64 <the output from above>");
}
