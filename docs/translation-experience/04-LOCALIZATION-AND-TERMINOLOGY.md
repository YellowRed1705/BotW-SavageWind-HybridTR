# Localization & Terminology Engineering

## 1. Dil politikası, kategorilerden önce gelir

Hibrit profilin önce kullanıcı hedefinden tarif edilmesi gerekir. “Hikâye Türkçe, isimler İngilizce” genel tanımı aşağıdaki somut veri sınıflarına bağlanmalıdır:

- Narration / story prose
- NPC dialogue / voice subtitle
- Main/side quest title
- Quest description / objective / hint
- Item / weapon / armor / food / recipe
- Actor / NPC / enemy / boss / creature
- Location / region / shrine / dungeon
- Skill / ability / mechanic / status effect
- UI / menu / HUD / system message
- Credits / staff roll / copyright / legal
- Tutorial / loading tips / help text

Her oyunda bu kategorilerin hepsi olmak zorunda değildir. Gerçek schema'ya göre yenisini ekle.

## 2. Term discovery pipeline

1. Tüm source text'i normalize etmeden önce raw snapshot sakla.
2. Ad alanları ve büyük harfli phrase'leri çıkar.
3. Potansiyel canonical isimleri sıralandır.
4. Her adayı bütün occurrence'larıyla kaynak bağlamına bağla.
5. Homonym/ordinary word collision tespit et.
6. Term family (singular/plural/possessive/inflected forms) çıkar.
7. User preference ile canonical source mapping arasındaki farkı kaydet.
8. Onaylı, öneri ve belirsiz durumları ayır.

Otomatik çıkarım nihai karar değildir. Kaynak satırını ve bağlamı görmeden glossarize etme.

## 3. Glossary record schema

Önerilen alanlar:

- `id`
- `source_term`
- `target_term`
- `class`
- `category`
- `source_files`
- `labels`
- `context_note`
- `inflection_policy`
- `case_sensitive`
- `exact_match_only`
- `allowed_forms`
- `blocked_forms`
- `decision_id`
- `status`
- `evidence`
- `updated_at`

Aynı terim her dosyada aynı şekilde ele alınmayabilir. `labels` ve `category` daraltması kullan.

## 4. Exact terminology engine

Kuralın güvenli olması için minimum koşul:

- beklenen source file
- beklenen category/record
- beklenen label/key
- beklenen source string
- beklenen previous target string veya source hash
- exact approved target string
- decision ID

Bir koşul uyuşmazsa patch uygulama. “Kural eşleşmedi ama benzerini buldum” diye substring'e düşme.

### Discovery vs apply

- Discovery: geniş regex, stemming veya tokenization ile aday bulabilir.
- Apply: yalnızca onaylı exact scope ve source precondition ile çalışır.
- QA: forbidden pattern ve residual scan yapabilir; false positive bağlam içinde gözden geçirilir.

## 5. Morphology / Turkish suffix handling

Yeni dile özgü biçimbilim standardı oluştur. Türkçe için:

- ünlü uyumu
- ünsüz benzeşmesi
- özel isim apostrofu
- canonical İngilizce ad + Türkçe çekim eki
- çoğul eki
- tamlama/iyelik eki
- case suffix
- özel adın kendi apostrofu (`Zora's Domain`) ile Türkçe suffix apostrofunun çatışması

ayrı değerlendirilmelidir.

Bir canonical terimin sadece son harfine bakıp suffix üretmek doğru değildir. Telaffuz, Türkçe okunuş tercihi, özel isim kuralı ve kullanıcı örnekleri birlikte düşünülmeli.

### Morphology registry

Her formu `approved`, `proposal`, `blocked` olarak işaretle. Bir kuralın bir terime uygulanması bütün terim ailesinin de onaylandığı anlamına gelmez. Yeni bir biçim açıkça onaylanmadıkça `PENDING_REVIEW` kalmalı.

## 6. Context-sensitive translation

- Terimin diyalogdaki literal anlamı ile item label anlamı aynı olmayabilir.
- NPC voice/tone character-specific olmalı.
- Formal/informal address consistency (sen/siz) konuşma boyunca korunmalı.
- Görev metnini oyun içindeki objective state ile uyumlu yaz.
- Quest prose içinde canonical name korunurken Türkçe case suffix doğru olmalı.
- Özel terimin bir cümle içinde geçtiği yerlerde global phrase replacement yerine record-level review tercih et.

## 7. Compound/generated labels

Final UI label birden çok source field'dan oluşabilir:

- base item name
- effect prefix
- material adjective
- rarity/quality suffix
- actor variant
- plural count
- status string

Yalnızca görünen `_Name` field'ini düzenlemek yeterli olmayabilir. Tüm birleşim grafiğini keşfet. Kaynak field boşluklarını, trailing spaces ve separator'ları koru. En azından gerçek oyunda final composed string örneklerini test et.

BOTW'den alınan somut ders: CookResult `_BaseName` gözden kaçırıldığında yemek adı Türkçe kalabiliyor; CookEffect İngilizceye dönünce yarı Türkçe-yarı İngilizce sonuç oluşuyordu. Yeni oyunda benzer üretim alanlarını keşfetmeden item string dönüşümü yapma.

## 8. Placeholder / tag integrity

Her string için:

- token counts
- token identities
- token order
- nesting/closing pairs
- line breaks
- color wrappers
- variables
- button labels

karşılaştırılır. Bazı formatlarda tag order değişikliği hata olmayabilir; fakat bu ancak compiler semantics ve exact record identity ile kanıtlanır. Sadece uyarı sayısını azaltmak için tag'leri yeniden sıralama.

## 9. Font-safe text

- Font atlası / glyph coverage analiz et.
- Oyunun farklı UI renderer veya font family kullanıp kullanmadığını kontrol et.
- Karakter kısıtlarını metin politikası haline getirirken kaynağını belirt.
- Eksik glyph, fallback font, tofu box ve replacement character testleri yaz.
- Türkçe karakterleri sadece düz ASCII'ye çevirme; kullanıcıya anlam kaybı olur. Yalnızca ilgili font kısıtı gerçekten kanıtlanmışsa güvenli dönüşüm yap.

## 10. UI layout

- Textbox/quest panel/item label line width'leri farklıdır.
- Satır sayısı, line break, overflow, clip, overlap ve scroll alanı test edilmeli.
- Otomatik wrapping oyunun kontrol kodlarını parçalayabilir; format-aware line break kullan.
- Kısa UI label için doğal ve net kelimeler seç; hikâye metniyle aynı uzun cümle üslubunu kullanma.

## 11. Editorial workflow

- Editoryal önerileri ID'lerle sun (Q1, Q2 gibi).
- Kullanıcı yalnızca seçtiklerini onayladıysa yalnızca seçilen kayıtlar uygulanır.
- Onay register'ında eski ve yeni metin, file/label, önceki versiyon, date ve user approval saklanır.
- Onaysız diğer adaylar pending kalır.
- Sonradan bir cümle düzeltildiğinde aynı kayıt içindeki kullanıcı tarafından onaylanmamış komşu cümleleri “iyileştirme” adına değiştirme.
- Her edit sonrası önce/sonra diff ve sentence scope doğrula.

## 12. Negative regression

Pozitif testler beklenen yeni terimi kontrol eder. Negatif testler de en az aynı derecede önemlidir:

- normal Türkçe kelime yanlışlıkla canonical İngilizce terime dönüşmemeli
- credits/staff roll silinmemeli
- puzzle hint alt başlığı kaybolmamalı
- unrelated UI English remain English
- unapproved morphology form uygulanmamalı
- aynı kelimenin başka bağlamdaki kullanımı değişmemeli
- source labels and tag ordering remain preserved

Bu yaklaşım, “istenen şey düzeldi” kadar “istenmeyen şey bozulmadı” sorusunu da cevaplar.