# BOTW 1.9.0 Türkçe Yerelleştirme Rehberi

Bu rehber, *The Legend of Zelda: Breath of the Wild* (1.9.0 / Savage Wind) Türkçe yamasının baştan sona tutarlı, akıcı ve oyunun özgün atmosferine yakışır biçimde çevrilmesi için uyulacak kuralları tanımlar.

---

## 1. Genel Ton ve Doğallık
- İngilizce cümle dizimini birebir kopyalamak (*"kılık değiştirmiş bir nimet"*, *"sana yabancıymışım gibi"*) yerine doğrudan doğal ve duru Türkçe cümleler kur.
- **Karakter ve sahne tonu:**
  - **Impa, Kral Rhoam, Prenses Zelda, Büyük Deku Ağacı, Keşişler (Monks):** Ağırbaşlı, masalsı ve destansı bir dil kullan.
  - **Köylüler, gezginler, tüccarlar (Beedle, Kilton, Bolson vb.):** Sıcak, canlı ve günlük konuşma dili kullan.
  - **Sistem, menü, ipuçları ve eşya adları:** Kısa, net ve doğrudan ifadeler kullan (harita veya rün arayüzünde sığmayan uzun terimleri anlaşılır biçimde kısalt).

### Örnekler (Böyle değil → Böyle)
| İngilizce | Böyle değil | Böyle |
| :--- | :--- | :--- |
| *After you fell...* | *Sen yendikten sonra...* | *Sen yenik düştükten sonra...* |
| *...a blessing in disguise...* | *...kılık değiştirmiş bir nimet...* | *...şer gibi görünse de şimdilik hayırlı...* |
| *Thank Hylia that Mina is safe.* | *Mina güvende olduğun için bu Hylian'a teşekkür et.* | *Tanrıça Hylia'ya şükürler olsun ki Mina güvende.* |
| *Shield Surf* | *Kalkan Kayışı* | *Kalkan Sörfü* |
| *Clarnet Coast* | *Klarnet Sahili* | *Clarnet Sahili* |

## 2. Hitap Tutarlılığı (Sen / Siz)
- **Görev günlüğü (`QuestMsg`), eşya/ansiklopedi açıklamaları (`ActorType`), yükleme ipuçları (`Tips`):** Tek tip üslup koru — ikinci tekil (**sen**) veya doğrudan anlatım kullan. Aynı paragraf içinde asla **sen** ve **siz** karıştırma.
- **NPC diyalogları ve ara sahneler (`EventFlowMsg`, `DemoMsg`):** Karakterin Link ile ilişkisine göre sabit bir hitap seç (yaşlı/resmi figürler veya yabancılar *siz* diyebilir; arkadaşlar ve Şampiyonlar *sen* der) ve konuşma boyunca aynı hitapta kal.

## 3. Kontrol Etiketleri (`{{...}}`) ve Satır Düzeni (`\n`)
- Metinlerdeki `{{...}}` etiketleri ses, bekleme, değişken ve düğme simgesi kodlarıdır. Sayısını ve içeriğini **birebir** koru.
- Renk etiketlerini (`{{0:3:XXXX}}...{{0:3:FFFF}}`) Türkçe karşılığı tam sarmalayacak biçimde yerleştir (ör. `{{0:3:0000}}Kadim Ok{{0:3:FFFF}}`).
- `StaticMsg/CookEffect` içindeki yemek ön eklerinde (`*_Name*`) sondaki boşluğu (`"Canlandırıcı "`) mutlaka koru; aksi halde yemek adıyla bitişir.
- Diyalog ve ara sahnelerde satır uzunluğunu ideal olarak **42–48 karakter** aralığında tut; orijinal `\n` satır sonlarını Türkçeye uygun kırarak metnin diyalog kutusundan taşmasını önle.

## 4. Font Güvenli Yazım ve Türkçe İmla (`Font_EU_190_tr.sbfarc`)
Desteklenmeyen karakterler oyunda kutucuk veya boşluk çıkarır. Özellikle büyük bölge/boss başlıklarını çizen **`Special_00.bffnt`** içinde şapkalı harfler (`â, Â, î, Î`) ve uzun tire (`—`) bulunmadığından tüm metinlerde güvenli ortak karakter setini kullan:
- Üç nokta için `…` yerine düz `...` kullan.
- Kesme ve tırnak için `’`, `‘`, `“`, `”` yerine düz `'` ve `"` kullan.
- `&` yerine `ve` yaz.
- Şapkalı harfler (`â, î, û`) yerine özellikle başlık/bölge/boss adlarında (ve güvenli standart olarak genel metinde) düz `a, i, u` kullan (`Rüzgar`, `hikaye`, `sükunet`).
- Büyük başlıklarda uzun tire (`—`) yerine normal tire (`-`) kullan.
- **Özel adlar ve ekler:** Özel yer/kişi adlarına gelen çekim eklerini kesmeyle ayır (`Hyrule'un`, `Link'e`, `Hateno Köyü'nde`, `İlahi Canavar'ı`); çoğul ve yapım eklerini ayırma (`Hylianlar`, `Sheikahlar`, `Goronlar`, `Gerudolar`). Sıfat yapan `-ki` ve bulunma eki `-de/-da` eklerini her zaman bitişik yaz (`Kakariko Köyü'ndeki`, `Ölüm Dağı'nda`).

## 5. Çevrilmeyecek Alanlar
Aşağıdaki dosya ve satırları çevirmeden bırak (oyun içinde kullanılmaz veya sabit teknik veridir):
- `ActorType/MapConst*`
- `StaticMsg/StaffRoll*`
- `StaticMsg/GrammarArticle`
- `StaticMsg/CharExtraction`
- İçinde Japonca karakterler (`\u3040-\u30FF`, `\u4E00-\u9FFF`) barındıran kullanılmayan `_Desc` alanları

## 6. Faz Haritası (Toplam: 1.096 dosya / 27.741 çevrilebilir satır)
- **Faz 1 — Çekirdek ve Ana Hikaye (422 dosya / 5.111 satır):** `LayoutMsg` (57), `StaticMsg` (15, teknikler hariç), `Tips` (9), `QuestMsg` (169), `DemoMsg` (163), `ShoutMsg` (9).
- **Faz 2 — Eşyalar, Silahlar ve Ansiklopedi (33 dosya / 3.205 satır):** `ActorType` (`MapConst*` hariç). Ayrıntılı silah, zırh, yemek ve düşman isimlendirme kuralları için [uslup_faz2.md](file:///C:/games/Zelda/BotwTurkce/sozluk/uslup_faz2.md) dosyasına bak.
- **Faz 3 — Dünya NPC Diyalogları (641 dosya / 19.425 satır):** `EventFlowMsg` (641). Bölge, ırk, karakter lehçeleri ve 10 paketlik grup planı için [uslup_faz3.md](file:///C:/games/Zelda/BotwTurkce/sozluk/uslup_faz3.md) dosyasına bak.
