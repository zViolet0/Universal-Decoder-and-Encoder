using System.Text;

namespace UDnE;

public sealed record IoOptions(string? InFile, string? OutFile, string Text);

/// <summary>Handles where input comes from (text, file, pipe) and where output goes (console, file, pipe).</summary>
public static class IoHelper
{
    /// <summary>Pulls "-i file" and "-o file" out of the arguments. Everything else is treated as text.</summary>
    public static IoOptions Parse(IEnumerable<string> args)
    {
        var list = args.ToList();
        string? inFile = null, outFile = null;
        var text = new List<string>();

        for (int i = 0; i < list.Count; i++)
        {
            switch (list[i])
            {
                case "-i" or "--in":
                    inFile = ValueAfter(list, ref i, "-i");
                    break;
                case "-o" or "--out":
                    outFile = ValueAfter(list, ref i, "-o");
                    break;
                default:
                    text.Add(list[i]);
                    break;
            }
        }

        return new IoOptions(inFile, outFile, string.Join(' ', text));
    }

    /// <summary>Input priority: -i file, then typed text, then piped stdin.</summary>
    public static byte[] ReadInput(IoOptions io)
    {
        if (io.InFile is not null)
        {
            if (io.Text.Length > 0)
                throw new ArgumentException("Give either text or -i <file>, not both.");
            if (!File.Exists(io.InFile))
                throw new FileNotFoundException($"File not found: {Path.GetFullPath(io.InFile)}");
            return File.ReadAllBytes(io.InFile);
        }

        if (io.Text.Length > 0)
            return Encoding.UTF8.GetBytes(io.Text);

        if (Console.IsInputRedirected)
        {
            using var stdin = Console.OpenStandardInput();
            using var ms = new MemoryStream();
            stdin.CopyTo(ms);
            return ms.ToArray();
        }

        throw new ArgumentException("No input. Give some text, use -i <file>, or pipe data in.");
    }

    /// <summary>Output goes to -o file, or raw bytes to stdout if piped, or the console otherwise.</summary>
    public static void WriteOutput(byte[] data, string? outFile, Action<byte[]> printToConsole)
    {
        if (outFile is not null)
        {
            File.WriteAllBytes(outFile, data);
            Console.Error.WriteLine($"Wrote {data.Length} bytes to {Path.GetFullPath(outFile)}");
        }
        else if (Console.IsOutputRedirected)
        {
            using var stdout = Console.OpenStandardOutput();
            stdout.Write(data, 0, data.Length);
        }
        else
        {
            printToConsole(data);
        }
    }

    private static string ValueAfter(List<string> list, ref int i, string flag)
    {
        if (i + 1 >= list.Count) throw new ArgumentException($"{flag} needs a value.");
        return list[++i];
    }
}
