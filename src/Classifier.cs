using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace LikeLane
{
    sealed class Song
    {
        public string Id, Title, Album, Date;
        public string[] Artists;
        public static Song Parse(Map track)
        {
            // An unplayable catalog track can still be organized by its official URI.
            if (track == null || track.Flag("is_local", true)
                || (track.Flag("is_playable", false) && track.Str("uri") != "spotify:track:" + track.Str("id"))
                || !Regex.IsMatch(track.Str("id"), "^[a-zA-Z0-9]+$") || track.Str("type") != "track") return null;
            var album = track.Obj("album");
            return new Song {
                Id = track.Str("id"), Title = track.Str("name"), Album = album.Str("name"),
                Date = album.Str("release_date"),
                Artists = (track.ArrayOf("artists") ?? new object[0]).OfType<Map>().Select(a => a.Str("name")).ToArray()
            };
        }
    }

    // The Personal API does not reliably include genres. Use inspectable local rules.
    sealed class Classifier
    {
        readonly Dictionary<string,string> artist = new Dictionary<string,string>();
        readonly Dictionary<string,string> custom = new Dictionary<string,string>();
        readonly Dictionary<string,string> specific = new Dictionary<string,string>();
        readonly List<KeyValuePair<string,string[]>> hints = new List<KeyValuePair<string,string[]>>();

        public static string Normalize(string text)
        {
            string plain = (text ?? "").Replace('ı','i').Replace('İ','I').ToLowerInvariant().Normalize(NormalizationForm.FormD);
            plain = new string(plain.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
            return Regex.Replace(plain, @"[^\p{L}\p{N}]+", " ").Trim();
        }

        public Classifier(string rulesPath = null)
        {
            using (var input = new StreamReader(typeof(Classifier).Assembly.GetManifestResourceStream("genres.txt")))
                ReadRules(input, false);
            if (rulesPath != null && File.Exists(rulesPath))
                using (var input = File.OpenText(rulesPath)) ReadRules(input, true);
        }
        void ReadRules(TextReader input, bool personal)
        {
            string line;
            while ((line = input.ReadLine()) != null)
            {
                line = line.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] fields = line.Split('|');
                if (fields.Length < 3 || !Regex.IsMatch(fields[1], @"^[\p{L}\p{N} &+’'·./-]{1,42}$"))
                    throw new InvalidDataException("Check genres.txt or rules.txt");
                string category = fields[1].Trim();
                if (category.Length == 0) throw new InvalidDataException("Empty category");
                if (fields[0] == "hint")
                {
                    hints.Insert(0, new KeyValuePair<string,string[]>(category, fields.Skip(2).Select(Normalize)
                        .Where(x => x.Length > 0).Select(x => " " + x + " ").ToArray()));
                    continue;
                }
                foreach (string value in fields.Skip(2))
                {
                    if (fields[0] == "track") specific[value.Trim()] = category;
                    else if (fields[0] == "artist" && Normalize(value) != "")
                        (personal ? custom : artist)[Normalize(value)] = category;
                    else throw new InvalidDataException("Unknown or empty rule");
                }
            }
        }

        public string Choose(Song song)
        {
            string result;
            if (specific.TryGetValue(song.Id, out result)) return result;
            var names = song.Artists.Select(Normalize).ToArray();
            if (names.Length != 0 && custom.TryGetValue(names[0], out result)) return result;
            string title = " " + Normalize(song.Title) + " ";
            string album = " " + Normalize(song.Album) + " ";
            // Specific versions (e.g. soundtrack or remix) override a generic artist label.
            foreach (var hint in hints)
                if (hint.Value.Any(term => title.Contains(term) || album.Contains(term))) return hint.Key;
            var votes = new Dictionary<string,int>();
            for (int i = 0; i < Math.Min(3, names.Length); i++)
            {
                string category;
                if (!custom.TryGetValue(names[i], out category) && !artist.TryGetValue(names[i], out category)) continue;
                int old;
                votes.TryGetValue(category, out old);
                votes[category] = old + (i == 0 ? 5 : 2);
            }
            if (votes.Count != 0)
            {
                var ranked = votes.OrderByDescending(v => v.Value).ThenBy(v => v.Key, StringComparer.Ordinal).ToList();
                if (ranked.Count == 1 || ranked[0].Value > ranked[1].Value) return ranked[0].Key;
            }
            // No evidence of genre: prefer a real release period to an invented genre.
            int year;
            if (song.Date.Length >= 4 && Int32.TryParse(song.Date.Substring(0, 4), out year) && year >= 1900)
                return year < 2010 ? "Before 2010" : ((year / 10) * 10) + "s";
            return "Discovery";
        }
    }
}
