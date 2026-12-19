// Adds Obscura, an open-source browser for AI tools, and the rule that OpenCode tries it before Chrome.
// Obscura is not part of this kit. One known version is downloaded from its makers and checked before it is unpacked.
using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace ClaudeKit
{
    internal partial class Installer
    {
        public const string ObscuraVersion = "0.2.9";
        private const string ObscuraUrl = "https://github.com/h4ckf0r0day/obscura/releases/download/v0.2.9/obscura-x86_64-windows.zip";
        private const string ObscuraHash = "3f0b770e5eee4aa2f3de8c0fff871cab47f5ec3c315312f7659b420acc9554e9";
        private const long ObscuraMaxSize = 400L * 1024 * 1024; // of all unpacked files; the real size is about 154 MB

        /// <summary>Percent of the download.</summary>
        public Action<int> Progress = delegate { };
        public volatile bool Stop;
        /// <summary>A copy of the download to use instead of the internet, or null. Used by test.ps1.</summary>
        public string ObscuraZip;

        private string ObscuraDir { get { return Path.Combine(Root, "obscura"); } }

        private void AddObscura()
        {
            if (!Environment.Is64BitOperatingSystem) { Note("Obscura was not added, because it needs 64-bit Windows."); return; }
            string exe = Path.Combine(ObscuraDir, "obscura.exe"), marker = Path.Combine(ObscuraDir, "version.txt");
            string config = File.Exists(ConfigFile) ? File.ReadAllText(ConfigFile) : "{}\n";
            string mcp = Jsonc.Get(config, "mcp"), servers = Jsonc.Get(config, "mcp", "servers"), now = Jsonc.Get(config, "mcp", "servers", "obscura");
            string wanted = "{\n        \"type\": \"local\",\n        \"command\": [" + Jsonc.Quote(exe) + ", \"mcp\", \"--slim\"]\n      }";
            if (now != null && now != wanted) { Note("Kept your own Obscura settings."); return; }
            if (mcp != null && servers == null && !IsEmpty(mcp)) { Note("Obscura was not added, because your settings use the older OpenCode 1 format."); return; }

            if (File.Exists(exe) && File.Exists(marker) && File.ReadAllText(marker) == ObscuraVersion) Log("Already there: Obscura " + ObscuraVersion);
            else Unpack(ObscuraZip ?? Download());

            if (now == null)
            {
                if (File.Exists(ConfigFile)) { if (!state.MadeConfig) Backup(ConfigFile); }
                else state.MadeConfig = true;
                if (mcp == null) state.MadeMcp = true;
                File.WriteAllText(ConfigFile, Jsonc.Set(config, wanted, "mcp", "servers", "obscura"), Utf8);
                state.Values["mcp.servers.obscura"] = wanted;
                Save();
                Log("Connected Obscura to OpenCode");
            }
            AddRules("browsing");
        }

        private string Download()
        {
            string file = Path.Combine(Root, "obscura.zip.part");
            Log("Downloading Obscura " + ObscuraVersion + " from github.com");
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(ObscuraUrl);
            request.UserAgent = "setup";
            request.Timeout = request.ReadWriteTimeout = 60000;
            try
            {
                using (WebResponse response = request.GetResponse())
                using (Stream from = response.GetResponseStream())
                using (FileStream to = File.Create(file))
                {
                    var buffer = new byte[81920];
                    long done = 0, total = response.ContentLength;
                    int read, shown = -1;
                    while ((read = from.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (Stop) throw new IOException("the download was stopped");
                        to.Write(buffer, 0, read);
                        done += read;
                        int percent = total > 0 ? (int)(done * 100 / total) : 0;
                        if (percent != shown) Progress(shown = percent);
                    }
                }
            }
            catch (WebException e) { TryDelete(file); throw new IOException("the download did not work (" + e.Message + ")"); }
            catch (IOException) { TryDelete(file); throw; }
            return file;
        }

        private void Unpack(string zip)
        {
            string temp = ObscuraDir + ".new";
            try
            {
                using (FileStream s = File.OpenRead(zip))
                {
                    using (SHA256 sha = SHA256.Create())
                        if (BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant() != ObscuraHash)
                            throw new IOException("the downloaded file is not the expected one, so it was not installed");
                    s.Position = 0;
                    if (Directory.Exists(temp)) Directory.Delete(temp, true);
                    Directory.CreateDirectory(temp);
                    long size = 0;
                    using (var archive = new ZipArchive(s, ZipArchiveMode.Read))
                        foreach (ZipArchiveEntry entry in archive.Entries)
                        {
                            if (entry.Name == "") continue;
                            if ((size += entry.Length) > ObscuraMaxSize) throw new IOException("the download is larger than expected");
                            // Only the file name is used, so nothing can land outside this folder.
                            using (Stream from = entry.Open())
                            using (FileStream to = File.Create(Path.Combine(temp, Path.GetFileName(entry.Name)))) from.CopyTo(to);
                        }
                }
                if (!File.Exists(Path.Combine(temp, "obscura.exe"))) throw new IOException("obscura.exe is missing in the download");
                File.WriteAllText(Path.Combine(temp, "version.txt"), ObscuraVersion);
                RemoveObscuraFiles();
                Directory.Move(temp, ObscuraDir);
                Log("Added Obscura " + ObscuraVersion);
            }
            finally
            {
                if (zip != ObscuraZip) TryDelete(zip);
                try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        private void RemoveObscuraFiles()
        {
            for (int i = 0; Directory.Exists(ObscuraDir); i++)
                try { Directory.Delete(ObscuraDir, true); }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                    // OpenCode needs a moment to let go of a tool that was taken out of its settings.
                    if (i == 8) throw new IOException("Obscura is in use. Close OpenCode fully and try again.");
                    Thread.Sleep(500);
                }
        }

        private static void TryDelete(string file)
        {
            try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
