using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using LibHac;
using LibHac.Common.Keys;
using LibHac.FsSystem;
using LibHac.Tools.FsSystem.NcaUtils;

class Program
{
    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        string? ncaPath = null;
        string? keysPath = null;
        string? dumpPath = null;
        var offsets = new List<long>();
        int sectionIndex = 0;
        int sampleLength = 0x10;
        long blockHashLength = 0x8000;

        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            switch (arg)
            {
                case "--nca":
                    ncaPath = RequireNext(args, ref i, "--nca");
                    break;
                case "--keys":
                    keysPath = RequireNext(args, ref i, "--keys");
                    break;
                case "--offset":
                    offsets.Add(ParseNumber(RequireNext(args, ref i, "--offset")));
                    break;
                case "--length":
                    sampleLength = checked((int)ParseNumber(RequireNext(args, ref i, "--length")));
                    break;
                case "--section":
                    sectionIndex = checked((int)ParseNumber(RequireNext(args, ref i, "--section")));
                    break;
                case "--dump":
                    dumpPath = RequireNext(args, ref i, "--dump");
                    break;
                case "--block-hash":
                    blockHashLength = ParseNumber(RequireNext(args, ref i, "--block-hash"));
                    break;
                default:
                    return PrintUsage();
            }
        }

        if (ncaPath is null)
        {
            Console.Error.WriteLine("Missing required argument --nca <path>");
            return PrintUsage();
        }

        ncaPath = Path.GetFullPath(ncaPath);
        if (!File.Exists(ncaPath))
        {
            Console.Error.WriteLine($"NCA file not found: {ncaPath}");
            return 1;
        }

        if (sampleLength <= 0 || sampleLength > 0x10000)
        {
            Console.Error.WriteLine("Sample length must be between 1 and 0x10000 bytes.");
            return 1;
        }

        keysPath ??= TryResolveKeys(ncaPath);
        if (keysPath is null || !File.Exists(keysPath))
        {
            Console.Error.WriteLine("prod.keys not found. Provide with --keys <path>.");
            return 1;
        }

        keysPath = Path.GetFullPath(keysPath);
        if (offsets.Count == 0)
        {
            offsets.Add(0);
            offsets.Add(0x8000);
        }

        Console.WriteLine($"Using NCA: {ncaPath}");
        Console.WriteLine($"Using keys: {keysPath}");

        var keySet = KeySet.CreateDefaultKeySet();
        ExternalKeyReader.ReadKeyFile(keySet, filename: keysPath);
        keySet.SetMode(KeySet.Mode.Prod);

        using var storage = new LocalStorage(ncaPath, FileAccess.Read);
        var nca = new Nca(keySet, storage);

        using var rawStorage = nca.OpenRawStorage(sectionIndex);
        rawStorage.GetSize(out long sectionSize).ThrowIfFailure();
        Console.WriteLine($"Section {sectionIndex} size: 0x{sectionSize:X}");

        foreach (long offset in offsets)
        {
            if (offset < 0 || offset > sectionSize - sampleLength)
            {
                Console.WriteLine($"Offset 0x{offset:X} is outside the decrypted section.");
                continue;
            }

            byte[] sample = new byte[sampleLength];
            rawStorage.Read(offset, sample).ThrowIfFailure();
            Console.WriteLine($"Offset 0x{offset:X8}: {Convert.ToHexString(sample)}");
        }

        if (blockHashLength > 0 && blockHashLength <= sectionSize)
        {
            long span = Math.Min(blockHashLength, sectionSize);
            byte[] block = new byte[span];
            rawStorage.Read(0, block).ThrowIfFailure();
            byte[] hash = SHA256.HashData(block);
            Console.WriteLine($"SHA256[0:0x{span:X}] = {Convert.ToHexString(hash)}");
        }

        if (!string.IsNullOrEmpty(dumpPath))
        {
            string fullDumpPath = Path.GetFullPath(dumpPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullDumpPath) ?? ".");
            byte[] allData = new byte[sectionSize];
            rawStorage.Read(0, allData).ThrowIfFailure();
            File.WriteAllBytes(fullDumpPath, allData);
            Console.WriteLine($"Wrote decrypted section to {fullDumpPath}");
        }

        return 0;
    }

    private static string RequireNext(string[] args, ref int index, string name)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"{name} requires a value");
        }
        index++;
        return args[index];
    }

    private static long ParseNumber(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new FormatException("Expected numeric value");
        }

        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return Convert.ToInt64(text[2..], 16);
        }

        return long.Parse(text);
    }

    private static int PrintUsage()
    {
        Console.Error.WriteLine("Usage: dotnet run --project Zyujinx/tools/LibHacCompare -- --nca <path> [--keys <prod.keys>] [--offset <hex>] [--length <bytes>] [--section <index>] [--dump <file>] [--block-hash <size>]");
        Console.Error.WriteLine("Defaults: offsets=0,0x8000 length=0x10 block-hash=0x8000");
        return 1;
    }

    private static string? TryResolveKeys(string ncaPath)
    {
        static void AddCandidate(List<string> list, string? candidate)
        {
            if (!string.IsNullOrEmpty(candidate))
            {
                list.Add(candidate);
            }
        }

        var candidates = new List<string>();
        string cwd = Environment.CurrentDirectory;
        AddCandidate(candidates, Path.Combine(cwd, "prod.keys"));
        AddCandidate(candidates, Path.Combine(cwd, "system", "prod.keys"));
        AddCandidate(candidates, Path.Combine(cwd, "system", "keys", "prod.keys"));

        string baseDir = AppContext.BaseDirectory;
        AddCandidate(candidates, Path.Combine(baseDir, "prod.keys"));
        AddCandidate(candidates, Path.Combine(baseDir, "system", "prod.keys"));
        AddCandidate(candidates, Path.Combine(baseDir, "system", "keys", "prod.keys"));

        string ncaDir = Path.GetDirectoryName(ncaPath) ?? string.Empty;
        AddCandidate(candidates, Path.Combine(ncaDir, "prod.keys"));
        AddCandidate(candidates, Path.Combine(ncaDir, "..", "prod.keys"));

        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        AddCandidate(candidates, Path.Combine(documents, "Zyujinx", "system", "prod.keys"));

        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        AddCandidate(candidates, Path.Combine(profile, ".switch", "prod.keys"));

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string candidate in candidates)
        {
            if (string.IsNullOrEmpty(candidate))
            {
                continue;
            }

            string full = Path.GetFullPath(candidate);
            if (seen.Add(full) && File.Exists(full))
            {
                return full;
            }
        }

        return null;
    }
}
