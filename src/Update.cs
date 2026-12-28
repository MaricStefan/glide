// Is there a newer Glide? Asks GitHub about once a day. Downloads and replaces only when told to.
using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Glide
{
    public class Release { public string Tag, Digest; public Version Version; public string Name { get { return Tag.TrimStart('v'); } } }

    public static class Updates
    {
        public static string Api = "https://api.github.com/repos/MaricStefan/glide/releases/latest", Files = "https://github.com/MaricStefan/glide/releases/download/";
        const long Most = 50 * 1024 * 1024;
        static bool busy;
        static string Store { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glide", "update.txt"); } }
        static Version Mine { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

        /// <summary>What GitHub says about the latest release, or null if there is no Glide.exe in it.</summary>
        public static Release Read(string json)
        {
            Match tag = Regex.Match(json ?? "", "\"tag_name\"\\s*:\\s*\"([^\"]{1,30})\"");
            Match file = Regex.Match(json ?? "", "\"name\"\\s*:\\s*\"Glide\\.exe\"");
            if (!tag.Success || !file.Success) return null;
            Match sum = new Regex("\"digest\"\\s*:\\s*\"sha256:([0-9a-fA-F]{64})\"").Match(json, file.Index);
            return Make(tag.Groups[1].Value, sum.Success ? sum.Groups[1].Value : "");
        }
        static Release Make(string tag, string digest)
        {
            Version v;
            if (!Regex.IsMatch(tag, @"^v?\d{1,5}(\.\d{1,5}){1,3}$") || !Version.TryParse(tag.TrimStart('v'), out v)) return null;
            return new Release { Tag = tag, Version = v, Digest = digest };
        }
        public static bool Newer(Release r, Version than) { return r != null && r.Version > than; }

        /// <summary>Calls back, perhaps from another thread, if there is something newer than this.</summary>
        public static void Look(Action<Release> found)
        {
            if (busy) return;
            try
            {
                string[] kept = File.Exists(Store) ? File.ReadAllLines(Store) : new string[0];
                DateTime asked;
                if (kept.Length == 3 && DateTime.TryParse(kept[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out asked) && asked <= DateTime.UtcNow && DateTime.UtcNow - asked < TimeSpan.FromHours(24))
                {
                    Release r = Make(kept[1], kept[2]);
                    if (Newer(r, Mine)) found(r);
                    return;
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            busy = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string json;
                    using (var a = Ask(Api)) using (var s = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) json = s.ReadToEnd();
                    Release r = Read(json);
                    Directory.CreateDirectory(Path.GetDirectoryName(Store));
                    File.WriteAllLines(Store, new[] { DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), r == null ? "" : r.Tag, r == null ? "" : r.Digest });
                    if (Newer(r, Mine)) found(r);
                }
                catch (Exception) { }      // offline, or GitHub is: there is always another day
                busy = false;
            });
        }
        static WebResponse Ask(string url)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var q = (HttpWebRequest)WebRequest.Create(url);
            q.Timeout = q.ReadWriteTimeout = 20000; q.UserAgent = "Glide";
            return q.GetResponse();
        }

        /// <summary>Downloads, checks, and puts the new program where this one is. Calls back with null, or with what went wrong.</summary>
        public static void Install(Release r, string exe, Action<string> done)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string fresh = exe + ".new", old = exe + ".old", wrong = null;
                try
                {
                    using (var a = Ask(Files + r.Tag + "/Glide.exe")) using (var from = a.GetResponseStream()) using (var to = File.Create(fresh))
                    {
                        var part = new byte[65536]; int n; long all = 0;
                        while ((n = from.Read(part, 0, part.Length)) > 0) { all += n; if (all > Most) throw new InvalidDataException(); to.Write(part, 0, n); }
                    }
                    if (!Good(fresh, r)) throw new InvalidDataException();
                    // A running program can be renamed, though not overwritten.
                    File.Delete(old);
                    File.Move(exe, old);
                    try { File.Move(fresh, exe); } catch (Exception) { File.Move(old, exe); throw; }
                }
                catch (InvalidDataException) { wrong = "The download was damaged"; }
                catch (WebException) { wrong = "No connection to GitHub"; }
                catch (UnauthorizedAccessException) { wrong = "Not allowed to change this folder"; }
                catch (Exception) { wrong = "The update did not work"; }
                try { File.Delete(fresh); } catch (Exception) { }
                done(wrong);
            });
        }
        /// <summary>The file GitHub has, and really a Glide newer than this one.</summary>
        static bool Good(string file, Release r)
        {
            if (r.Digest.Length > 0)
                using (var h = SHA256.Create()) using (var s = File.OpenRead(file))
                    if (!BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").Equals(r.Digest, StringComparison.OrdinalIgnoreCase)) return false;
            try { AssemblyName a = AssemblyName.GetAssemblyName(file); return a.Name == "Glide" && a.Version > Mine; }
            catch (BadImageFormatException) { return false; }
        }
        /// <summary>What an update left behind.</summary>
        public static void Tidy(string exe) { try { File.Delete(exe + ".old"); } catch (Exception) { } }
    }
}
