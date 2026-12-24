# LikeLane

Spotify'da beğendiğin şarkıları türlerine göre ayrı çalma listelerine ekler. **Beğenilen Şarkılar** olduğu gibi kalır.

## Windows indirmeleri durduruldu

> [!WARNING]
> Başka bilgisayarlarda Microsoft Defender uyarısı bildirildi. Nedeni henüz doğrulanmadı. Önceki EXE ve ZIP dosyalarını çalıştırmayın. Karantinadaki dosyayı geri yüklemeyin ve korumayı kapatmayın.
>
> **Windows downloads are paused.** A Microsoft Defender detection was reported. The cause is unconfirmed. Do not run older binaries or restore quarantined files.

[İnceleme ve sürüm doğrulaması / Security notice](SECURITY.md) · [English setup preview](#english-setup)

## Kurulum

**1.1 sürümünün önizlemesi.** Aşağıdaki ekranlar geliştirme sürümüne aittir. Windows paketi henüz dağıtıma açılmadı.

LikeLane.exe dosyasına çift tıkla. **Kur ve Spotify formunu aç** düğmesine bas. Uygulama Windows Başlat menüsüne eklenir. Sağ üstten **TR** veya **EN** ile dil seçebilirsin. Her ekranda **Yardım** o an ne yapacağını gösterir.

<img src="docs/tr-0.png" alt="Kur ve Spotify formunu aç düğmesi" width="455">

Her kullanıcı Spotify hesabını bir kez bağlar. Spotify bu kişisel bağlantı için kendi uygulama kaydını oluşturmanı ister. Aşağıdaki ekranlarda örnek veriler kullanıldı.

### 1. Spotify formunu doldur

Spotify formu tarayıcıda açılır. Tekrar açmak için LikeLane'de **Spotify formunu aç** düğmesine bas. Beğenilerini düzenlemek istediğin Premium hesabıyla giriş yap. Form gelmezse [Dashboard](https://developer.spotify.com/dashboard) sayfasında **Create app** seç. LikeLane'deki **Kopyala** düğmeleriyle şu üç alanı doldur.

| Spotify'daki alan | Girilecek değer |
| --- | --- |
| App name | `LikeLane` |
| App description | `Sort my liked songs into private playlists.` |
| Redirect URI | `http://127.0.0.1:43821/callback` |

**Redirect URI** yanındaki **Add** düğmesine bas ve adresin listeye eklendiğini kontrol et. Website alanı boş kalabilir. Spotify'ın koşullarını incele, kabul ediyorsan kutuyu işaretle ve **Save** düğmesine bas. LikeLane'e dönüp **Formu kaydettim, devam et** seç.

<details>
<summary>İlk açılış ekranını göster</summary>

![LikeLane birinci adım ve kopyalanacak değerler](docs/tr-1.png)

</details>

### 2. Hesabını bağla

[Dashboard](https://developer.spotify.com/dashboard) → **LikeLane** → **Basic Information** → **Credentials** bölümündeki **Client ID** satırını kopyala. Bu, uygulamanı tanıtan 32 karakterli koddur. **Client Secret** gizlidir, hiçbir yere gönderme.

LikeLane'de **Yapıştır** düğmesine bas ve **Spotify'a bağlan** düğmesine bas. Tarayıcıda doğru hesabı ve istenen izinleri kontrol et. Kabul ediyorsan **Agree** seç. Onay sayfasını kapatıp LikeLane'e dön.

<details>
<summary>Client ID nereye yapıştırılır?</summary>

![LikeLane bağlantı ekranı](docs/tr-2.png)

</details>

### 3. Listelerini oluştur

Önizleme otomatik açılır. Şarkı sayılarına bak. **Spotify her açıldığında otomatik eşitle** seçiliyse ilk eşitlemeden sonra otomatik çalışma etkinleşir. **Listelerimi oluştur** düğmesine bas. Sonucu Spotify'da **Kitaplığın** bölümünde `LikeLane` aratarak gör.

<img src="docs/tr-3.png" alt="Örnek kategoriler ve Listelerimi oluştur düğmesi" width="455">

**Gizlilik ayarı gerekiyor** yazarsa Spotify bazı listeleri herkese açık oluşturmuş olabilir. LikeLane bunları boş bırakır. Bekleyen her liste için **Listeyi aç → Spotify'da ••• → Gizli yap (Make private)** yolunu izle. Sonunda LikeLane'e dön ve **Tekrar eşitle** düğmesine bas. Profilden kaldırmak tek başına yeterli olmayabilir.

<details>
<summary>Bekleyen listeleri nerede göreceğim?</summary>

![Gizlilik ekranı ve Listeyi aç düğmesi](docs/tr-4.png)

</details>

Eşitleme bitince LikeLane penceresini kapatabilirsin. Otomatik eşitleme açıksa küçük bir izleyici Windows oturumunda çalışır. Spotify'ı tamamen kapatıp en az 5 saniye sonra açtığında yeniden kontrol eder. Simge durumundan geri getirmek yeni bir açılış sayılmaz.

### Takılırsan

| Gördüğün durum | Yapılacak işlem |
| --- | --- |
| Ekran İngilizce | Sağ üstte **TR** düğmesine bas. |
| Invalid redirect URI | Spotify uygulama ayarlarında adresi yukarıdaki gibi, sonuna eğik çizgi eklemeden kaydet. **Add** ve **Save** adımlarını kontrol et. |
| 403 veya giriş hatası | Premium üyeliğini ve kayıt açtığın hesapla giriş yaptığını kontrol et. |
| Windows yayıncı uyarısı | EXE dijital imzalı değil. İmzalanmamış dosyayı çalıştırma. Güvenlik ayarlarını kapatma. |
| Program açılmıyor | Windows'ta .NET Framework 4.8 gerekiyor. [Microsoft indirmeleri](https://dotnet.microsoft.com/download/dotnet-framework/net48) |
| v1.0'dan geçiyorum | Otomatik eşitlemeyi kapat, programı kapat ve eski EXE'yi yenisiyle değiştir. Mevcut ayarlarını koru. Yeni sürümde otomatik eşitlemeyi tekrar aç. |

## English setup

**v1.1 preview only.** Windows binaries are on hold. The following steps describe the upcoming setup wizard.

1. On Windows 10 or 11 with .NET Framework 4.8, the wizard offers **Install and open Spotify form**. This adds LikeLane to the Start menu. Select **EN** for English. Spotify Premium is required.
2. Sign in when the Spotify form opens. If needed, use [Dashboard → Create app](https://developer.spotify.com/dashboard). Copy the name, description and redirect URI from LikeLane. Click **Add** beside `http://127.0.0.1:43821/callback`, review the terms and save if you agree. Select **I saved the form, continue**.
3. Under **Basic Information → Credentials**, copy **Client ID**. Keep the secret private. Paste the ID in LikeLane, choose **Connect to Spotify** and approve the requested access in your browser.
4. Review the automatic preview, then choose **Create playlists**. Search for LikeLane in **Your Library**. If Spotify creates public lists, the app leaves them empty. Select each pending list, click **Open playlist**, choose **••• → Make private** in Spotify and click **Sync again** in LikeLane. Close the settings window when done.

<details>
<summary>Show setup screens with sample data</summary>

![Install LikeLane](docs/en-0.png)
![Spotify registration](docs/en-1.png)
![Client ID](docs/en-2.png)
![Preview](docs/en-3.png)
![Pending lists](docs/en-4.png)

</details>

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

Session credentials are protected with Windows DPAPI for the current user. The local folder also stores the latest status and a fingerprint. An optional empty `portable.flag` beside the executable selects the adjacent `local` directory. Keep that directory private. The app may need a new login after Spotify expires or revokes a grant. Disconnect in LikeLane and revoke access at [Spotify apps](https://www.spotify.com/account/apps/) to remove access. Exit the settings window after setup. To uninstall, disable auto-start, disconnect, close LikeLane, then remove its folder and local data. The installer places the EXE in `%LOCALAPPDATA%\Programs\LikeLane` and its shortcut in the current user’s Start menu. Delete that shortcut when uninstalling.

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
| src/Program.cs | Progress and worker entry points |
| src/Settings.cs | Bilingual setup, preview and privacy steps |
| tests/Checks.cs | In-memory fake Spotify library and regression tests |

To contribute, fork, add a focused test, run the build and open a pull request. Do not submit personal listening history, credentials or local state. Please keep library access read-only.

Independent project. Spotify is a trademark of Spotify AB. Use is subject to [Spotify's developer terms](https://developer.spotify.com/terms) and [Personal access limits](https://developer.spotify.com/personal/documentation/web-api/concepts/access-tiers). The MIT license covers LikeLane code, not Spotify content or access rights.
