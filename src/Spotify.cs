using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace LikeLane
{
    // Keep credentials outside the repository. DPAPI binds the session to a Windows user.
    static class Session
    {
        public static readonly string Home = File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "portable.flag"))
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "local")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LikeLane");
        public static readonly string FileName = Path.Combine(Home, "session.dat");
        public static string Id, Refresh;
        public static void Load()
        {
            Directory.CreateDirectory(Home);
            string config = Path.Combine(Home, "client.txt");
            Id = File.Exists(config) ? File.ReadAllText(config).Trim() : "";
            if (!File.Exists(FileName)) return;
            string[] pair = Encoding.UTF8.GetString(ProtectedData.Unprotect(
                File.ReadAllBytes(FileName), null, DataProtectionScope.CurrentUser)).Split('\n');
            Id = pair[0];
            Refresh = pair[1];
        }

        public static void Save(string refresh)
        {
            if (String.IsNullOrEmpty(refresh)) throw new Exception("Spotify did not return a refresh token.");
            string temp = FileName + ".new";
            File.WriteAllBytes(temp, ProtectedData.Protect(Encoding.UTF8.GetBytes(Id + "\n" + refresh),
                null, DataProtectionScope.CurrentUser));
            if (File.Exists(FileName)) File.Replace(temp, FileName, null);
            else File.Move(temp, FileName);
            Refresh = refresh;
        }
    }

    static class Json
    {
        public static string Str(this Map m, string key)
        {
            object value;
            return m != null && m.TryGetValue(key, out value) ? value as string ?? "" : "";
        }
        public static Map Obj(this Map m, string key)
        {
            object value;
            return m != null && m.TryGetValue(key, out value) ? value as Map : null;
        }
        public static object[] ArrayOf(this Map m, string key)
        {
            object value;
            if (m == null || !m.TryGetValue(key, out value)) return null;
            var list = value as System.Collections.IList;
            return list == null ? null : list.Cast<object>().ToArray();
        }
        public static bool Flag(this Map m, string key, bool expected)
        {
            object value;
            return m != null && m.TryGetValue(key, out value) && Object.Equals(value, expected);
        }
        public static JavaScriptSerializer Codec()
        {
            return new JavaScriptSerializer { MaxJsonLength = 16000000 };
        }
    }

    interface ILibrary
    {
        Map Read(string path);
        Map Create(string name, string marker);
        void Append(string playlist, string[] uris);
    }

    sealed class Spotify : ILibrary, IDisposable
    {
        public const string Redirect = "http://127.0.0.1:43821/callback";
        public const string Scopes = "user-library-read playlist-read-private playlist-modify-private";
        const string Api = "https://api.spotify.com/v1/";
        readonly HttpClient http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { Timeout = TimeSpan.FromSeconds(35) };
        readonly Action<string> progress;
        string token;
        public Spotify(Action<string> show)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            progress = show;
        }
        public void Dispose() { http.Dispose(); }

        static string Url64(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
        }
        static string RandomText()
        {
            byte[] buffer = new byte[48];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(buffer);
            return Url64(buffer);
        }

        // A loopback-only PKCE callback. Neither the authorization code nor tokens are logged.
        public void Pair(Action<string> open)
        {
            if (!Regex.IsMatch(Session.Id, "^[a-zA-Z0-9]{32}$")) throw new Exception("Invalid Client ID.");
            string verifier = RandomText(), state = RandomText(), challenge;
            using (var hash = SHA256.Create()) challenge = Url64(hash.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            string auth = "https://accounts.spotify.com/authorize?response_type=code&client_id=" + Session.Id
                + "&redirect_uri=" + Uri.EscapeDataString(Redirect) + "&scope=" + Uri.EscapeDataString(Scopes)
                + "&state=" + state + "&code_challenge_method=S256&code_challenge=" + challenge;
            var listener = new TcpListener(IPAddress.Loopback, 43821);
            listener.ExclusiveAddressUse = true;
            listener.Start();
            try
            {
                open(auth);
                DateTime end = DateTime.UtcNow.AddMinutes(5);
                while (DateTime.UtcNow < end)
                {
                    if (!listener.Pending()) { Thread.Sleep(150); continue; }
                    using (var client = listener.AcceptTcpClient())
                    {
                        client.ReceiveTimeout = client.SendTimeout = 2500;
                        var stream = client.GetStream();
                        string line;
                        try
                        {
                            var reader = new StreamReader(stream, Encoding.ASCII);
                            line = reader.ReadLine() ?? "";
                            for (int i = 0; i < 80 && !String.IsNullOrEmpty(reader.ReadLine()); i++) {}
                        }
                        catch (IOException) { continue; }
                        if (!line.StartsWith("GET /callback?") || line.Length > 8192) continue;
                        var query = HttpUtility.ParseQueryString(line.Split(' ')[1].Substring("/callback?".Length));
                        if (query["state"] != state) continue;
                        bool ok = !String.IsNullOrEmpty(query["code"]);
                        string message = ok ? "LikeLane received the code. You can close this tab." : "Access cancelled.";
                        byte[] reply = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n" + message);
                        try { stream.Write(reply, 0, reply.Length); } catch (IOException) {}
                        if (!ok) throw new Exception("Spotify access cancelled.");
                        Exchange(new Dictionary<string,string> {
                            {"grant_type","authorization_code"}, {"code",query["code"]},
                            {"redirect_uri",Redirect}, {"code_verifier",verifier} });
                        return;
                    }
                }
                throw new Exception("Spotify sign-in timed out.");
            }
            finally { listener.Stop(); }
        }

        void Exchange(Dictionary<string,string> form)
        {
            form["client_id"] = Session.Id;
            using (var response = http.PostAsync("https://accounts.spotify.com/api/token",
                new FormUrlEncodedContent(form)).GetAwaiter().GetResult())
            {
                if (!response.IsSuccessStatusCode)
                    throw new Exception("Spotify login " + (int)response.StatusCode + ". Reconnect in LikeLane.");
                Map result = Json.Codec().Deserialize<Map>(response.Content.ReadAsStringAsync().Result);
                token = result.Str("access_token");
                if (String.IsNullOrEmpty(token)) throw new Exception("Invalid Spotify response.");
                if (result.Str("refresh_token") != "") Session.Save(result.Str("refresh_token"));
                else if (form["grant_type"] == "authorization_code") throw new Exception("Please reconnect.");
            }
        }

        public void Refresh()
        {
            Exchange(new Dictionary<string,string> { {"grant_type","refresh_token"}, {"refresh_token",Session.Refresh} });
        }

        // Never replay an uncertain write. The next sync re-reads membership first.
        Map Request(string path, object body)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                using (var request = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, Api + path))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    if (body != null) request.Content = new StringContent(Json.Codec().Serialize(body), Encoding.UTF8, "application/json");
                    using (var response = http.SendAsync(request).GetAwaiter().GetResult())
                    {
                        int status = (int)response.StatusCode;
                        string data = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        if (response.IsSuccessStatusCode)
                            return data.Length == 0 ? new Map() : Json.Codec().Deserialize<Map>(data);
                        if (status == 401 && attempt == 0) { Refresh(); continue; }
                        if (status == 429)
                        {
                            var retry = response.Headers.RetryAfter;
                            double seconds = retry == null ? 5 : (retry.Delta ?? ((retry.Date ?? DateTimeOffset.UtcNow) - DateTimeOffset.UtcNow)).TotalSeconds;
                            if (seconds > 45 || data.Contains("QUOTA_EXCEEDED") || attempt >= 2)
                                throw new Exception("Spotify quota reached. Try again later.");
                            progress("Spotify · " + Math.Ceiling(seconds) + " s");
                            Thread.Sleep(TimeSpan.FromSeconds(Math.Max(1, seconds + 1)));
                            continue;
                        }
                        if (status >= 500 && body == null && attempt < 3) { Thread.Sleep(1000 << attempt); continue; }
                        throw new Exception("Spotify HTTP " + status + (status == 403 ? " · Check Premium and app access." : ""));
                    }
                }
            }
            throw new Exception("Spotify unavailable. Try again later.");
        }
        public Map Read(string path) { return Request(path, null); }
        public Map Create(string name, string marker)
        {
            return Request("me/playlists", new { name = name, description = marker, @public = false });
        }
        public void Append(string playlist, string[] uris)
        {
            if (!Regex.IsMatch(playlist, "^[a-zA-Z0-9]+$") || uris.Length > 100 || uris.Length == 0
                || uris.Any(u => !Regex.IsMatch(u, "^spotify:track:[a-zA-Z0-9]+$")))
                throw new InvalidDataException("Invalid playlist batch.");
            Request("playlists/" + playlist + "/items", new { uris = uris, position = 0 });
        }
    }
}
