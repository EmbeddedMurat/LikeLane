using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using LikeLane;
using Map = System.Collections.Generic.Dictionary<string,object>;

sealed class FakeLibrary : ILibrary
{
    public List<Map> Lists = new List<Map>();
    public List<Map> Tracks = new List<Map>();
    public List<Map> Items = new List<Map>();
    public int Calls;
    public bool FailAfterWriting;
    public Map Read(string path)
    {
        if (path == "me") return new Map { {"id","owner"} };
        if (path == "playlists/own1") return Lists.Last();
        var data = path.StartsWith("me/tracks?") ? Tracks : path.StartsWith("me/playlists?") ? Lists : Items;
        int offset = Int32.Parse(path.Split('=').Last());
        return new Map { {"items",data.Skip(offset).Take(50).ToArray()}, {"next",offset + 50 < data.Count ? "more" : null} };
    }
    public Map Create(string name, string marker)
    {
        var list = new Map { {"id","own1"}, {"description",marker}, {"public",false},
            {"name",name}, {"owner",new Map{ {"id","owner"} }} };
        Lists.Add(list);
        return list;
    }
    public void Append(string id, string[] uris)
    {
        if (id != "own1" || uris.Length > 100) throw new Exception("Unsafe append");
        Calls++;
        foreach (string uri in uris.Reverse()) Items.Insert(0,new Map{ {"item",new Map{ {"id",uri.Split(':').Last()} }} });
        if (FailAfterWriting) throw new IOException("Lost reply");
    }
}

class Checks
{
    static int count;
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine("PASS " + name);
        count++;
    }

    static void Main()
    {
        var c = new Classifier();
        var song = new Song { Id="123", Artists=new[]{"ŞEBNEM FERAH","ABBA"}, Date="2015" };
        Check(c.Choose(song)=="Türkçe Rock", "Turkish case, primary vs guest");
        song.Title = "Example - Acoustic";
        Check(c.Choose(song)=="Acoustic", "version priority");
        song.Title = "Remixed";
        song.Artists = new string[0];
        Check(c.Choose(song)=="2010s", "word boundaries and decade fallback");
        Check(Song.Parse(null)==null && Song.Parse(new Map { {"is_local",true} })==null,"unavailable and local");
        Check(!Spotify.Scopes.Contains("library-modify") && !Spotify.Scopes.Contains("public"),"scopes");
        var api = new FakeLibrary();
        for (int i=0;i<205;i++)
            api.Tracks.Add(new Map{ {"track",new Map{ {"id","x"+i}, {"type","track"}, {"album",new Map{{"release_date","2018"}}} }} });
        api.Tracks.Add(api.Tracks[0]);
        api.Tracks.Add(null);
        api.Lists.Add(new Map{ {"id","foreign"}, {"name","LikeLane · 2010s"} });
        var engine = new Sync(api,c,s=>{});
        var plan = engine.Run(true);
        Check(plan.Skipped==2 && api.Lists.Count==1 && api.Calls==0,"preview, duplicates, nulls and paging");
        api.FailAfterWriting = true;
        try { engine.Run(false); } catch (IOException) {}
        Check(api.Calls==1 && api.Items.Count==100,"no blind retry");
        api.FailAfterWriting = false;
        var result = engine.Run(false);
        Check(api.Lists.Count==2 && result.Created==0 && result.Added==105 && api.Items.Count==205,"resume, batches and unrelated name");
        Check(api.Items[0].Obj("item").Str("id")=="x0","newest first");
        Check(engine.Run(false).Added==0 && api.Calls==3,"idempotent");
        api.Tracks.RemoveAt(1);
        Check(engine.Run(false).Added==0 && api.Items.Count==205,"unlike never removes");
        api.Items.RemoveAt(0);
        Check(engine.Run(false).Added==1 && api.Items.Count==205,"repair missing membership");
        api.Lists[1]["public"]=true;
        api.Lists[1]["description"]=api.Lists[1].Str("description").Replace("/", "&#x2F;");
        Check(engine.Run(false).Pending==1 && api.Lists.Count==2,"public playlist rejected, escaped marker recognized");
        Console.WriteLine(count + " checks passed.");
    }
}
