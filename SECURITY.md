# LikeLane security notice

## Windows 1.0.0 · Distribution paused

Microsoft Defender reportedly detected or quarantined the Windows download on other PCs. The detection name and affected file hash from those PCs are unavailable. The exact cause is unconfirmed. The distributed binary was unsigned.

Do not run, allowlist or restore the affected file. Keep Windows Security enabled. If you installed LikeLane, you can disable its startup entry in Windows Settings and revoke its Spotify access at [Manage apps](https://www.spotify.com/account/apps/) without running the executable. Use [Protection history](https://support.microsoft.com/windows/security/windows-security/protection-history-in-the-windows-security-app) to review Defender actions. Never post credentials, account data or personal file paths in a public issue.

### Known version identifiers

These SHA-256 values identify files from the original release. They do not establish safety.

| File | SHA-256 |
| --- | --- |
| LikeLane.exe 1.0.0 | `55ca38b2162db3b8990696a26330eb3291d533d258c25c0e0e7db787bc8b668f` |
| LikeLane-1.0.0-Windows.zip | `9c9aa9ec31c86d0ad2365f97189f47e8bd6309f00d348cb80f2088a2e06f766b` |

Direct links have been withdrawn from the current distribution. Historical commits and tags may still contain old files. Both published files matched the maintainer's local copies byte for byte. Local Microsoft Defender scans returned no threats. This does not invalidate a different result on another machine.

## Türkçe

Diğer bilgisayarlarda Defender'ın tehdit bildirdiği veya dosyayı karantinaya aldığı belirtildi. İmzalanmamış 1.0.0 sürümünün dağıtımı durduruldu. Dosyayı çalıştırmayın, istisna tanımlamayın ve karantinadan çıkarmayın. Daha önce kurduysanız Windows Ayarları → Uygulamalar → Başlangıç bölümünden otomatik açılışı devre dışı bırakabilir ve [Spotify erişimini kaldırabilirsiniz](https://www.spotify.com/account/apps/). Bunun için programı çalıştırmanız gerekmez.

Yerel taramada tehdit bulunmaması diğer bilgisayardaki uyarıyı geçersiz kılmaz. İnceleme için [Koruma geçmişi](https://support.microsoft.com/tr-tr/windows/security/windows-security/protection-history-in-the-windows-security-app) kaydındaki tehdit adı ve sürüm bilgisi yararlıdır. Kişisel klasör yollarını ve hesap bilgilerini paylaşmayın.
