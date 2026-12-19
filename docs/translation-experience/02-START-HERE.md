# BOTW-SavageWind-HybridTR — Master Experience Pack

**Paket sürümü:** 1.0  
**Hazırlanma tarihi:** 19 Aralık 2026  
**Dil:** Türkçe  
**Amaç:** Savage Wind HybridTR projesinde edinilen yerelleştirme, veri işleme, QA, paketleme, güvenlik, installer, GitHub ve yayınlama deneyimini yeni oyun projelerine aktarılabilir bir çalışma metodolojisine dönüştürmek.

## Bu paketi yeni projede nasıl kullanacaksın?

Dosyaları sırasıyla aç: önce `00-HowToUseThisExperiencePackForNewTranslationProjects.MD`, sonra `01-MASTER-PROMPT.md`; ardından bu başlangıç belgesini ve diğer numaralı rehberleri izle.

1. Bu ZIP'i yeni bir ChatGPT sohbetine yükle; önce `00-HowToUseThisExperiencePackForNewTranslationProjects.MD` dosyasını, sonra `01-MASTER-PROMPT.md` dosyasını oku.
2. Ardından yeni oyunun kaynak dosyalarını, varsa mevcut çevirisini/modunu ve hedeflediğin dil profilini gönder.
3. İlk mesaj olarak şu talimatı kullan:

   > **Bu Master Experience Pack'i baştan sona oku. Evrensel çalışma ilkelerini yeni projeye uygula; BOTW/Savage Wind'e özgü kararları yeni oyuna otomatik taşıma. Önce sağladığım yeni proje dosyalarını salt-okunur incele, kısa bir durum ve risk raporu çıkar, kritik eksikleri belirt ve aşamalı bir yol haritası hazırla. Ben onay vermeden kaynakları değiştirme, çeviri uygulama, kurulum yapma veya yayınlama.**

4. Yeni oyun özelindeki kararlar `09-TEMPLATES/` içindeki şablonlara kaydedilsin.
5. Her önemli iş paketi sonunda yeni, bağımsız ve eksiksiz ZIP checkpoint'i üret.

## Dosyalar

| Sıra | Dosya | Ne işe yarar? |
|---:|---|---|
| 00 | `00-HowToUseThisExperiencePackForNewTranslationProjects.MD` | Yeni projede paketin nasıl kullanılacağını anlatır. |
| 01 | `01-MASTER-PROMPT.md` | Yeni projede asistanın rolünü, değişmez kurallarını ve çalışma şeklini belirler. |
| 02 | `02-START-HERE.md` | Paket tanıtımı ve dosya haritasıdır. |
| 03 | `03-UNIVERSAL-WORKFLOW.md` | Kaynak analizinden release'e kadar aşamalı proje yöntemi. |
| 04 | `04-LOCALIZATION-AND-TERMINOLOGY.md` | Dil politikası, terim sözlüğü, bağlam, biçimbilim ve güvenli metin düzenleme. |
| 05 | `05-ENGINEERING-AND-SAFETY.md` | Dosya güvenliği, mod katmanları, installer, updater, backup/rollback ve yayın güvenliği. |
| 06 | `06-QA-AND-RELEASE.md` | QA kanıt seviyeleri, testler ve yayın kapıları. |
| 07 | `07-BOTW-CASE-STUDY.md` | Savage Wind projesinin tarihçesi, kararları, ölçümleri, hataları ve dersleri. |
| 08 | `08-SOURCE-REGISTER-AND-LIMITATIONS.md` | İncelenen kaynakların envanteri ve paketin sınırları. |
| 09 | `09-TEMPLATES/` | Yeni projeye kopyalanıp uyarlanacak numaralı şablonlar. |
| 10 | `10-README-AND-FILE-INDEX.md` | Paketin tam dosya haritası. |
| 11 | `11-SHA256SUMS.txt` | Dosya bütünlüğü kontrolü. |

Şablon klasöründeki dosyalar da `01`–`07` sırasına göre numaralandırılmıştır.

## Önemli ayrım

Bu paket bir BOTW oyun yaması değildir; yeni oyunlara taşınacak deneyim ve talimat arşividir. Oyun dosyaları, ROM/ROMFS paketleri, derlenmiş Nintendo verisi, kaynak oyuna ait büyük JSON korpusları veya başka bir oyuna ait telifli içerikler pakete dahil edilmemiştir. Yeni proje kendi kaynaklarıyla ayrıca incelenmelidir.

## Temel çalışma felsefesi

**Önce anla. Sonra kararları sabitle. Dar kapsamlı değiştir. Her şeyi doğrula. Geri alınabilir teslim et.**

Bir dosyada değişiklik yapmak, o değişikliğin oyunda doğru göründüğünü kanıtlamaz. Bir ZIP'in açılması da kurulumun veya oyunun çalıştığını kanıtlamaz. Her başarı, kanıtın gerçekten kapsadığı seviyede raporlanmalıdır.