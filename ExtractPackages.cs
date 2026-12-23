using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

class ExtractPackages
{
    static int Main()
    {
        const string expected = "8CD0C55F538399BFC1CDA097F65F276CA62B24BAE98BE078C05F94288AD581E3";
        var path = Path.GetFullPath(File.Exists("DVM-1.3.1-Setup-x64.exe") ? "DVM-1.3.1-Setup-x64.exe" : "DownloadVideo-Setup-x64.exe");
        using (var file = File.OpenRead(path))
        using (var hash = SHA256.Create())
        {
            if (BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "") != expected)
            {
                Console.Error.WriteLine("Expected the original Windows x64 installer for release v1.3.1");
                return 1;
            }
            var assembly = Assembly.LoadFile(path);
            Directory.CreateDirectory("packages");
            Save(assembly, "yt", "yt-dlp.exe");
            Save(assembly, "ff", "ffmpeg-master-latest-win64-gpl.zip");
            Save(assembly, "deno", "deno-x86_64-pc-windows-msvc.zip");
        }
        return 0;
    }

    static void Save(Assembly assembly, string resource, string name)
    {
        var path = Path.Combine("packages", name);
        if (File.Exists(path)) return;
        using (var stream = assembly.GetManifestResourceStream(resource))
        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            stream.CopyTo(output);
    }
}
