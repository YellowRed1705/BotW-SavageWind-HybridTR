# BotW-SavageWind-HybridTR

**The Legend of Zelda: Breath of the Wild – Savage Wind Hybrid Türkçe Yama**

Bu beta yalnızca **Windows Savage Wind standalone** kurulumunu destekler. SWMM+ / UKMM dışa aktarım arayüzü ve kodu kaldırılmıştır.

## Akıllı Savage Wind bulucu

Bulucu adayları şu kaynaklardan toplar:

1. RecompLauncher `%APPDATA%\com.recomplauncher.app\library.json`: varsayılan `library_dir`, ek `library_dirs` ve kayıtlı oyunların `path` / `exe` bilgileri.
2. Windows kayıt defterindeki `App Paths\savagewind.exe` kayıtları.
3. Kullanıcının ve ortak Masaüstü / Başlat Menüsü kısayolları.
4. `C:\Recomp Library`, diğer Recomp Library yolları, kullanıcı klasörleri ve yaygın `Games`, `Game`, `Emulation`, `Portable`, `Downloads`, `Tools`, `XboxGames` dizinleri.
5. Varsayılan Steam kurulumları, kayıt defterinde belirtilen Steam konumları ve `libraryfolders.vdf` içindeki ek Steam kitaplıkları.

Tüm diskleri baştan sona taramaz. Arama derinlik ve klasör sayısıyla sınırlandırılır; Windows sistem klasörleri ve bağlantı noktaları atlanır. Her aday `savagewind.exe`, `extracted\exefs\main`, `extracted\romfs\Pack\Bootup_EUen.pack` ve `ResourceSizeTable.product.srsizetable` ile doğrulanır. Birden fazla geçerli kurulum bulunursa puanlanmış adaylar kullanıcıya sunulur.

## Arayüz

- Daha büyük yazılar, alanlar ve düğmeler; sade kart yerleşimi.
- Büyük ekranlarda işlem günlüğü kalan dikey alanı kullanır; küçük pencerelerde sayfa dikey kaydırılır.
- Düğmeler, metin kutuları, açılır listeler ve ilerleme göstergesi koyu temaya göre özel renklendirilir; sistemin beyaz kontrol yüzeylerine beyaz metin basılmaz.
- Özgün, altın “B” BOTW temalı simge EXE'ye ve Başlat Menüsü kısayoluna gömülür.
- SavageWind arayüz dili ile kurulum aracı dili ayrı ayarlanır.

## Kurulum işlevleri

- Orijinal Türkçe ve Hibrit Türkçe modlarını Savage Wind klasörüne kurar; iki mod da kendi Türkçe fontlarını taşır.
- Önceki mod klasörlerini, `mods.txt` dosyasını ve SavageWind arayüz dilini yedekler.
- Hibrit modu `mods.txt` içinde en yüksek önceliğe alır; diğer mod kayıtlarını korur.
- Son kurulumu geri alma / önceki modları geri yükleme seçeneği sunar.
- Kurulumdan sonra Başlat Menüsü kısayolu oluşturur ve Oyunu Başlat düğmesi sunar.

## Derleme ve güncelleme

Windows üzerinde .NET 10 SDK gerekir. Publisher bu SDK'yı WinGet ile kurabilir. Son kullanıcı EXE'si self-contained, tek dosya ve çevrimdışı kurulum içindir. Uygulama açılışta beta güncellemesini kontrol eder; yeni EXE ve SHA-256 doğrulanır.

**Hedef sürüm:** `v0.1.0-beta.4`
