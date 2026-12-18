using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace CodexDock {
    internal sealed class QuotaRateSample {
        internal long TimestampUnix;
        internal double PrimaryUsed;
        internal long PrimaryResetAt;
        internal double SecondaryUsed;
        internal long SecondaryResetAt;
    }

    internal sealed class QuotaBurnAnalysis {
        internal double PrimaryPerHour;
        internal bool PrimaryHasRate;
        internal string PrimarySummary;
        internal bool PrimaryFast;

        internal double SecondaryPerDay;
        internal bool SecondaryHasRate;
        internal string SecondarySummary;
        internal bool SecondaryFast;
    }

    internal sealed class DailyTokenStats {
        internal string Date;
        internal long TotalTokens;
        internal long OutputTokens;
        internal long NonCachedTokens;
        internal int Turns;
        internal int Level;
    }

    internal sealed class HeatmapSummary {
        internal List<DailyTokenStats> Days = new List<DailyTokenStats>();
        internal long TodayTokens;
        internal long WeekTokens;
        internal long MonthTokens;
        internal int ActiveDays;
        internal long MaxDayTokens;
    }

    internal static class QuotaBurnAnalyzer {
        internal static QuotaBurnAnalysis Analyze(AccountQuota quota, IList<QuotaRateSample> samples) {
            var res = new QuotaBurnAnalysis {
                PrimarySummary = L10n.T("gantt_nodata"),
                SecondarySummary = L10n.T("gantt_nodata")
            };
            if (quota == null) return res;

            var nowUnix = ToUnix(DateTime.UtcNow);
            var p = quota.PrimaryWindow;
            if (p != null) {
                if (p.RemainingPercent <= 0 || quota.LimitReached) {
                    res.PrimarySummary = L10n.F("gantt_wait", p.FormatShortCountdown());
                    res.PrimaryFast = true;
                } else {
                    double ratePerHour = 0;
                    var gotSampleRate = false;
                    if (samples != null && samples.Count >= 2 && p.ResetAtUnix > 0) {
                        var valid = samples.Where(s => s.PrimaryResetAt == p.ResetAtUnix).OrderBy(s => s.TimestampUnix).ToList();
                        if (valid.Count >= 2) {
                            var first = valid.FirstOrDefault(s => nowUnix - s.TimestampUnix <= 3600) ?? valid[0];
                            var last = valid[valid.Count - 1];
                            var dtHours = (last.TimestampUnix - first.TimestampUnix) / 3600.0;
                            var dUsed = last.PrimaryUsed - first.PrimaryUsed;
                            if (dtHours >= 0.04 && dUsed > 0.2) {
                                ratePerHour = dUsed / dtHours;
                                gotSampleRate = true;
                            }
                        }
                    }

                    if (!gotSampleRate && p.UsedPercent > 0 && p.ResetAtUnix > nowUnix) {
                        var totalMins = p.WindowMinutes > 0 ? p.WindowMinutes : 300;
                        var remainingMins = (p.ResetAtUnix - nowUnix) / 60.0;
                        var elapsedMins = totalMins - remainingMins;
                        if (elapsedMins >= 3.0) {
                            ratePerHour = p.UsedPercent / (elapsedMins / 60.0);
                        }
                    }

                    var hoursToReset = p.ResetAtUnix > nowUnix ? (p.ResetAtUnix - nowUnix) / 3600.0 : 0.0;
                    if (p.ResetAtUnix > 0 && hoursToReset <= 0) {
                        res.PrimarySummary = L10n.T("reset_soon");
                    } else if (ratePerHour >= 0.05) {
                        res.PrimaryHasRate = true;
                        res.PrimaryPerHour = ratePerHour;
                        res.PrimaryFast = ratePerHour > 24.0;
                        var hoursLeft = p.RemainingPercent / ratePerHour;
                        var effReset = p.ResetAtUnix > nowUnix ? hoursToReset : 5.0;
                        var rateStr = ratePerHour.ToString("0.#", CultureInfo.InvariantCulture) + "%/h";
                        if (hoursLeft < effReset) {
                            res.PrimarySummary = L10n.F("gantt_exhaust", rateStr, FormatDurationHours(hoursLeft));
                        } else {
                            res.PrimarySummary = L10n.F("gantt_ok", rateStr);
                        }
                    } else {
                        res.PrimarySummary = L10n.F("gantt_ok", "0%/h");
                    }
                }
            }

            var sWin = quota.SecondaryWindow;
            if (sWin != null) {
                if (sWin.RemainingPercent <= 0) {
                    res.SecondarySummary = L10n.F("gantt_wait", sWin.FormatShortCountdown());
                    res.SecondaryFast = true;
                } else {
                    double ratePerDay = 0;
                    var gotSampleRate = false;
                    if (samples != null && samples.Count >= 2 && sWin.ResetAtUnix > 0) {
                        var valid = samples.Where(s => s.SecondaryResetAt == sWin.ResetAtUnix).OrderBy(s => s.TimestampUnix).ToList();
                        if (valid.Count >= 2) {
                            var first = valid[0];
                            var last = valid[valid.Count - 1];
                            var dtDays = (last.TimestampUnix - first.TimestampUnix) / 86400.0;
                            var dUsed = last.SecondaryUsed - first.SecondaryUsed;
                            if (dtDays >= 0.02 && dUsed > 0.3) {
                                ratePerDay = dUsed / dtDays;
                                gotSampleRate = true;
                            }
                        }
                    }

                    if (!gotSampleRate && sWin.UsedPercent > 0 && sWin.ResetAtUnix > nowUnix) {
                        var totalMins = sWin.WindowMinutes > 0 ? sWin.WindowMinutes : 10080;
                        var remainingMins = (sWin.ResetAtUnix - nowUnix) / 60.0;
                        var elapsedDays = (totalMins - remainingMins) / 1440.0;
                        if (elapsedDays >= 0.02) {
                            ratePerDay = sWin.UsedPercent / elapsedDays;
                        }
                    }

                    var daysToReset = sWin.ResetAtUnix > nowUnix ? (sWin.ResetAtUnix - nowUnix) / 86400.0 : 0.0;
                    if (sWin.ResetAtUnix > 0 && daysToReset <= 0) {
                        res.SecondarySummary = L10n.T("reset_soon");
                    } else if (ratePerDay >= 0.05) {
                        res.SecondaryHasRate = true;
                        res.SecondaryPerDay = ratePerDay;
                        res.SecondaryFast = ratePerDay > 18.0;
                        var daysLeft = sWin.RemainingPercent / ratePerDay;
                        var effReset = sWin.ResetAtUnix > nowUnix ? daysToReset : 7.0;
                        var rateStr = ratePerDay.ToString("0.#", CultureInfo.InvariantCulture) + "%/d";
                        if (daysLeft < effReset) {
                            res.SecondarySummary = L10n.F("gantt_exhaust", rateStr, FormatDurationDays(daysLeft));
                        } else {
                            res.SecondarySummary = L10n.F("gantt_ok", rateStr);
                        }
                    } else {
                        res.SecondarySummary = L10n.F("gantt_ok", "0%/d");
                    }
                }
            }

            return res;
        }

        private static string FormatDurationHours(double hours) {
            if (hours >= 24.0) {
                var d = (int)Math.Floor(hours / 24.0);
                var remH = (int)Math.Floor(hours % 24.0);
                return d.ToString(CultureInfo.InvariantCulture) + "d " + remH.ToString(CultureInfo.InvariantCulture) + "h";
            }
            if (hours >= 1.0) {
                var h = (int)Math.Floor(hours);
                var m = (int)Math.Floor((hours * 60.0) % 60.0);
                return h.ToString(CultureInfo.InvariantCulture) + "h " + m.ToString(CultureInfo.InvariantCulture) + "m";
            }
            return Math.Max(1, (int)Math.Ceiling(hours * 60.0)).ToString(CultureInfo.InvariantCulture) + "m";
        }

        private static string FormatDurationDays(double days) {
            return FormatDurationHours(days * 24.0);
        }

        internal static long ToUnix(DateTime utc) {
            return (long)(utc.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }
    }

    internal sealed class TelemetryStore {
        private sealed class CachedFileRecord {
            internal long Length;
            internal long LastWriteTicks;
            internal Dictionary<string, DailyTokenStats> Buckets = new Dictionary<string, DailyTokenStats>();
        }

        private readonly string codexHome;
        private readonly string cachePath;
        private readonly object gate = new object();
        private readonly object scanLock = new object();
        private Dictionary<string, CachedFileRecord> fileCache = new Dictionary<string, CachedFileRecord>(StringComparer.OrdinalIgnoreCase);
        private bool cacheLoaded;

        internal TelemetryStore(string codexHome, string appDataRoot) {
            this.codexHome = codexHome;
            this.cachePath = Path.Combine(appDataRoot, "telemetry_cache.json");
        }

        internal void ScanIncremental() {
            if (!Monitor.TryEnter(scanLock)) return;
            try {
                ScanIncrementalCore();
            } finally {
                Monitor.Exit(scanLock);
            }
        }

        private void ScanIncrementalCore() {
            EnsureCacheLoaded();
            var files = new List<string>();
            CollectJsonl(Path.Combine(codexHome, "sessions"), files);
            CollectJsonl(Path.Combine(codexHome, "archived_sessions"), files);

            var currentSet = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase);
            var dirty = false;

            lock (gate) {
                var staleKeys = fileCache.Keys.Where(k => !currentSet.Contains(k)).ToList();
                foreach (var k in staleKeys) { fileCache.Remove(k); dirty = true; }
            }

            foreach (var file in files) {
                try {
                    var info = new FileInfo(file);
                    var len = info.Length;
                    var ticks = info.LastWriteTimeUtc.Ticks;

                    CachedFileRecord existing;
                    lock (gate) { fileCache.TryGetValue(file, out existing); }
                    if (existing != null && existing.Length == len && existing.LastWriteTicks == ticks)
                        continue;

                    var parsed = ParseSessionFile(file);
                    var rec = new CachedFileRecord {
                        Length = len,
                        LastWriteTicks = ticks,
                        Buckets = parsed
                    };
                    lock (gate) { fileCache[file] = rec; }
                    dirty = true;
                } catch {
                    // File might be locked mid-write by Codex; skip gracefully this cycle.
                }
            }

            if (dirty) SaveCache();
        }

        internal HeatmapSummary BuildHeatmap(string accountKeyFilter, Dictionary<string, long> accountWeeklyResets, int totalDays) {
            EnsureCacheLoaded();
            var anchorMap = new List<KeyValuePair<string, long>>();
            if (accountWeeklyResets != null) {
                foreach (var kv in accountWeeklyResets) {
                    if (kv.Value > 0)
                        anchorMap.Add(new KeyValuePair<string, long>(kv.Key, kv.Value % 604800));
                }
            }

            var byDate = new Dictionary<string, DailyTokenStats>();
            lock (gate) {
                foreach (var rec in fileCache.Values) {
                    foreach (var kv in rec.Buckets) {
                        // key format: "<resetMod>|<yyyy-MM-dd>"
                        var sep = kv.Key.IndexOf('|');
                        if (sep <= 0) continue;
                        var modStr = kv.Key.Substring(0, sep);
                        var dateStr = kv.Key.Substring(sep + 1);
                        if (!String.IsNullOrEmpty(accountKeyFilter)) {
                            long resetMod;
                            if (!Int64.TryParse(modStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out resetMod) || resetMod <= 0)
                                continue;
                            var matched = MatchAccountKey(resetMod, anchorMap);
                            if (matched != accountKeyFilter) continue;
                        }

                        DailyTokenStats agg;
                        if (!byDate.TryGetValue(dateStr, out agg)) {
                            agg = new DailyTokenStats { Date = dateStr };
                            byDate[dateStr] = agg;
                        }
                        agg.TotalTokens += kv.Value.TotalTokens;
                        agg.OutputTokens += kv.Value.OutputTokens;
                        agg.NonCachedTokens += kv.Value.NonCachedTokens;
                        agg.Turns += kv.Value.Turns;
                    }
                }
            }

            var today = DateTime.Now.Date;
            var startDate = today.AddDays(-(totalDays - 1));
            var summary = new HeatmapSummary();

            var nonZeroValues = new List<long>();
            for (var d = startDate; d <= today; d = d.AddDays(1)) {
                var key = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                DailyTokenStats st;
                if (!byDate.TryGetValue(key, out st)) {
                    st = new DailyTokenStats { Date = key };
                } else {
                    st = new DailyTokenStats {
                        Date = key,
                        TotalTokens = st.TotalTokens,
                        OutputTokens = st.OutputTokens,
                        NonCachedTokens = st.NonCachedTokens,
                        Turns = st.Turns
                    };
                }
                summary.Days.Add(st);
                if (st.TotalTokens > 0) {
                    nonZeroValues.Add(st.TotalTokens);
                    summary.ActiveDays++;
                    if (st.TotalTokens > summary.MaxDayTokens) summary.MaxDayTokens = st.TotalTokens;
                }
                if (d == today) summary.TodayTokens = st.TotalTokens;
                if ((today - d).TotalDays < 7) summary.WeekTokens += st.TotalTokens;
                if ((today - d).TotalDays < 30) summary.MonthTokens += st.TotalTokens;
            }

            // Compute quantile levels 1..4 on log/sorted values
            if (nonZeroValues.Count > 0) {
                nonZeroValues.Sort();
                var q1 = nonZeroValues[(int)Math.Floor((nonZeroValues.Count - 1) * 0.25)];
                var q2 = nonZeroValues[(int)Math.Floor((nonZeroValues.Count - 1) * 0.50)];
                var q3 = nonZeroValues[(int)Math.Floor((nonZeroValues.Count - 1) * 0.75)];
                foreach (var st in summary.Days) {
                    if (st.TotalTokens <= 0) st.Level = 0;
                    else if (st.TotalTokens <= q1 && q1 < q2) st.Level = 1;
                    else if (st.TotalTokens <= q2 && q2 < q3) st.Level = 2;
                    else if (st.TotalTokens <= q3) st.Level = 3;
                    else st.Level = 4;
                    if (st.TotalTokens > 0 && st.Level == 0) st.Level = 1;
                }
            }

            return summary;
        }

        private static string MatchAccountKey(long resetMod, List<KeyValuePair<string, long>> anchors) {
            string bestKey = null;
            long bestDiff = long.MaxValue;
            foreach (var kv in anchors) {
                var diff = Math.Abs(kv.Value - resetMod);
                if (diff > 302400) diff = 604800 - diff;
                if (diff <= 300 && diff < bestDiff) {
                    bestDiff = diff;
                    bestKey = kv.Key;
                }
            }
            return bestKey;
        }

        private static void CollectJsonl(string dir, List<string> target) {
            if (!Directory.Exists(dir)) return;
            try {
                foreach (var f in Directory.EnumerateFiles(dir, "*.jsonl", SearchOption.AllDirectories))
                    target.Add(f);
            } catch {}
        }

        private static Dictionary<string, DailyTokenStats> ParseSessionFile(string path) {
            var buckets = new Dictionary<string, DailyTokenStats>();
            long prevTotal = -1;
            long prevOutput = -1;
            long prevNonCached = -1;

            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var sr = new StreamReader(fs, Encoding.UTF8)) {
                string line;
                while ((line = sr.ReadLine()) != null) {
                    if (line.IndexOf("\"token_count\"", StringComparison.Ordinal) < 0) continue;
                    try {
                        var root = Json.Read(line);
                        if (Json.String(root, "type") != "event_msg") continue;
                        var payload = Json.Map(root, "payload");
                        if (payload == null || Json.String(payload, "type") != "token_count") continue;

                        var tsRaw = Json.String(root, "timestamp");
                        DateTimeOffset dto;
                        if (String.IsNullOrEmpty(tsRaw) || !DateTimeOffset.TryParse(tsRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dto))
                            continue;
                        var dateStr = dto.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                        long resetMod = 0;
                        var rl = Json.Map(payload, "rate_limits");
                        var sec = Json.Map(rl, "secondary");
                        var resetAt = Json.Long(sec, "resets_at") ?? 0;
                        if (resetAt > 0) resetMod = resetAt % 604800;

                        var info = Json.Map(payload, "info");
                        var tot = Json.Map(info, "total_token_usage");
                        var last = Json.Map(info, "last_token_usage");
                        if (tot == null && last == null) continue;

                        var curTotal = Json.Long(tot, "total_tokens") ?? 0;
                        var curOutput = Json.Long(tot, "output_tokens") ?? 0;
                        var curInput = Json.Long(tot, "input_tokens") ?? 0;
                        var curCached = Json.Long(tot, "cached_input_tokens") ?? 0;
                        var curNonCached = Math.Max(0, curInput - curCached) + curOutput;

                        long dTotal = 0;
                        long dOut = 0;
                        long dNonCached = 0;

                        if (prevTotal < 0) {
                            if (last != null) {
                                dTotal = Json.Long(last, "total_tokens") ?? curTotal;
                                dOut = Json.Long(last, "output_tokens") ?? curOutput;
                                var li = Json.Long(last, "input_tokens") ?? 0;
                                var lc = Json.Long(last, "cached_input_tokens") ?? 0;
                                dNonCached = Math.Max(0, li - lc) + dOut;
                            } else {
                                dTotal = curTotal;
                                dOut = curOutput;
                                dNonCached = curNonCached;
                            }
                        } else if (curTotal > prevTotal) {
                            dTotal = curTotal - prevTotal;
                            dOut = Math.Max(0, curOutput - prevOutput);
                            dNonCached = Math.Max(0, curNonCached - prevNonCached);
                        }

                        if (curTotal > 0) {
                            prevTotal = curTotal;
                            prevOutput = curOutput;
                            prevNonCached = curNonCached;
                        }

                        if (dTotal <= 0) continue;

                        var bKey = resetMod.ToString(CultureInfo.InvariantCulture) + "|" + dateStr;
                        DailyTokenStats st;
                        if (!buckets.TryGetValue(bKey, out st)) {
                            st = new DailyTokenStats { Date = dateStr };
                            buckets[bKey] = st;
                        }
                        st.TotalTokens += dTotal;
                        st.OutputTokens += dOut;
                        st.NonCachedTokens += dNonCached;
                        st.Turns++;
                    } catch {
                        // Skip malformed line.
                    }
                }
            }
            return buckets;
        }

        private void EnsureCacheLoaded() {
            lock (gate) {
                if (cacheLoaded) return;
                cacheLoaded = true;
                try {
                    if (!File.Exists(cachePath)) return;
                    var root = Json.Read(File.ReadAllText(cachePath, Encoding.UTF8));
                    var files = Json.Map(root, "files");
                    if (files == null) return;
                    foreach (var kv in files) {
                        var fm = kv.Value as Dictionary<string, object>;
                        if (fm == null) continue;
                        var rec = new CachedFileRecord {
                            Length = Json.Long(fm, "len") ?? 0,
                            LastWriteTicks = Json.Long(fm, "ticks") ?? 0
                        };
                        var bmap = Json.Map(fm, "buckets");
                        if (bmap != null) {
                            foreach (var bk in bmap) {
                                var bm = bk.Value as Dictionary<string, object>;
                                if (bm == null) continue;
                                rec.Buckets[bk.Key] = new DailyTokenStats {
                                    TotalTokens = Json.Long(bm, "t") ?? 0,
                                    OutputTokens = Json.Long(bm, "o") ?? 0,
                                    NonCachedTokens = Json.Long(bm, "n") ?? 0,
                                    Turns = Json.Int(bm, "c") ?? 0
                                };
                            }
                        }
                        fileCache[kv.Key] = rec;
                    }
                } catch {
                    fileCache.Clear();
                }
            }
        }

        private void SaveCache() {
            try {
                var dir = Path.GetDirectoryName(cachePath);
                if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var filesObj = new Dictionary<string, object>();
                lock (gate) {
                    foreach (var kv in fileCache) {
                        var bObj = new Dictionary<string, object>();
                        foreach (var bk in kv.Value.Buckets) {
                            var m = new Dictionary<string, object>();
                            m["t"] = bk.Value.TotalTokens;
                            m["o"] = bk.Value.OutputTokens;
                            m["n"] = bk.Value.NonCachedTokens;
                            m["c"] = bk.Value.Turns;
                            bObj[bk.Key] = m;
                        }
                        var fm = new Dictionary<string, object>();
                        fm["len"] = kv.Value.Length;
                        fm["ticks"] = kv.Value.LastWriteTicks;
                        fm["buckets"] = bObj;
                        filesObj[kv.Key] = fm;
                    }
                }
                var root = new Dictionary<string, object>();
                root["files"] = filesObj;
                AccountStore.AtomicWrite(cachePath, Encoding.UTF8.GetBytes(Json.Write(root)));
            } catch {}
        }

        internal static string FormatTokens(long tokens) {
            if (tokens <= 0) return "0";
            if (tokens >= 1000000000L) return (tokens / 1000000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "B";
            if (tokens >= 1000000L) return (tokens / 1000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "M";
            if (tokens >= 1000L) return (tokens / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
            return tokens.ToString(CultureInfo.InvariantCulture);
        }
    }
}
