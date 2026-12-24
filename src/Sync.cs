using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Linq;
using System.Text.RegularExpressions;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace LikeLane
{
    sealed class Result
    {
        public int Total, Skipped, Added, Created, Matched, Pending;
        public readonly SortedDictionary<string,int> Counts = new SortedDictionary<string,int>();
    }

    sealed class Sync
    {
        readonly ILibrary api;
        readonly Classifier classifier;
        readonly Action<string> progress;
        public Sync(ILibrary api, Classifier classifier, Action<string> progress)
        {
            this.api = api;
            this.classifier = classifier;
            this.progress = progress;
        }

        // Never follow opaque paging URLs with the bearer token. Build only known paths.
        IEnumerable<Map> Pages(string path, string label)
        {
            int offset = 0;
            while (true)
            {
                Map page = api.Read(path + "?limit=50&offset=" + offset);
                var rows = page.ArrayOf("items");
                if (rows == null || !page.ContainsKey("next")) throw new InvalidDataException("Incomplete Spotify page");
                offset += rows.Length;
                progress(label + "  ·  " + offset + (page.ContainsKey("total") ? " / " + page["total"] : ""));
                foreach (var row in rows) yield return row as Map;
                if (page["next"] == null) yield break;
                if (rows.Length == 0 || offset > 100000) throw new InvalidDataException("Invalid page boundary");
            }
        }

        static string Marker(string category)
        {
            return "LikeLane v1 / " + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(category))
                .TrimEnd('=').Replace('+','-').Replace('/','_');
        }
        static string Description(Map playlist)
        {
            return WebUtility.HtmlDecode(playlist.Str("description"));
        }

        static string PlaylistId(Map list, string owner, string marker)
        {
            if (list.Obj("owner").Str("id") != owner
                || list.Flag("collaborative",true) || Description(list) != marker
                || !Regex.IsMatch(list.Str("id"), "^[a-zA-Z0-9]+$"))
                throw new InvalidDataException("Playlist ownership or privacy changed. Sync stopped.");
            return list.Str("id");
        }

        public Result Run(bool preview)
        {
            var result = new Result();
            string owner = api.Read("me").Str("id");
            if (owner.Length == 0) throw new InvalidDataException("Missing Spotify user");
            var known = new HashSet<string>();
            var groups = new SortedDictionary<string,List<string>>(StringComparer.Ordinal);
            foreach (var row in Pages("me/tracks", "Liked Songs"))
            {
                result.Total++;
                Song song = Song.Parse(row.Obj("track") ?? row.Obj("item"));
                if (song == null || !known.Add(song.Id)) { result.Skipped++; continue; }
                string key = classifier.Choose(song);
                if (!groups.ContainsKey(key)) groups[key] = new List<string>();
                groups[key].Add(song.Id);
            }
            foreach (var group in groups) result.Counts[group.Key] = group.Value.Count;
            if (preview || groups.Count == 0) return result;

            // Only playlists carrying our exact marker AND owned by this account are eligible.
            var managed = Pages("me/playlists", "Playlists")
                .Where(p => p.Obj("owner").Str("id") == owner && Description(p).StartsWith("LikeLane v1 / "))
                .ToLookup(Description, StringComparer.Ordinal);
            var targets = new Dictionary<string,string>();
            foreach (string category in groups.Keys)
            {
                string marker = Marker(category);
                var matches = managed[marker].ToList();
                if (matches.Count > 1) throw new InvalidDataException("Ambiguous playlist: " + category);
                if (matches.Count == 1)
                {
                    string candidate = PlaylistId(matches[0], owner, marker);
                    targets[category] = matches[0].Flag("public",false) ? candidate : null;
                }
            }

            foreach (var group in groups)
            {
                string id;
                string category = group.Key;
                var existing = new HashSet<string>();
                if (targets.TryGetValue(category, out id))
                {
                    if (id == null) { result.Pending++; continue; }
                    foreach (var row in Pages("playlists/" + id + "/items", category))
                    {
                        var item = row.Obj("item") ?? row.Obj("track");
                        if (item == null) continue; // deleted or unavailable item
                        existing.Add(item.Str("id"));
                        existing.Add(item.Obj("linked_from").Str("id"));
                    }
                }
                else
                {
                    progress("+  " + category);
                    string marker = Marker(category);
                    var created = api.Create("LikeLane · " + category, marker);
                    id = PlaylistId(created, owner, marker);
                    result.Created++;
                    // Spotify may echo public=false on POST but return true on the next GET.
                    // Do not populate until a separate read confirms account and privacy.
                    var saved = api.Read("playlists/" + id);
                    if (PlaylistId(saved,owner,marker) != id) throw new InvalidDataException("Unexpected playlist ID.");
                    if (!saved.Flag("public",false)) { result.Pending++; continue; }
                }

                var missing = group.Value.Where(track => !existing.Contains(track)).ToList();
                result.Matched += group.Value.Count - missing.Count;
                // Spotify inserts at position zero. Reverse batches so the newest likes stay first.
                for (int end = missing.Count; end > 0; end -= 100)
                {
                    int start = Math.Max(0, end - 100);
                    string[] batch = missing.GetRange(start, end - start).Select(x => "spotify:track:" + x).ToArray();
                    progress(category + "  ·  +" + batch.Length);
                    api.Append(id, batch);
                    result.Added += batch.Length;
                }
            }
            return result;
        }
    }
}
