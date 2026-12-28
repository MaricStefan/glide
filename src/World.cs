// Things from outside mathematics: exchange rates and the calendar. No UI code in here.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Glide
{
    /// <summary>Rates by exchangerate-api.com, once a day at most. Asked for only when currencies are opened; nothing about the person is sent.</summary>
    public static class Rates
    {
        const string Url = "https://open.er-api.com/v6/latest/EUR";
        public static DateTime? Day;         // when these rates were made
        public static bool Busy, Failed;
        static DateTime tried = DateTime.MinValue;
        static string Store { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glide", "rates.json"); } }

        /// <summary>Takes over what the service answered. False, and nothing changed, if that is not a list of rates.</summary>
        public static bool Apply(string json, Family money)
        {
            if (json == null || !Regex.IsMatch(json, "\"result\"\\s*:\\s*\"success\"")) return false;
            var found = new Dictionary<string, decimal>();
            foreach (Match m in Regex.Matches(json, "\"([A-Z]{3})\"\\s*:\\s*([0-9.]+(?:[eE][+-]?[0-9]+)?)"))
            {
                decimal v;
                if (decimal.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0) found[m.Groups[1].Value] = v;
            }
            Match t = Regex.Match(json, "\"time_last_update_unix\"\\s*:\\s*([0-9]{1,11})\\b");
            if (!t.Success || !found.ContainsKey("EUR") || !found.ContainsKey("USD")) return false;
            foreach (Unit u in money.Units) { decimal v; u.Factor = found.TryGetValue(u.Sign, out v) ? 1 / v : 0; }
            Day = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(double.Parse(t.Groups[1].Value, CultureInfo.InvariantCulture)).ToLocalTime();
            return true;
        }

        /// <summary>The kept rates at once, and new ones when those are over a day old. Calls back from another thread.</summary>
        public static void Load(Family money, Action<string> arrived)
        {
            if (Day == null)
                try { if (File.Exists(Store)) Apply(File.ReadAllText(Store), money); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (Busy || (Day != null && DateTime.Now - Day.Value < TimeSpan.FromHours(25)) || DateTime.Now - tried < TimeSpan.FromMinutes(1)) return;
            Busy = true; tried = DateTime.Now;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string json = null;
                try
                {
                    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                    var q = (HttpWebRequest)WebRequest.Create(Url);
                    q.Timeout = q.ReadWriteTimeout = 10000; q.UserAgent = "Glide";
                    using (var a = q.GetResponse()) using (var r = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) json = r.ReadToEnd();
                }
                catch (Exception) { json = null; }      // offline, or the service is: the old rates stay
                arrived(json);
            });
        }
        /// <summary>To be called where the UI lives.</summary>
        public static void Arrived(string json, Family money)
        {
            Busy = false; Failed = !Apply(json, money);
            if (Failed) return;
            try { Directory.CreateDirectory(Path.GetDirectoryName(Store)); File.WriteAllText(Store, json); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public static class Days
    {
        /// <summary>"1 year, 2 months, 1 week, 3 days", whichever way round the two are.</summary>
        public static string Between(DateTime a, DateTime b)
        {
            if (a > b) { DateTime t = a; a = b; b = t; }
            int months = (b.Year - a.Year) * 12 + b.Month - a.Month;
            if (a.AddMonths(months) > b) months--;
            int days = (b - a.AddMonths(months)).Days;
            var parts = new List<string>();
            Action<int, string> put = (n, s) => { if (n > 0) parts.Add(n + " " + s + (n == 1 ? "" : "s")); };
            put(months / 12, "year"); put(months % 12, "month"); put(days / 7, "week"); put(days % 7, "day");
            return parts.Count == 0 ? "Same day" : string.Join(", ", parts.ToArray());
        }
        public static DateTime? Add(DateTime a, double days)
        {
            try { return a.AddDays(Math.Truncate(days)); } catch (ArgumentException) { return null; }
        }
    }
}
