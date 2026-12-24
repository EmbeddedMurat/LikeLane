using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace LikeLane
{
    // Avoid re-reading thousands of unchanged items at every restart. Never cache music.
    sealed class Checkpoint
    {
        readonly ILibrary api;
        readonly string rules;
        readonly string path = Path.Combine(Session.Home,"checkpoint.txt");
        string start;
        public Checkpoint(ILibrary api,string rules) { this.api=api; this.rules=rules; }

        string Fingerprint()
        {
            var b = new StringBuilder(api.Read("me").Str("id"));
            b.Append(typeof(Sync).Assembly.ManifestModule.ModuleVersionId);
            if (File.Exists(rules)) b.Append(File.ReadAllText(rules));
            var newest = api.Read("me/tracks?limit=50&offset=0");
            b.Append('|').Append(newest["total"]);
            foreach (Map row in newest.ArrayOf("items").OfType<Map>())
                b.Append('|').Append(row.Str("added_at")).Append((row.Obj("track") ?? row.Obj("item")).Str("id"));
            int offset=0;
            while(true)
            {
                var page=api.Read("me/playlists?limit=50&offset="+offset);
                var rows=page.ArrayOf("items");
                foreach(var list in rows.OfType<Map>().Where(p=>p.Str("description").StartsWith("LikeLane v1 ")))
                    b.Append('|').Append(list.Str("id")).Append(':').Append(list.Str("snapshot_id"))
                        .Append(':').Append(list.Str("description")).Append(list.Flag("public",false));
                if(page["next"]==null) break;
                offset+=rows.Length;
                if(rows.Length==0 || offset>100000) throw new InvalidDataException("Invalid playlist page");
            }
            using(var hash=SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(b.ToString())));
        }
        public bool Unchanged()
        {
            start=Fingerprint();
            if (File.Exists(path) && DateTime.UtcNow-File.GetLastWriteTimeUtc(path)<TimeSpan.FromHours(24)
                && File.ReadAllText(path)==start) return true;
            Clear();
            return false;
        }
        public void Clear() { if(File.Exists(path)) File.Delete(path); }
        public void Remember() { if(start!=null) File.WriteAllText(path,start); }
    }
}
