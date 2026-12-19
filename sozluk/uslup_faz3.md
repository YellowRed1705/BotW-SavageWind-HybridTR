# BOTW 1.9.0 — Faz 3 (`EventFlowMsg`) Dünya NPC Diyalogları Üslup ve Lehçe Rehberi

Bu rehber, [glossary.json](file:///C:/games/Zelda/BotwTurkce/sozluk/glossary.json), [uslup.md](file:///C:/games/Zelda/BotwTurkce/sozluk/uslup.md) ve [uslup_faz2.md](file:///C:/games/Zelda/BotwTurkce/sozluk/uslup_faz2.md) kurallarına ek olarak **Faz 3 (`EventFlowMsg` — 641 dosya / 19.425 çevrilebilir satır)** kapsamındaki tüm kasaba, ahır, açık dünya, yan görev, mini oyun, günlük ve tabela metinlerinin edebi ve teknik standartlarını belirler.

---

## 1. Teknik Kurallar ve Diyalog Kutusu Disiplini

1. **Kontrol etiketleri (`{{...}}`):**
   - Her satırdaki `{{...}}` etiketlerinin **sayısı ve içeriği birebir** korunmalıdır (`BotwTr qa` ve `build` etiket farkını hata sayar).
   - **Sayfa sonu (`{{0:4}}`):** Konuşma balonunu yeni sayfaya geçirir. `{{0:4}}` öncesi ve sonrasındaki cümleleri anlam bütünlüğüne göre yerleştir; etiketi silme veya bozma.
   - **Seçenek tetikleyicileri (`{{1:4:...}}`, `{{1:5:...}}`, `{{1:6:...}}`, `{{1:8:...}}`, `{{1:9:...}}`, `{{1:10:...}}`):** Soru cümlesinin **en sonunda** yer alır ve oyuncuya `0000`, `0001` vb. seçenek butonlarını açar. Daima ilgili cümlenin sonunda bırak.
   - **Renk etiketleri (`{{0:3:0000}}...{{0:3:FFFF}}`, `{{0:3:0200}}...{{0:3:FFFF}}`, `{{0:3:0300}}...{{0:3:FFFF}}`):** Kırmızı/mavi/gri vurgulanan ipucu veya eşya adlarını Türkçe çekim ekiyle birlikte tam sarmalayacak şekilde konumlandır (`{{0:3:0000}}Orman Ahırı'nda{{0:3:FFFF}}`). Bazen İngilizcede vurgu etiketi duygu animasyonu (`{{3:1:...}}`) etrafında boş sarmalanmış olabilir; bu durumda orijinal etiket sayısını bozmadan koru.
   - **Boyut etiketleri (`{{0:2:7D00}}...{{0:2:6400}}` büyük yazı, `{{0:2:5000}}...{{0:2:6400}}` fısıltı/küçük yazı):** Bağırma veya kendi kendine mırıldanma kısımlarını sarmalar; açılış ve kapanış sırasını değiştirme.
   - **Dinamik değişkenler (`{{2:3}}`, `{{2:4}}`, `{{2:11:...}}`, `{{2:15:...}}`, `{{2:16:...}}`, `{{2:17:...}}`, `{{2:18:...}}`, `{{2:19:...}}`):** At adı, eşya adı, rupi tutarı, kalan Cucco sayısı veya süre basar. Türkçe cümlede doğal yerine koy; rupi veya adet sayılarından sonra çoğul eki (`-lar/-ler`) getirme (`{{2:18:...}} rupi tutuyor`).

2. **Satır uzunluğu ve kırılım (`\n`):**
   - Diyalog kutusu genişliği sınırlıdır: her görsel satır (`\n` ve `{{0:4}}` arası, etiketler hariç) **en fazla 58 karakter** (ideal **42–50 karakter**) olmalıdır.
   - Orijinalde `\n\n` veya `\n\n\n` ile bırakılan paragraf/sayfa kaydırmaları konuşma balonunun alt satıra akmasını sağlar; bu çoklu `\n` geçişlerini diyalog ritmine uygun koru.

3. **Kısa tepki ve seçenek etiketleri (`0000`–`0025`, `near*`, `Terror*`, `NakedPlayer`):**
   - **`0000`, `0001`... (Oyuncu yanıt butonları):** Çok kısa ve net olmalıdır (~20–28 karakteri geçmemeli). Standart karşılıklar:
     - `Good-bye.` / `Bye.` → `Hoşça kal.` / `Görüşürüz.`
     - `Never mind.` → `Boş ver.`
     - `I'll take it!` / `I'll buy!` → `Alıyorum!` / `Satın alacağım!`
     - `Who are you?` → `Sen kimsin?` (resmi/yaşlı NPC ise `Siz kimsiniz?`)
   - **`near00`, `Near` (Yakından geçerken konuşma baloncuğu):** Kısa, tek bakışta okunur ünlem veya mırıldanma (`Hımm...`, `Gel vatandaş geeel!`, `Ne yapacağım ben?`).
   - **`TerrorSword`, `TerrorArrow`, `TerrorBomb`, `TerrorExplosion`, `TerrorFire`:** Link silah salladığında veya bomba çıkardığında verilen ani korku/uyarı tepkileri (`İndir şunu!`, `Tehlikeli o!`, `Ne yapıyorsun?!`, `İmdaaat!`). Karakterin kişiliğine uygun çevir (ör. bir savaşçı sert uyarır, bir çocuk korkar, Purah meraklanır).
   - **`NakedPlayer`:** Link iç çamaşırıyla dolaşırken NPC'lerin verdiği şaşkın/esprili tepkilerdir; karakterin mizacına uygun doğal Türkçe kullan.

4. **Font ve özel sembol kuralları (`Normal_00.bffnt`):**
   - Güvenli semboller: `★`, `☆`, `♪`, `♥`, `♦`, `♠`, `♣`, `♀`, `♂`, `→` fontta **mevcuttur** (`♪Şalaka lala!♪`, `★☆☆☆☆`).
   - **KRİTİK (`◆` → `♦`):** İngilizce metinde geçen `◆` (`U+25C6`, Gerudo Gizli Kulübü parolası `GSC◆`) fontta **yoktur**; Faz 1 görev günlüğüyle (`QL_Gerudo_Ch_SecretClub`) %100 uyum için her zaman **`♦` (`U+2666`)** kullan (`GSC♦`).
   - Yasak karakterler: `…` yerine `...`, `’`/`‘` yerine `'`, `“`/`”` yerine `"`, `&` yerine `ve`, `û` yerine `u` kullan. `<`, `>`, `_`, `^` karakterleri `Normal_00.bffnt` içinde bulunmadığından asla kullanma.
   - İçinde Japonca karakterler (`\u3040-\u30FF`, `\u4E00-\u9FFF`) bulunan kullanılmayan geliştirici satırlarını (`IsSkippable`) çevirmeden bırak (`tr` alanı ekleme).

---

## 2. Irk, Bölge ve Karakter Bazlı Üslup Rehberi

### A. Gerudo Kasabası ve Çölü (`G05`)
- **Gerudo dili kelimeleri AYNEN KORUNUR:** Oyunda NPC'ler bu sözcükleri Link'e bizzat öğretir ve açıklar. Asla Türkçeye çevirme; Türkçe ek geldiğinde kesme işaretiyle ayır (`vai'yiz`, `bir voe'nun`, `vaba'm`):
  - `Sav'otta` (günaydın), `Sav'aaq` (iyi günler), `Sav'saaba` (iyi akşamlar), `Sav'orq` (güle güle / hoşça kal)
  - `Sarqso` (teşekkürler), `Vasaaq` (hoş geldin)
  - `Vai` (kadın / kız), `Voe` (erkek — *Not: Yalnızca zırh seti adı `Çöl Savaşçısı` olarak çevrilmiştir; diyalog içi Gerudo kelimesi `voe` olarak kalır!*), `Vaba` (büyükanne / nine)
- **Karakter tonları:**
  - **Şef Riju & Buliara:** Riju genç yaşına rağmen vakur, nazik ve sorumluluk sahibi; günlüğünde (`RougeDiary`) ise içten ve kum foku Patricia'ya düşkün. Buliara sert, koruyucu ve resmi.
  - **Gerudo savaşçıları ve esnafı:** Özgüvenli, doğrudan, gururlu ama sıcakkanlı.
  - **Gizli Kulüp Parolası (`Gerudo_Ch_SecretClub`, `Npc_OasisMilk_A`):** Parola harfleri seçenek mekaniği gereği **`G` - `S` - `C` - `♦`** olarak kalır. `Npc_OasisMilk_A` içinde `GSC♦` açılımı anlatılırken *"Gerudo Secret Club, yani Gerudo Gizli Kulübü — baş harfleri GSC!"* şeklinde bağla ki hem bulmaca hem Türkçe anlam kusursuz işlesin.
  - **Sabit mekan/içecek adları:** `Noble Pursuit` → **Asil Tutku**, `Fashion Passion` → **Moda Tutkusu**, `Gerudo Secret Club` → **Gerudo Gizli Kulübü**, `Sand Seal` → **Kum Foku**.

### B. Goron Şehri ve Ölüm Dağı (`G04`)
- **`goro` sözü korunur:** Goronların cümle sonu/ortası alışkanlığı olan `goro` Faz 1 ara sahneleriyle uyumlu biçimde aynen korunur (`Başardık, goro!`, `Hava bugün de cayır cayır, goro!`).
- **Hitap ve ton:** İri kıyım, neşeli, açık sözlü madenci/esnaf ağzı. `brother` → **kardeşim** (veya madenciler arasında duruma göre **birader**), `Boss` (Bludo) → **Patron**.
- **Yunobo:** Biraz çekingen ama iyi kalpli, saygılı ve hevesli; Daruk'tan söz ederken hayranlık dolu.
- **Sabit dükkan adları (`Reference.json`):** `Goron Gusto Shop` → **Goron Lezzet Dükkanı**, `Ripped and Shredded` → **Sert ve Sağlam**, `Rollin' Inn` → **Yuvarlanan Han**, `Protein Palace` → **Protein Sarayı**.

### C. Zora Diyarı ve Lanayru (`G03`)
- **Yaşlı Zoralar, Kral Dorephan ve Muzu:** Asil, zarif, edebi ve tarihsel ağırlığı olan bir üslup. Muzu başta Hylianlara kırgın ve mesafeli (*siz* veya sert hitap), Mipha'nın zırhı gösterildikten sonra saygılı ve mahcup.
- **Prens Sidon:** Coşkulu, karizmatik, sarsılmaz bir iyimserlik ve dostlukla konuşur (*"Harikasın dostum!"*, *"İşte benim tanıdığım Link!"*, **sen** hitabı).
- **Sabit dükkan adları:** `Coral Reef` → **Mercan Resifi**, `Seabed Inn` → **Deniz Yatağı Hanı**, `The Hammerhead` → **Çekiçbaş**.

### D. Rito Köyü, Hebra ve Korok Ormanı (`G06`)
- **Rito halkı (Kaneli, Teba, Saki, Harth, Misa):**
  - Yaşlı Bilge Kaneli: Babacan, bilge, hafif dalgın (`Hoo-hoo` baykuş ünlemleri → `Hu-huu` veya `Huu`).
  - Teba: Az konuşan, ciddi, gözü pek savaşçı; Link'in yeteneğini gördükten sonra saygı duyan yoldaş tonu.
  - Dükkanlar: `Slippery Falcon` → **Kıvrak Şahin**, `Brazen Beak` → **Cesur Gaga**, `Swallow's Roost` → **Kırlangıç Yuvası**, `Misa's Recipe Book` → **Misa'nın Tarif Kitabı**.
- **Koroklar ve Hestu (`OldKorok`, `Npc_kokiri*`, `KorokMini*`):**
  - Masalsı, neşeli, çocuksu ve sevimli bir dil (**Bay Kahraman!** / **Bay Kılıçlı!** — `Mr. Hero!`).
  - `Yahaha! You found me!` → **Yahaha! Beni buldun!**
  - `Twee hee!` → **Kih kih!**; `Buh-bye!` → **Bay baaay!**
  - **Hestu:** Coşkulu, müzikli, marakas sevdalısı; `♪Shalaka lala!♪` / `Shakala!` ünlemleri **♪Şalaka lala!♪** / **Şakala!** (veya `Shalaka`) olarak ritmik korunur; Büyük Deku Ağacı'na `Grandpa` dediğinde **Dedecik** / **Büyükbaba**.
  - Dükkanlar: `Great Deku Tree's Navel` → **Büyük Deku Ağacı'nın Göbeği**, `Spore Store` → **Spor Dükkanı**, `General Shoppe` → **Genel Dükkan**.

### E. Kakariko Köyü, Sheikah ve Kadim Laboratuvarlar (`G01`)
- **Impa:** Bilge, vakur, kadim masal anlatıcısı ağırlığında (**sen** hitabı; Link'i yüz yıldır bekleyen dost/rehber).
- **Paya:** Çok utangaç, nazik, heyecanlandığında kekeleyen veya cümlesini toparlamaya çalışan saygılı üslup (`Usta Link` / `Efendi Link` — Faz 1'deki hitabıyla tutarlı: **Efendi Link** veya saygılı **siz/sen** tutarlılığı).
- **Purah & Symin & Robbie (`Npc_Ancient*`):**
  - **Purah:** Çocuk bedeninde dahi bilim insanı; enerjik, şakacı, muzip. İmza sözü `Snap!` → **Şipşak!** (`Çektim, şak!♪`).
  - **Robbie:** Rock yıldızı edalı eksantrik mucit; kadim fırını **Cherry**'ye aşık gibi konuşur, heyecanlı ünlemler kullanır.
  - **Sabit terimler:** `Blue Flame` → **Mavi Alev**, `Ancient Furnace` → **Kadim Ocak**, `Guidance Stone` → **Rehber Taşı**, `Ancient Soldier Gear` → **Kadim Asker Teçhizatı**.

### F. Hateno, Lurelin ve Tarrey Kasabası (`G02`)
- **Bolson, Hudson ve Karson (`Bolson İnşaat`):**
  - **Bolson:** Renkli, teatral, ritmik, özgüvenli ustabaşı; `Bolson Construction` → **Bolson İnşaat**.
  - **Hudson:** Az ve öz konuşan, iş odaklı, dürüst emekçi (`Tarrey Kasabası` kurucusu).
- **Sayge (`Kochi Boya Dükkanı`):** Sanatsal, renk tutkunu, coşkulu esnaf.
- **Lurelin Köyü (`Npc_SouthernVillage*`, `Uotori*`):** Sıcak sahil kasabası insanları; balıkçılar, kumarbaz Cloyne, rahat ve samimi konuşma dili.
- **Dükkanlar:** `East Wind` → **Doğu Rüzgarı**, `Ventest Clothing` → **Ventest Giyim**, `Ton Pu Inn` → **Ton Pu Hanı**, `Kochi Dye Shop` → **Kochi Boya Dükkanı**, `Rhondson Armor` → **Rhondson Zırh**, `Ore and More` → **Cevher ve Daha Fazlası**.

### G. Ahırlar, Özel Tüccarlar, Büyük Periler, Malanya ve Kass (`G07`)
- **Beedle (`Npc_TripMaster*`):** Aşırı hevesli seyyar satıcı; üçüncü tekil kişiyle kendinden bahsettiği yerlerde (*"Beedle gergedan böceklerine bayılııır!"*) bu sevimli üslubu koru; gergedan böceğini vermediğinde kendi kendine fısıldadığı sinsi planlarını küçük yazı etiketleri içinde komik ve doğal aktar.
- **Kilton (`Npc_MamonoShop`):** Tuhaf, gotik ama zararsız canavar hayranı. Dükkanı **Diş ve Kemik** (`Fang and Bone`), özel para birimi **Mon** (`Mon`), malzemeleri **Canavar Parçaları** / **Canavar Özü**.
- **Büyük Periler (`Npc_DressFairy*`) ve At Tanrısı Malanya (`HorseGod001`):**
  - Büyük Periler: Gösterişli, işveli, sevecen abla/peri edası (*"tatlı çocuk"*, *"ufaklık"*).
  - Malanya: İlk başta korkutucu bir ilah gibi konuşup ardından esprili ve atlara düşkün bir koruyucuya dönüşür.
- **Ozan Kass (`Npc_Musician*`) ve Ressam Pikango (`NPC_artist*`):**
  - **Kass:** Nazik, bilge ve şairane. Şarkı ve bilmecelerinde **ölçülü, kafiyeli veya ahenkli mısralar** kur; ancak tapınak bilmecesindeki **mekanik ipucunu** (*"iki mızrak"*, *"kanlı ay doğduğunda"*, *"taçlı canavar"* vb.) asla belirsizleştirme!
  - **Pikango:** Nazik gezgin ressam; anı noktalarını tarif ederken yön ve coğrafi yer adlarını (`LocationMarker` ile uyumlu) net ver.
- **Traysi ve Söylenti Dergileri (`TwnObj_UmayadoBook*`, `TreasureHunt*`):** Magazin/dedikodu köşesi tadında akıcı, merak uyandırıcı dil; sonunda `Traysi'nin Tavsiyesi: ★☆☆☆☆` biçimini koru.

### H. Açık Dünya Yolcuları, Yiga Klanı ve Günlükler (`G08`, `G09`, `G10`)
- **Yol Gezginleri (`Npc_Road*`, `Npc_Attacked*`):** Doğal, canlı Anadolu/Türkçe yol sohbeti tadında akıcı günlük dil (aşırı yerel şiveye kaçmadan sıcak ve inandırıcı). İpuçları ve yön tarifleri açık olmalı.
- **Yiga Klanı (`Npc_Assassin*`):** İlk başta sıradan gezgin/falcı/muz satıcısı kılığında sinsi ya da tuhaf konuşur; kimliğini açık ettiğinde fanatik, abartılı ve komik-kötü (*"Usta Kohga adına canını alacağım!"*, *"Efendi Ganon'a kurban olacaksın!"*).
- **Kral Rhoam / Yaşlı Adam (`Npc_King*`, `Obj_DiaryKing*`):** Yaşlı Adam kılığındayken bilge, muzip, hafif gizemli (`Ho ho ho!`); günlüğünde ise vakur ve pişmanlık taşıyan bir baba/kral.
- **Kraliyet Kalesi ve Misko Günlükleri (`TwnObj_HyruleCastleBook*`, `Obj_Diary_touzoku*`):** Kale kitapları edebi/tarihi kayıt dilinde; haydut Misko'nun bilmeceleri ise hazine yerini şaşmaz biçimde tarif eden gizemli notlar halinde çevrilir.

---

## 3. Faz 3 Bölge ve Paket Planı (10 Dengeli Grup — 641 Dosya / 19.425 Satır)

Aynı karakterin hem konuşma dosyaları hem de günlük/kitap kayıtları aynı grupta toplanarak tam üslup bütünlüğü sağlanmıştır:

| Grup | Bölge / Kapsam | Dosya | Dolu | Satır |
| :--- | :--- | ---: | ---: | ---: |
| **G01** | Sheikah, Kakariko Köyü ve Kadim Teknoloji Laboratuvarları (Impa, Paya, Purah, Robbie + günlükler) | 41 | 41 | 1.814 |
| **G02** | Hateno Köyü, Lurelin Köyü ve Tarrey Kasabası (Bolson, Hudson, Kochi Boya + görevler) | 62 | 62 | 2.123 |
| **G03** | Zora Diyarı ve Lanayru (Sidon, Kral Dorephan, Zora anıtları ve görevleri) | 40 | 40 | 1.597 |
| **G04** | Goron Şehri ve Ölüm Dağı (Yunobo, Bludo, Goron madencileri ve dayanıklılık sınavları) | 40 | 40 | 1.414 |
| **G05** | Gerudo Kasabası, Kara Kara Pazarı ve Gerudo Çölü (Riju, Buliara, Gizli Kulüp, Kum Foku yarışı + günlükler) | 104 | 104 | 2.851 |
| **G06** | Rito Köyü, Hebra Dağları ve Korok Ormanı (Teba, Kaneli, Hestu, Büyük Deku Ağacı, Korok sınavları) | 58 | 58 | 1.733 |
| **G07** | Ahırlar, Atlar, Malanya, Beedle, Kilton, Büyük Periler, Ozan Kass, Pikango ve Söylenti Dergileri | 129 | 125 | 2.461 |
| **G08** | Açık Dünya Yol Gezginleri (`Npc_Road_001` – `Npc_Road_044`) | 44 | 44 | 2.399 |
| **G09** | Yaşlı Adam (Kral Rhoam), Yiga Suikastçıları, Saldırıya Uğrayan Yolcular ve Bölge NPC'leri | 67 | 66 | 1.839 |
| **G10** | Mini Oyunlar, Dünya/Tapınak Görevleri, Hyrule Kalesi & Misko Kitapları ve Tabelalar | 56 | 50 | 1.194 |
| **TOPLAM** | **Tüm `EventFlowMsg`** | **641** | **630** | **19.425** |
