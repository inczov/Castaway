using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

// Build-environment shim for the windows-gnu Rust target.
//
// getrandom uses #[link(kind = "raw-dylib")] for bcryptprimitives.dll, which
// makes rustc invoke dlltool to synthesize an import library. This machine has
// no MinGW binutils, but the Rust toolchain ships lld-link, which can generate
// an equivalent import library from a .def file. This shim translates the
// dlltool command line rustc emits into an lld-link invocation.
internal static class Program
{
    private static int Main(string[] args)
    {
        string? defPath = null;
        string? outputLib = null;
        string dllName = "import.dll";

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-d":
                    if (i + 1 < args.Length) defPath = args[++i];
                    break;
                case "-l":
                    if (i + 1 < args.Length) outputLib = args[++i];
                    break;
                case "-D":
                    if (i + 1 < args.Length) dllName = args[++i];
                    break;
                case "-m":
                case "--temp-prefix":
                    i++; // value is not needed
                    break;
            }
        }

        if (defPath is null || outputLib is null)
        {
            Console.Error.WriteLine("dlltool shim: missing -d or -l argument");
            return 1;
        }

        var lldLink = Environment.GetEnvironmentVariable("LLD_LINK") ?? FindOnPath("lld-link.exe");
        if (lldLink is null)
        {
            Console.Error.WriteLine("dlltool shim: lld-link.exe not found (set LLD_LINK)");
            return 1;
        }

        var outputDir = Path.GetDirectoryName(Path.GetFullPath(outputLib))!;
        Directory.CreateDirectory(outputDir);
        var tempDef = Path.Combine(outputDir, "shim_" + Path.GetFileNameWithoutExtension(outputLib) + ".def");
        var tempDll = Path.Combine(outputDir, "shim_" + Path.GetFileNameWithoutExtension(outputLib) + ".dll");

        var defLines = File.ReadAllLines(defPath).ToList();
        if (!defLines.Any(l => l.TrimStart().StartsWith("LIBRARY", StringComparison.OrdinalIgnoreCase)))
        {
            defLines.Insert(0, "LIBRARY " + dllName);
        }
        File.WriteAllLines(tempDef, defLines);

        var startInfo = new ProcessStartInfo(lldLink)
        {
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("/dll");
        startInfo.ArgumentList.Add("/noentry");
        startInfo.ArgumentList.Add("/machine:x64");
        startInfo.ArgumentList.Add("/def:" + tempDef);
        startInfo.ArgumentList.Add("/out:" + tempDll);
        startInfo.ArgumentList.Add("/implib:" + outputLib);

        using var process = Process.Start(startInfo);
        if (process is null)
        {
            Console.Error.WriteLine("dlltool shim: failed to start lld-link");
            return 1;
        }
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            return process.ExitCode;
        }

        if (File.Exists(tempDll)) File.Delete(tempDll);
        if (File.Exists(tempDef)) File.Delete(tempDef);
        return 0;
    }

    private static string? FindOnPath(string fileName)
    {
        var paths = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        foreach (var dir in paths)
        {
            var candidate = Path.Combine(dir.Trim(), fileName);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
