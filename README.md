# LikeLane

A Windows companion that sorts Spotify Liked Songs into playlists when Spotify starts. The worker adds missing tracks, displays progress and exits. A separate lightweight monitor detects new Spotify processes. English and Turkish interface. MIT license.

[Download for Windows](https://github.com/EmbeddedMurat/LikeLane/releases/latest) · [Türkçe kurulum](#türkçe-kurulum) · [Spotify Developer Dashboard](https://developer.spotify.com/dashboard)

## First run

1. Extract the ZIP into a permanent folder on Windows 10 or 11 with .NET Framework 4.8. Open **LikeLane.exe**.
2. Use **Dashboard** to register your own Spotify Personal app. The owner needs Premium. Add the exact redirect URI `http://127.0.0.1:43821/callback` and save. Each user supplies their own Client ID. Never paste a client secret.
3. Paste the Client ID, choose **Connect** and authorize in your browser. Use **Preview**, then **Sync now**. To disable automatic starts, clear the checkbox.
4. If Spotify creates public playlists despite the private request, LikeLane leaves those lists empty. In Spotify, choose **Make private** on each affected LikeLane playlist, then sync again. Removing a playlist from your profile alone does not change link access. Empty list names can be visible during this step.

## Türkçe kurulum

1. ZIP'i kalıcı bir klasöre çıkar ve **LikeLane.exe** dosyasını aç. Windows 10 veya 11 ve .NET Framework 4.8 gerekir.
2. **Dashboard** üzerinden kendi Spotify Personal uygulamanı oluştur. Uygulama sahibi Premium kullanmalı. Redirect URI alanına `http://127.0.0.1:43821/callback` ekleyip kaydet.
3. Client ID değerini gir, **Bağlan** düğmesine bas ve tarayıcıda onayla. Client Secret gerekmez. **Önizleme** sayıları gösterir. **Şimdi eşitle** listeleri oluşturur.
4. Spotify bazen gizli istenen listeyi herkese açık oluşturabilir. Bu durumda LikeLane o listeyi boş bırakır. Spotify'da ilgili LikeLane listelerinin menüsünden **Gizli yap** seçeneğini kullan ve tekrar eşitle. Profilden kaldırmak tek başına yeterli olmayabilir.
5. Otomatik başlatmayı kapatmak için kutunun işaretini kaldır. **Bağlantıyı kes** yerel oturumu siler. Spotify listelerin korunur.

## What changes

- OAuth with PKCE requests only `user-library-read`, `playlist-read-private` and `playlist-modify-private`. No audio is fetched or analyzed. No external classification service or telemetry.
- Each track gets one assignment per scan. Exact track rules take priority, followed by personal lead-artist rules, version and album phrases, then weighted artist votes (5 for the lead, 2 per guest, up to two guests). Ties and unknowns go to release periods or Discovery. Artist labels are approximate. One artist can perform many styles.
- Only categories with tracks get lists. The app matches the owner and description marker, even after a rename. Keep the marker intact. Removing it can cause a replacement list. A similarly named personal list without this marker is ignored.
- Track IDs already in a target are skipped. Unliking a song never deletes a playlist entry. Removing an entry manually while it remains liked may add it again. A category change can leave a copy in an older list. Local files and missing IDs are skipped. A catalog entry may remain unplayable in your region.
- Avoid running multiple computers against the same account at once. Spotify does not offer atomic membership checks across devices. After a failed write, sync again to reconcile actual membership.
- The monitor polls the current Windows session every 2.5 seconds. Fully exit Spotify for at least five seconds to trigger another run. Restoring a tray window alone does not start a new process. A checkpoint compares the latest 50 likes, total count, local rules and playlist snapshots for up to 24 hours. **Sync now** always scans everything. Quotas may delay sync.

## Personal rules and privacy

Create UTF-8 `rules.txt` inside `%LOCALAPPDATA%\LikeLane`. One rule per line. Match normalized artist names or whole phrases. Last artist rule wins. Replace the illustrative track ID with the ID from a Spotify track link.

```text
artist|Road Trip|Example Band|Another Band
hint|Sessions|studio session|live at home
track|Running|REPLACE_WITH_TRACK_ID
```

Session credentials are protected with Windows DPAPI for the current user. The local folder also stores the latest status and a fingerprint. An optional empty `portable.flag` beside the executable selects the adjacent `local` directory. Keep that directory private. The app may need a new login after Spotify expires or revokes a grant. Disconnect in LikeLane and revoke access at [Spotify apps](https://www.spotify.com/account/apps/) to remove access. Exit the settings window after setup. To uninstall, disable auto-start, disconnect, close LikeLane, then remove its folder and local data.

## Build and contribute

From a Windows command prompt run `build.cmd test` for the offline checks or `build.cmd` to test and build `dist\LikeLane.exe` using the .NET Framework C# compiler. No package restore, credentials or Spotify calls are needed for the tests.

| File | Responsibility |
| --- | --- |
| src/genres.txt | Built-in rules, embedded at build time |
| src/Classifier.cs | Normalization, category choice and fallback |
| src/Spotify.cs | Loopback sign-in, token storage, HTTP and rate limits |
| src/Sync.cs | Paging, ownership, privacy checks and add-only reconciliation |
| src/Checkpoint.cs | Fast path for unchanged libraries |
| src/Startup.cs | Windows login shortcut and process detection |
| src/Program.cs | Settings, progress and worker entry points |
| tests/Checks.cs | In-memory fake Spotify library and regression tests |

To contribute, fork, add a focused test, run the build and open a pull request. Do not submit personal listening history, credentials or local state. Please keep library access read-only.

Independent project. Spotify is a trademark of Spotify AB. Use is subject to [Spotify's developer terms](https://developer.spotify.com/terms) and [Personal access limits](https://developer.spotify.com/personal/documentation/web-api/concepts/access-tiers). The MIT license covers LikeLane code, not Spotify content or access rights.
