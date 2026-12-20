# Orijinal Türkçe Çeviri Kaynak Raporu

> **Arşiv / kaynak raporu:** Bu belge, orijinal Türkçe metin kaynaklarının önceki derleme ve kalite kontrol sürecini kaydeder. Güncel Savage Wind HybridTR installer sürümünün tek başına test raporu veya güncel kurulum garantisi değildir.

Kaynak rapor tarihi: 1 Aralık 2026

## 1. Orijinal kaynak çalışmasının özeti

- Çevrilebilir dosya: 1.058 / 1.058 (%100)
- Çevrilen satır: 27.741 / 27.741 (%100)
- İngilizce kelime: 397.339 / 397.339 (%100)
- Yazılan Türkçe kelime: 287.407
- Kaynak raporunda kaydedilen QA sonucu: 1.058 dosya, 27.743 çevrilen satır, 0 hata
- Kaynak raporunda kaydedilen final derleme / roundtrip sonucu: `Bootup_EUen.pack` için %100 kayıpsız

Bu sayılar orijinal kaynak raporunun tarihsel kayıtlarıdır. Güncel installer payload'ının, hibrit düzenlemelerin veya her Savage Wind sürümünün yeniden test edildiği anlamına gelmez.

## 2. Kaynak sürüm ve atıf

Orijinal Türkçe yerelleştirme: Yusuf Talha Alişan  
Kaynak depo: https://github.com/YusufAlisan53/BotW-SavageWind-Turkce  
Kaynak sürüm: v1.3.0

Güncel dağıtım oluşturma betiği, upstream kaynak sürümünü sabit commit kimliğiyle doğrular. Dağıtım paketinde orijinal metin kaynağı ve lisans bildirimi ayrı tutulur.

## 3. Güncel HybridTR kapsamı

HybridTR, Windows Savage Wind standalone kurulumunu hedefleyen ayrı bir kurulum ve dağıtım katmanıdır. Orijinal kaynak raporu ile güncel installer testi birbirinden ayrı değerlendirilmelidir.

- Oyun paketleri ve Nintendo oyun verileri son kullanıcı dağıtımına eklenmez.
- Dil modları kurulum sırasında kullanıcının kendi oyun dosyalarından üretilir.
- SWMM+ / UKMM dışa aktarımı mevcut beta kapsamının dışındadır.
- Kurulum aracı, desteklenen işlemlerde geri alma ve yedekleme seçenekleri sunar.

## 4. Sürüm doğrulaması

Güncel installer sürümü, SHA-256 eşliğinde GitHub Releases üzerinden yayımlanır:

https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases

Yayımlanmış beta sürümlerinin gerçek Windows ortamında doğrulanması, bu tarihsel çeviri raporundan ayrı bir QA adımıdır.
