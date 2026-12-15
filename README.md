# The Legend of Zelda: Breath of the Wild — %100 Türkçe Yama

**The Legend of Zelda: Breath of the Wild** (Ana Oyun + 2 DLC) için sıfırdan hazırlanmış **%100 ücretsiz, reklamsız ve açık kaynak** Türkçe yerelleştirme (**287.432 kelime · 1.060 dosya**).

Özel Türkçe font, hem Avrupa hem Amerika otomatik dil uyumu ve **Savage Wind 0.7.1+** için resmi Türkçe arayüz ([PR #1396](https://github.com/Revivedx/SavageWindRecomp/pull/1396)) içerir.

---

## Hemen İndir

> **Dikkat:** Yeşil **Code → Download ZIP** veya **Source code** dosyalarını indirmeyin. Size uygun satıra tıklayın:

| Nasıl Oynuyorsun? | İndirme Linki | Durum |
| :--- | :--- | :---: |
| **PC, Steam Deck, Linux, El Konsolları** (Savage Wind 0.7.1+ · Oyun 1.9.0) | [**⬇️ PC Türkçe Yama (v1.3.0)**](https://github.com/YusufAlisan53/BotW-SavageWind-Turkce/releases/download/v1.3.0/BotW-1.9.0-SavageWind-PC-Turkce-v1.3.0.zip) | ✅ Tam Uyumlu |
| **SWMM+ / UKMM Mod Yöneticisi** *(Başka modlarla veya tuş ikonu modlarıyla kullananlar)* | [**⬇️ GameBanana (SWMM+ Paketi)**](https://gamebanana.com/mods/753640) | ✅ Çakışmasız Birleştirme |
| **Nintendo Switch & Emülatörler** (Atmosphère, Ryujinx, Yuzu, Eden · Oyun 1.6.0) | [**⬇️ Switch / Emülatör 1.6.0 (v1.3.0)**](https://github.com/YusufAlisan53/BotW-SavageWind-Turkce/releases/download/v1.3.0/BotW-1.6.0-Switch-Emulator-Turkce-v1.3.0.zip) | ✅ Switch'te Test Edildi |

*(Switch / Emülatör 1.9.0 için PC paketini kullanın. 1.9.0 ve 1.6.0 paketlerini birbirinin yerine kurmayın. Cemu Wii U desteklenmez. Tüm sürümler: [Releases](https://github.com/YusufAlisan53/BotW-SavageWind-Turkce/releases/latest))*

---

## Kurulum

### 1. Windows PC & El Konsolları (SWMM+ Kullanmıyorsan)
* **Tek Tıkla (Önerilen):** 1.9.0 ZIP'ini çıkar → `otomatik_kur.bat` çalıştır → `savagewind.exe` seç. Oyun yaması ve Türkçe PC menüsü otomatik kurulur.
* **Manuel:** ZIP'teki `mods\BotW-Turkce-Yama` klasörünü `savagewind.exe` yanındaki `mods` klasörüne at → **Settings → Mods** altından aç. Türkçe PC menüsü de istersen **General → Launch options** kısmına `SAVAGEWIND_MENU_LANG=tr` ekle.
* *(Eski 0.7.0-beta.1 kullanıyorsan Savage Wind'i 0.7.1+ sürümüne güncelle veya arşivdeki v1.2.0 paketini kullan.)*

### 2. SWMM+ / UKMM Kullanıyorsan (Mod Çakışmasını Önler)
> **Türkçe harfler (`ö, ı, ş, ğ`) boş/eksik çıkıyorsa sebebi budur!** SWMM+ içinde kurulu başka bir mod (örneğin Xbox/PS5 tuş ikonu modu) normal `mods` klasöründeki Türkçe fontu ezer.

1. Savage Wind **Settings → Mods** altından eski `BotW-Turkce-Yama` varsa **kapat (OFF)**.
2. Normal GitHub ZIP'i yerine [**GameBanana (SWMM+ Paketi)**](https://gamebanana.com/mods/753640) dosyasını indirip SWMM+ içinden **Install** yap.
3. Öncelik listesinde **BotW Turkce Yama** en altta (en büyük numarada) dursun ve **Deploy**'a bas.
4. SWMM+ tüm fontları ve modları otomatik birleştirir — hem diğer modların hem Türkçe harfler sorunsuz çalışır.

### 3. Steam Deck & Linux
* 1.9.0 ZIP'indeki `mods` klasörünü `~/.local/share/savagewind/` içine at → **Modlar**'dan aç.
* Türkçe PC menüsü için **General → Launch options** kısmına `SAVAGEWIND_MENU_LANG=tr` ekle.

### 4. Nintendo Switch & Emülatörler
* **Gerçek Switch (1.6.0 — Test Edildi ✅):** Save yedeği al, 1.6.0 ZIP'indeki `atmosphere` klasörünü SD kartın ana dizinine at (dil **English**). *(1.9.0 için `mods/BotW-Turkce-Yama/romfs` klasörünü `sdmc:/atmosphere/contents/01007EF00011E000/romfs` içine at.)*
* **Emülatörler (Ryujinx, Yuzu, Eden, Citron):** Oyuna sağ tık → **Mod Klasörünü Aç** → yeni bir klasör açıp ZIP'teki `romfs` klasörünü içine at (dil **English**).

---

## Neden Bu Yama?

* **Ham Makine Çevirisi Değil:** Eski yamaların *"kılık değiştirmiş nimet"*, *"Kalkan Kayışı"* veya *"Klarnet Sahili"* gibi hataları yerine doğal Türkçe (*"şer gibi görünse de şimdilik hayırlı"*, *"Kalkan Sörfü"*, *"Clarnet Sahili"*).
* **Her Karakter Kendi Ağzıyla Konuşur:** Zelda ve Impa'nın kraliyet dilinden Gerudo sözcüklerine (*Sav'otta, vai, voe*), Goronların *"goro"* ağzından Ozan Kass'ın kafiyeli şarkılarına ve Kum Foku esprilerine kadar her bölge kendi tonunda uyarlandı.
* **Resmi Savage Wind Türkçe Arayüz:** Savage Wind'in kendi başlatıcı ve F1 ayar menüleri de %100 Türkçeleştirilip [PR #1396](https://github.com/Revivedx/SavageWindRecomp/pull/1396) ile **Savage Wind 0.7.1** sürümüne resmi olarak eklendi.
* **Bölge Derdi Yok, Çakışma Yok:** Hem Avrupa (EU) hem Amerika (US) otomatik çalışır, `ResourceSizeTable` dosyasına dokunmaz, gerçek Nintendo Switch'te test edilmiştir.

> **Impa:** *"Hyrule kraliyet ailesinin tarihi, aynı zamanda Felaket Ganon'un da tarihidir; çağlar boyunca süregelen kadim bir şerrin."*
>
> **Frelly (Kum Foku Kiralama):** *"Vasaaq! Uçsuz bucaksız Gerudo Çölü'nü aşacaksan, kum foku şart! Almayan fok pişman olur!"*

---

<details>
<summary><strong>Geliştiriciler İçin (Kaynaktan Derleme, BotwTr & Depo Yapısı)</strong></summary>

<br>

Bu depo Nintendo'ya ait telifli ikili oyun dosyaları barındırmaz. Yalnızca özgün Türkçe çeviri JSON veritabanı, açık kaynak `.NET 10 / C#` derleyici (`BotwTr`, MIT), xUnit testleri ve sözlük/üslup rehberleri yer alır.

* `metin/tr/` — 1.060 dosyalık %100 Türkçe çeviri veritabanı (JSON)
* `sozluk/` — Ortak terminoloji sözlüğü (`glossary.json`) ve üslup rehberleri
* `araclar/BotwTr/` — Açık kaynak .NET 10 / C# `Yaz0 + SARC + MSBT + RSTB` derleyici ve QA aracı
* `araclar/BotwTr.Tests/` — xUnit birim testleri (GitHub Actions CI)
* `ceviri_raporu.md` — Detaylı kategori ve bölge raporu

Kaynaktan derlemek için `kurulum.bat` çalıştırabilir veya `araclar/bin/BotwTr.exe build "Bootup_EUen.pack" "metin/tr" "cikti" --ignore-missing` komutunu kullanabilirsiniz. Testler: `dotnet test araclar/BotwTr.Tests`.

</details>

---

## Emeği Geçenler ve İletişim

- **Türkçe Yerelleştirme & Proje Geliştiricisi:** **Yusuf Talha Alişan**
- **GitHub:** [github.com/YusufAlisan53](https://github.com/YusufAlisan53)
- **X (Twitter):** [x.com/benyudufbey](https://x.com/benyudufbey)

> **İletişime Geçmeden Önce Lütfen Okuyun**
>
> Bu proje yalnızca **Türkçe yerelleştirme** çalışmasıdır; Savage Wind PC portunun geliştiricisi değilim. Yama günceldir ve resmi sürüm üzerinde sorunsuz çalışmaktadır.
>
> - ❌ **Destek Verilmeyen Konular:** Üçüncü parti sitelerden indirilen eski/hazır (repack) Savage Wind sürümleri, oyun dosyası temini ve genel Savage Wind kurulum sorunları için lütfen iletişime geçmeyin. Kurulum adımları yukarıda açıkça belirtilmiştir; port kaynaklı sorunlar için Savage Wind'in kendi topluluğuna başvurun.
> - ✅ **Yama Desteği & Geri Bildirim:** Çeviri hatası, yazım yanlışı, metin taşması veya doğrudan yamadan kaynaklanan takılma/gecikme gibi sorunlar için [GitHub Issues](https://github.com/YusufAlisan53/BotW-SavageWind-Turkce/issues) üzerinden ya da yukarıdaki hesaplardan ulaşabilirsiniz; memnuniyetle yardımcı olurum.

*Bu projedeki özgün Türkçe çeviri metinleri, sözlük ve rehberler **[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.tr)**, `BotwTr` araç kodları ise **MIT Lisansı** ile korunmaktadır ([LICENSE](LICENSE)). The Legend of Zelda: Breath of the Wild, Nintendo'nun tescilli markasıdır.*
