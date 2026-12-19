// Adds the kit to OpenCode's settings folder and takes it out again.
// Rules: never overwrite a file the user made, and on removal touch only what is still exactly as the kit left it.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace ClaudeKit
{
    [Flags]
    internal enum Part { None = 0, Look = 1, Commands = 2, Rules = 4, English = 8, Safety = 16, FreeModel = 32, Skills = 64, Humanizer = 128, Obscura = 256, All = 511 }

    /// <summary>What was added, kept so that it can be removed.</summary>
    internal class State
    {
        public Dictionary<string, string> Files = new Dictionary<string, string>();   // path inside the settings folder, SHA-256
        public Dictionary<string, string> Values = new Dictionary<string, string>();  // setting, the JSON text the kit wrote
        public string OldModel;                                                       // JSON text, or null when there was none
        public bool MadeRules, MadeConfig, MadeMcp;
    }

    internal partial class Installer
    {
        public const string Product = "OpenCode as Claude";
        public const string Model = "opencode/deepseek-v4.1-flash-free";
        private const string RegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenCodeAsClaude";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        public readonly string Root, Config;
        public readonly List<string> Problems = new List<string>(), Notes = new List<string>();
        public Action<string> Log = delegate { };
        private readonly bool test;
        private State state;

        /// <param name="testDir">A folder to use instead of the user's own, or null.</param>
        public Installer(string testDir)
        {
            test = testDir != null;
            string home = testDir ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string xdg = test ? null : Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            Root = Path.Combine(home, "OpenCodeAsClaude");
            Config = Path.Combine(string.IsNullOrEmpty(xdg) ? Path.Combine(home, ".config") : xdg, "opencode");
        }

        private string StateFile { get { return Path.Combine(Root, "state.json"); } }
        private string RulesFile { get { return Path.Combine(Config, "AGENTS.md"); } }

        private string ConfigFile
        {
            get
            {
                string json = Path.Combine(Config, "opencode.json"), jsonc = json + "c";
                return !File.Exists(json) && File.Exists(jsonc) ? jsonc : json;
            }
        }

        public static string FindOpenCode()
        {
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\ai.opencode.desktop\OpenCode.exe");
            return File.Exists(exe) ? exe : null;
        }

        /// <summary>The default model already in the settings, or null.</summary>
        public string CurrentModel()
        {
            try { return File.Exists(ConfigFile) ? Jsonc.Get(File.ReadAllText(ConfigFile), "model") : null; }
            catch (Exception) { return null; }
        }

        public void Install(Part parts)
        {
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Config);
            state = Load();
            if ((parts & Part.Look) != 0) Try("Look", delegate { Copy("plugins/claude-style-theme/"); });
            if ((parts & Part.Skills) != 0) Try("Skills under /", delegate { Copy("plugins/skill-commands/"); });
            if ((parts & Part.Humanizer) != 0) Try("Humanizer skill", delegate { CopySkill("humanizer"); });
            if ((parts & Part.Commands) != 0) Try("Commands and agents", delegate { Copy("agents/"); Copy("commands/"); });
            if ((parts & Part.Rules) != 0) Try("Working rules", delegate { AddRules("rules"); });
            if ((parts & Part.English) != 0) Try("English replies", delegate { AddRules("english"); });
            if ((parts & (Part.Safety | Part.FreeModel)) != 0) Try("Settings", delegate { ChangeConfig(parts); });
            if ((parts & Part.Obscura) != 0) Try("Obscura", AddObscura);
            Try("Uninstall entry", Register);
            Save();
            Log(Problems.Count == 0 ? "Done." : "Finished with problems.");
        }

        public void Uninstall()
        {
            state = Load();
            foreach (var pair in state.Files.ToList())
                Try(pair.Key, delegate
                {
                    string file = Path.Combine(Config, pair.Key.Replace('/', '\\'));
                    if (File.Exists(file) && Hash(File.ReadAllBytes(file)) != pair.Value) { Note("Kept " + pair.Key + ", because it was changed after the setup."); }
                    else if (File.Exists(file)) { File.Delete(file); Log("Removed " + pair.Key); RemoveEmpty(Path.GetDirectoryName(file)); }
                    state.Files.Remove(pair.Key);
                });
            Try("Working rules", delegate { RemoveRules("rules"); RemoveRules("english"); RemoveRules("browsing"); });
            Try("Settings", RestoreConfig);
            Try("Obscura", RemoveObscuraFiles);
            Save();
            if (Problems.Count > 0) return;
            if (!test) Registry.CurrentUser.DeleteSubKeyTree(RegistryKey, false);
            File.Delete(StateFile);
            Log("Done.");
        }

        private void Try(string name, Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException || e is FormatException || e is System.Security.SecurityException)) Log(e.ToString());
                Problems.Add(name + ": " + e.Message);
                Log("Problem - " + name + ": " + e.Message);
            }
        }

        private void Note(string text) { Notes.Add(text); Log(text); }

        // Files

        // A skill is one unit, so it is not mixed with the files of a copy the user already has.
        private void CopySkill(string name)
        {
            string key = "skills/" + name + "/SKILL.md";
            if (Directory.Exists(Path.Combine(Config, "skills", name)) && !state.Files.ContainsKey(key)) { Note("Kept your own " + name + " skill."); return; }
            Copy("skills/" + name + "/");
        }

        private void Copy(string folder)
        {
            foreach (var item in Payload("opencode/" + folder))
            {
                string name = item.Key.Substring("opencode/".Length), file = Path.Combine(Config, name.Replace('/', '\\'));
                string hash = Hash(item.Value), ours;
                if (File.Exists(file))
                {
                    string now = Hash(File.ReadAllBytes(file));
                    bool made = state.Files.TryGetValue(name, out ours) && ours == now;
                    if (now == hash) { Log("Already there: " + name); continue; }
                    if (!made) { Note("Kept your own " + name + ". The kit's version was not added."); continue; }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file, item.Value);
                state.Files[name] = hash;
                Save();
                Log("Added " + name);
            }
        }

        private void RemoveEmpty(string dir)
        {
            while (dir.Length > Config.Length && Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
            {
                Directory.Delete(dir);
                dir = Path.GetDirectoryName(dir);
            }
        }

        // AGENTS.md: each part sits between two marker lines

        private static string Begin(string name) { return "<!-- opencode-as-claude:" + name + ":begin -->"; }
        private static string End(string name) { return "<!-- opencode-as-claude:" + name + ":end -->"; }

        private void AddRules(string name)
        {
            string block = Begin(name) + "\n" + Utf8.GetString(Payload("rules/" + name + ".md").Single().Value).Replace("\r\n", "\n").Trim() + "\n" + End(name) + "\n";
            bool exists = File.Exists(RulesFile);
            string text = exists ? File.ReadAllText(RulesFile) : "";
            int from, to;
            if (FindBlock(text, name, out from, out to)) text = text.Substring(0, from) + block + text.Substring(to);
            else
            {
                // In front of the user's own text, so that "## Memory" at its end stays last.
                if (!state.MadeRules) Backup(RulesFile);
                text = block + (text.Length > 0 ? "\n" + text : "");
            }
            File.WriteAllText(RulesFile, text, Utf8);
            if (!exists) state.MadeRules = true;
            Save();
            Log("Added " + name + " to AGENTS.md");
        }

        private void RemoveRules(string name)
        {
            if (!File.Exists(RulesFile)) return;
            string text = File.ReadAllText(RulesFile);
            int from, to;
            if (!FindBlock(text, name, out from, out to)) return;
            if (to < text.Length && text[to] == '\n') to++;
            text = text.Remove(from, to - from);
            if (text.Trim() == "" && state.MadeRules) File.Delete(RulesFile);
            else File.WriteAllText(RulesFile, text, Utf8);
            Log("Removed " + name + " from AGENTS.md");
        }

        private static bool FindBlock(string text, string name, out int from, out int to)
        {
            to = -1;
            from = text.IndexOf(Begin(name), StringComparison.Ordinal);
            if (from < 0) return false;
            int end = text.IndexOf(End(name), from, StringComparison.Ordinal);
            if (end < 0) throw new FormatException("the end marker of \"" + name + "\" is missing in AGENTS.md");
            to = end + End(name).Length;
            if (to < text.Length && text[to] == '\r') to++;
            if (to < text.Length && text[to] == '\n') to++;
            return true;
        }

        // opencode.json

        private void ChangeConfig(Part parts)
        {
            bool exists = File.Exists(ConfigFile);
            string before = exists ? File.ReadAllText(ConfigFile) : "{}\n", text = before;
            if ((parts & Part.Safety) != 0)
            {
                if (Jsonc.Get(text, "agent") != null) Note("Safety questions were not added, because your settings use the older OpenCode 1 format.");
                else
                {
                    string rules = Permissions();
                    foreach (string agent in new[] { "build", "general" })
                    {
                        string key = "agents." + agent + ".permissions", now = Jsonc.Get(text, "agents", agent, "permissions");
                        if (now == rules) continue;
                        if (now != null) { Note("Kept your own permissions for the \"" + agent + "\" agent."); continue; }
                        text = Jsonc.Set(text, rules, "agents", agent, "permissions");
                        state.Values[key] = rules;
                        Log("Added safety questions for the \"" + agent + "\" agent");
                    }
                }
            }
            if ((parts & Part.FreeModel) != 0)
            {
                string now = Jsonc.Get(text, "model"), wanted = Jsonc.Quote(Model);
                if (now != wanted)
                {
                    if (!state.Values.ContainsKey("model")) state.OldModel = now;
                    text = Jsonc.Set(text, wanted, "model");
                    state.Values["model"] = wanted;
                    Log("Default model: " + Model);
                }
            }
            if (text == before) return;
            if (!state.MadeConfig) Backup(ConfigFile);
            File.WriteAllText(ConfigFile, text, Utf8);
            if (!exists) state.MadeConfig = true;
            Save();
        }

        private void RestoreConfig()
        {
            if (!File.Exists(ConfigFile)) { state.Values.Clear(); return; }
            string before = File.ReadAllText(ConfigFile), text = before, wrote;
            foreach (string agent in new[] { "build", "general" })
            {
                if (!state.Values.TryGetValue("agents." + agent + ".permissions", out wrote)) continue;
                if (Jsonc.Get(text, "agents", agent, "permissions") != wrote) { Note("Kept the permissions of the \"" + agent + "\" agent, because they were changed."); continue; }
                text = Jsonc.Remove(text, "agents", agent, "permissions");
                if (IsEmpty(Jsonc.Get(text, "agents", agent))) text = Jsonc.Remove(text, "agents", agent);
                if (IsEmpty(Jsonc.Get(text, "agents"))) text = Jsonc.Remove(text, "agents");
            }
            if (state.Values.TryGetValue("mcp.servers.obscura", out wrote))
            {
                if (Jsonc.Get(text, "mcp", "servers", "obscura") != wrote) Note("Kept the Obscura entry in your settings, because it was changed.");
                else text = Jsonc.Remove(text, "mcp", "servers", "obscura");
                if (state.MadeMcp && IsEmpty(Jsonc.Get(text, "mcp", "servers"))) text = Jsonc.Remove(text, "mcp", "servers");
                if (state.MadeMcp && IsEmpty(Jsonc.Get(text, "mcp"))) text = Jsonc.Remove(text, "mcp");
            }
            if (state.Values.TryGetValue("model", out wrote) && Jsonc.Get(text, "model") == wrote)
                text = state.OldModel == null ? Jsonc.Remove(text, "model") : Jsonc.Set(text, state.OldModel, "model");
            if (state.MadeConfig && IsEmpty(text.Trim())) File.Delete(ConfigFile);
            else if (text != before) File.WriteAllText(ConfigFile, text, Utf8);
            state.Values.Clear();
            Log("Settings restored");
        }

        private static bool IsEmpty(string json) { return json != null && json.StartsWith("{") && json.Substring(1).Trim() == "}"; }

        private static string Permissions()
        {
            var ask = new[] { "rm *", "del *", "*Remove-Item*", "git reset --hard*", "git clean*", "git push*" };
            return "[\n" + string.Join(",\n", ask.Select(a => "        { \"action\": \"shell\", \"resource\": " + Jsonc.Quote(a) + ", \"effect\": \"ask\" }")) + "\n      ]";
        }

        /// <summary>Copies a file once, before its first change.</summary>
        private static void Backup(string file)
        {
            string copy = file + ".before-opencode-as-claude";
            if (File.Exists(file) && !File.Exists(copy)) File.Copy(file, copy);
        }

        // Payload, state and the entry in Windows Settings

        private static List<KeyValuePair<string, byte[]>> Payload(string prefix)
        {
            var list = new List<KeyValuePair<string, byte[]>>();
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (!name.StartsWith(prefix, StringComparison.Ordinal) || name.EndsWith("/")) continue;
                    using (Stream from = entry.Open())
                    using (var to = new MemoryStream()) { from.CopyTo(to); list.Add(new KeyValuePair<string, byte[]>(name, to.ToArray())); }
                }
            if (list.Count == 0) throw new IOException("a part is missing in this setup: " + prefix);
            return list;
        }

        private static string Hash(byte[] data)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        private State Load()
        {
            return File.Exists(StateFile) ? new JavaScriptSerializer().Deserialize<State>(File.ReadAllText(StateFile)) : new State();
        }

        private void Save()
        {
            if (Directory.Exists(Root)) File.WriteAllText(StateFile, new JavaScriptSerializer().Serialize(state), Utf8);
        }

        private void Register()
        {
            if (test) return;
            string exe = Path.Combine(Root, "Setup.exe"), self = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(exe, self, StringComparison.OrdinalIgnoreCase)) File.Copy(self, exe, true);
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryKey))
            {
                key.SetValue("DisplayName", Product + " (unofficial)");
                key.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
                key.SetValue("Publisher", Product + " contributors");
                key.SetValue("InstallLocation", Root);
                key.SetValue("UninstallString", "\"" + exe + "\" /uninstall");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }
    }
}
