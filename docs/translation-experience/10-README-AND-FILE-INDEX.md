# Master Experience Pack — Dosya Haritası

Bu paket, yeni oyun yerelleştirme projelerinde Savage Wind HybridTR deneyimini yöntem, güvenlik standardı, QA yaklaşımı ve şablonlar olarak kullanmak için hazırlanmıştır.

## Önerilen okuma sırası

| Sıra | Dosya | Görevi |
|---:|---|---|
| 00 | `00-HowToUseThisExperiencePackForNewTranslationProjects.MD` | Paketi yeni bir projede nasıl kullanacağımızı açıklar. |
| 01 | `01-MASTER-PROMPT.md` | Asistanın ana rolünü ve değişmez çalışma kurallarını tanımlar. |
| 02 | `02-START-HERE.md` | Paket tanıtımı ve içerik haritası. |
| 03 | `03-UNIVERSAL-WORKFLOW.md` | Kaynak keşfinden checkpoint'e kadar proje akışı. |
| 04 | `04-LOCALIZATION-AND-TERMINOLOGY.md` | Dil politikası, terimler, biçimbilim ve metin bütünlüğü. |
| 05 | `05-ENGINEERING-AND-SAFETY.md` | Patch mimarisi, kurulum, yedekleme, rollback ve güvenlik. |
| 06 | `06-QA-AND-RELEASE.md` | Test seviyeleri, kanıtlar ve yayın kapıları. |
| 07 | `07-BOTW-CASE-STUDY.md` | BOTW/Savage Wind projesinden tarihsel vaka ve dersler. |
| 08 | `08-SOURCE-REGISTER-AND-LIMITATIONS.md` | Kaynak envanteri ve doğrulama sınırları. |
| 09 | `09-TEMPLATES/` | Yeni projeye kopyalanıp uyarlanacak şablonlar. |
| 10 | `10-README-AND-FILE-INDEX.md` | Bu dosya; paket haritası. |
| 11 | `11-SHA256SUMS.txt` | Dosya bütünlüğü kontrolü. |

## Şablonların kendi içindeki sırası

1. `09-TEMPLATES/01-PROJECT-INTAKE.md`
2. `09-TEMPLATES/02-DECISION-LOG.md`
3. `09-TEMPLATES/03-TERMINOLOGY-GLOSSARY.json`
4. `09-TEMPLATES/04-QA-CHECKLIST.md`
5. `09-TEMPLATES/05-RELEASE-CHECKLIST.md`
6. `09-TEMPLATES/06-ISSUE-REPORT.md`
7. `09-TEMPLATES/07-CHANGELOG-TEMPLATE.md`

## Önemli kullanım kuralı

Evrensel yöntemleri yeni projeye aktar; BOTW'ye özgü terimleri, label ID'lerini, hash değerlerini, oyun dosyası yollarını, mod yükleme sırasını ve installer davranışlarını yeni kaynaklarda doğrulamadan kopyalama.

Bu paket bir oyun yaması veya oyun dosyası içermez. Yeni proje kendi kaynakları, lisansı ve teknik yapısı üzerinden ayrıca incelenmelidir.