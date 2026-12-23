using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

class ExtractPackages
{
    static int Main()
    {
        const string expected = "6C3E0D6D8344C63EADFD58C58EDF523D8A760E06AEBA4C4030CC17E102431226";
        var path = Path.GetFullPath("DownloadVideo-Setup-x64.exe");
        using (var file = File.OpenRead(path))
        using (var hash = SHA256.Create())
        {
            if (BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "") != expected)
            {
                Console.Error.WriteLine("Expected the original Windows x64 installer for release v1.2");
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
