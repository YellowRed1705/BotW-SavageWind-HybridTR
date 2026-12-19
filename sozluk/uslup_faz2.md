# BOTW 1.9.0 — Faz 2 (`ActorType`) Üslup ve İsimlendirme Rehberi

Bu rehber, [glossary.json](file:///C:/games/Zelda/BotwTurkce/sozluk/glossary.json) ve [uslup.md](file:///C:/games/Zelda/BotwTurkce/sozluk/uslup.md) kurallarına ek olarak **Faz 2 (`ActorType` — 30 dolu dosya / 3.205 satır)** içindeki silahlar, zırhlar, eşyalar, yemekler, canlılar, düşmanlar, boss'lar ve NPC adları için kesin standartları belirler.

---

## 1. Genel İlkeler (`_Name`, `_Desc`, `_PictureBook`)
- **Üslup ve hitap:** Eşya açıklamaları (`_Desc`) ve Hyrule Ansiklopedisi kayıtları (`_PictureBook`) sade, akıcı, ansiklopedik bir dille yazılır. Oyuncuya hitap edilen yerlerde her zaman **2. tekil (sen)** kullanılır; asla aynı açıklamada *sen* ve *siz* karıştırılmaz.
- **Tutarlılık:** Aynı nesnenin `_Desc` ve `_PictureBook` metinleri İngilizcede birebir aynıysa Türkçede de birebir aynı çevrilir.
- **Satır düzeni (`\n`):** Envanter ve Ansiklopedi kutuları dardır (~40–46 karakter). Orijinaldeki `\n` satır yapısına yakın, dengeli satır kırılımları kullan; 50 karakteri aşan uzun tek satırlar bırakma.
- **Font güvenliği:** Tüm metinlerde `...`, düz `'`, düz `"`, `ve`, düz `a/i/u`, `-` kullan. Özellikle `SiteBoss`, `LastBoss`, `Dragon` ve `GiantEnemy` `_Name` alanları `Special_00.bffnt` ile çizildiğinden şapkalı harf (`â/î/û`) ve uzun tire (`—`) kesinlikle yasaktır.
- **Yükseltilmiş zırh adları:** Orijinal oyunda seviye yükseltilmiş zırhların adında `+2`, `+3`, `+4` yer almaz (arayüz yıldız gösterir). Tüm seviyelerde temiz, yalın zırh adını kullan (ör. `Şampiyon Tuniği`).
- **Büyük Peri yükseltme cümlesi (tek standart kalıp):**
  - `increased/raised its/their defense by one level.` → `Büyük Peri savunmasını bir seviye artırdı.`
  - `...by two levels.` → `Büyük Peri savunmasını iki seviye artırdı.`
  - `...by three levels.` → `Büyük Peri savunmasını üç seviye artırdı.`
  - `...to the/its maximum level.` → `Büyük Peri savunmasını en üst seviyeye çıkardı.`

---

## 2. Silah, Yay ve Kalkan Aileleri (`Weapon*`)

### Kademe ve Irk Ön Ekleri
| İngilizce Aile | Türkçe Standart | Örnekler |
| :--- | :--- | :--- |
| `Traveler's ...` | **Gezgin ...** | Gezgin Kılıcı, Gezgin Büyük Kılıcı, Gezgin Mızrağı, Gezgin Yayı, Gezgin Kalkanı |
| `Soldier's ...` | **Asker ...** | Asker Geniş Kılıcı, Asker Büyük Kılıcı, Asker Mızrağı, Asker Yayı, Asker Kalkanı |
| `Knight's ...` | **Şövalye ...** | Şövalye Geniş Kılıcı, Şövalye Büyük Kılıcı, Şövalye Baltalı Mızrağı, Şövalye Yayı, Şövalye Kalkanı |
| `Royal ...` | **Kraliyet ...** | Kraliyet Geniş Kılıcı, Kraliyet Büyük Kılıcı, Kraliyet Baltalı Mızrağı, Kraliyet Yayı, Kraliyet Kalkanı |
| `Royal Guard's ...` | **Kraliyet Muhafızı ...** | Kraliyet Muhafızı Kılıcı, Kraliyet Muhafızı Büyük Kılıcı, Kraliyet Muhafızı Mızrağı, Kraliyet Muhafızı Yayı, Kraliyet Muhafızı Kalkanı |
| `Forest Dweller's ...` | **Orman Sakini ...** | Orman Sakini Kılıcı, Orman Sakini Mızrağı, Orman Sakini Yayı, Orman Sakini Kalkanı |
| `Rusty ...` | **Paslı ...** | Paslı Geniş Kılıç, Paslı Büyük Kılıç, Paslı Baltalı Mızrak, Paslı Kalkan |
| `Ancient ...` | **Kadim ...** | Kadim Kısa Kılıç, Kadim Testere Kılıç, Kadim Mızrak, Kadim Yay, Kadim Kalkan, Kadim Savaş Baltası / + / ++ |
| `Guardian ...` | **Muhafız ...** | Muhafız Kılıcı / + / ++, Muhafız Mızrağı / + / ++, Muhafız Kalkanı / + / ++ |
| `Boko / Spiked Boko / Dragonbone Boko` | **Boko / Dikenli Boko / Ejder Kemiği Boko** | Boko Sopası, Dikenli Boko Sopası, Ejder Kemiği Boko Sopası, Boko Kalkanı, Boko Yayı, Boko Mızrağı |
| `Moblin / Spiked Moblin / Dragonbone Moblin` | **Moblin / Dikenli Moblin / Ejder Kemiği Moblin** | Moblin Sopası, Dikenli Moblin Mızrağı, Ejder Kemiği Moblin Sopası |
| `Lizal / Enhanced (Strengthened/Reinforced) / Forked / Steel` | **Lizal / Güçlendirilmiş Lizal / Çatallı Lizal / Çelik Lizal** | Lizal Bumerangı, Çatallı Lizal Bumerangı, Üçlü Lizal Bumerangı, Çelik Lizal Yayı |
| `Lynel / Mighty Lynel / Savage Lynel` | **Lynel / Güçlü Lynel / Vahşi Lynel** | Lynel Kılıcı, Güçlü Lynel Ezicisi, Vahşi Lynel Yayı, Vahşi Lynel Kalkanı |

### Elemental ve Özel/Şampiyon Silahları
- `Flameblade` / `Great Flameblade` / `Flamespear` → **Alev Kılıcı** / **Büyük Alev Kılıcı** / **Alev Mızrağı**
- `Frostblade` / `Great Frostblade` / `Frostspear` → **Buz Kılıcı** / **Büyük Buz Kılıcı** / **Buz Mızrağı**
- `Thunderblade` / `Great Thunderblade` / `Thunderspear` → **Yıldırım Kılıcı** / **Büyük Yıldırım Kılıcı** / **Yıldırım Mızrağı**
- `Fire / Meteor Rod`, `Ice / Blizzard Rod`, `Lightning / Thunderstorm Rod` → **Ateş / Meteor Asası**, **Buz / Tipi Asası**, **Yıldırım / Fırtına Asası**
- `Master Sword` → **Usta Kılıç**, `Bow of Light` → **Işık Yayı**, `One-Hit Obliterator` → **Tek Vuruşluk Yok Edici**, `Hylian Shield` → **Hylian Kalkanı**
- `Lightscale Trident` → **Işık Pullu Üç Dişli Mızrak**, `Ceremonial Trident` → **Tören Üç Dişli Mızrağı**
- `Boulder Breaker` → **Kaya Kırıcı**, `Cobble Crusher` → **Taş Ezen**, `Stone Smasher` → **Kaya Parçalayıcı**
- `Great Eagle Bow` → **Büyük Kartal Yayı**, `Swallow Bow` → **Kırlangıç Yayı**, `Falcon Bow` → **Şahin Yayı**
- `Scimitar of the Seven` → **Yedilerin Palası**, `Daybreaker` → **Şafak Söken**, `Gerudo Scimitar` → **Gerudo Palası**, `Moonlight Scimitar` → **Ay Işığı Palası**
- `Eightfold Blade` / `Longblade` → **Sekiz Katlı Bıçak** / **Sekiz Katlı Uzun Kılıç**, `Edge of Duality` → **İkilik Kılıcı**, `Windcleaver` → **Rüzgaryaran**, `Vicious Sickle` → **Vahşi Orak**, `Demon Carver` → **İblis Biçici**, `Duplex Bow` → **Çift Atışlı Yay**

---

## 3. Zırh Setleri (`ArmorHead`, `ArmorUpper`, `ArmorLower`)
Üç dosya arasında set adları %100 aynı kalır:
- `Old Shirt` / `Well-Worn Trousers` → **Eski Gömlek** / **Eski Pantolon**
- `Champion's Tunic` → **Şampiyon Tuniği**
- `Hylian Hood / Tunic / Trousers` → **Hylian Başlığı / Tuniği / Pantolonu**
- `Soldier's Helm / Armor / Greaves` → **Asker Miğferi / Zırhı / Dizliği**
- `Snowquill Headdress / Tunic / Trousers` → **Kar Tüyü Başlığı / Tuniği / Pantolonu**
- `Desert Voe Headband / Spaulder / Trousers` → **Çöl Savaşçısı Saç Bandı / Omuzluğu / Şalvarı**
- `Gerudo Veil / Top / Sirwal` → **Gerudo Peçesi / Üstü / Şalvarı**
- `Rubber Helm / Armor / Tights` → **Kauçuk Miğferi / Zırhı / Taytı**
- `Flamebreaker Helm / Armor / Boots` → **Alevkıran Miğferi / Zırhı / Çizmesi**
- `Zora Helm / Armor / Greaves` → **Zora Miğferi / Zırhı / Dizliği**
- `Stealth Mask / Chest Guard / Tights` → **Gizlilik Maskesi / Göğüslüğü / Taytı**
- `Climber's Bandanna` / `Climbing Gear` / `Climbing Boots` → **Tırmanış Bandanası** / **Tırmanış Teçhizatı** / **Tırmanış Çizmesi**
- `Barbarian Helm / Armor / Leg Wraps` → **Barbar Miğferi / Zırhı / Dizliği**
- `Radiant Mask / Shirt / Tights` → **Parıldayan Maske / Gömlek / Tayt**
- `Ancient Helm / Cuirass / Greaves` → **Kadim Miğfer / Zırh / Dizlik**
- `Dark Hood / Tunic / Trousers` → **Karanlık Başlık / Tunik / Pantolon**
- `Royal Guard Cap / Uniform / Boots` → **Kraliyet Muhafızı Şapkası / Üniforması / Çizmesi**
- `Phantom Helmet / Armor / Greaves` → **Hayalet Miğferi / Zırhı / Dizliği**
- `Phantom Ganon Skull / Armor / Greaves` → **Hayalet Ganon Kafatası / Zırhı / Dizliği**
- `Fierce Deity Mask / Armor / Boots` → **Hiddetli Tanrı Maskesi / Zırhı / Çizmesi**
- `Vah Ruta / Medoh / Rudania / Naboris Divine Helm` → **Vah Ruta / Medoh / Rudania / Naboris İlahi Miğferi**
- `Cap / Tunic / Trousers of Time / the Wind / Twilight / the Sky / the Hero / the Wild` → **Zaman / Rüzgar / Alacakaranlık / Gök / Kahraman / Vahşi Doğa Başlığı / Tuniği / Pantolonu**
- `Salvager Headwear / Vest / Trousers` → **Dalgıç Başlığı / Yeleği / Pantolonu**
- `Thunder Helm` → **Yıldırım Miğferi**, `Snow Boots` → **Kar Çizmesi**, `Sand Boots` → **Kum Çizmesi**, `Warm Doublet` → **Sıcak Yelek**, `Nintendo Switch Shirt` → **Nintendo Switch Tişörtü**, `Island Lobster Shirt` → **Istakozlu Ada Gömleği**
- Takılar: `Amber/Topaz/Opal Earrings` → **Kehribar/Topaz/Opal Küpeler**, `Ruby/Sapphire/Diamond Circlet` → **Yakut/Safir/Elmas Taç**
- Özel maskeler: `Bokoblin/Moblin/Lizalfos/Lynel/Korok/Majora's/Sheik's Mask` → **Bokoblin/Moblin/Lizalfos/Lynel/Korok Maskesi**, **Majora'nın Maskesi**, **Sheik'in Maskesi**, **Midna'nın Miğferi**, **Zant'ın Miğferi**, **Ravio'nun Başlığı**, **Tingle'ın Başlığı / Gömleği / Taytı**.

---

## 4. Yemekler, İksirler ve Malzemeler (`CookResult`, `Item`, `CapturedActor`)
- **Ön ek uyumu (`{{2:7}}`):** `CookResult.json` içindeki `{{2:7}}` etiketi önüne `StaticMsg/CookEffect.msbt`'deki ön ekleri (`Canlandırıcı `, `Zinde `, `Doyurucu `, `Serinletici `, `Baharatlı `, `Elektrikli `, `Hızlı `, `Güçlü `, `Sağlam `, `Sessiz `, `Yanmaz `) getirir. Her yemek adı bu sıfatların ardından doğal okunacak şekilde yalın ad tamlaması olmalıdır (*Doyurucu Haşlanmış Meyve*, *Baharatlı Et Şiş*, *Hızlı İksir*).
- **Efekt etiketi (`{{2:8}}`):** Yemek açıklamalarının başındaki `{{2:8}}` etiketi daima en başta korunur; ardından tam ve doğal bir Türkçe cümle gelir.
- **Malzeme ön ekleri (`Item.json`):** `Hearty` → **Doyurucu**, `Endura` → **Zinde**, `Stamella/Fleet-Lotus/Swift` → **Hızlı/Çevik**, `Mighty` → **Güçlü**, `Armored/Ironshroom/Fortified` → **Zırhlı/Demir**, `Silent/Stealthfin/Sneaky` → **Sessiz**, `Chillshroom/Cool/Cold/Winterwing` → **Serin/Kış**, `Sunshroom/Warm/Sizzlefin/Summerwing` → **Sıcak/Yaz**, `Zapshroom/Voltfin/Electric/Thunderwing` → **Elektrikli/Yıldırım**, `Fireproof` → **Yanmaz**.
- **Rupiler:** `Green/Blue/Red/Purple/Silver/Gold Rupee` → **Yeşil / Mavi / Kırmızı / Mor / Gümüş / Altın Rupi**.

---

## 5. Düşmanlar, Hayvanlar ve NPC Adları (`Enemy`, `GiantEnemy`, `Guardian`, `Prey`, `NPC`, `DemoNPC`)
- **Renk/kademe ön ekleri (düşmanlar):** `Blue` → **Mavi**, `Black` → **Siyah**, `Silver` → **Gümüş**, `Golden` → **Altın**, `Stal-` (`Stalkoblin`, `Stalmoblin`, `Stalizalfos`, `Stalhorse`) → **İskelet Bokoblin**, **İskelet Moblin**, **İskelet Lizalfos**, **İskelet At** (ancak `Stalnox` sözlük gereği **Stalnox** kalır).
- **Elemental düşmanlar:** `Fire / Ice / Electric` → **Ateş / Buz / Elektrik** (`Ateş Keese'i` yerine kısa **Ateş Keese**, **Buz Chuchu**, **Elektrik Lizalfos**, **Ateş Wizzrobe**, **Meteor Wizzrobe**, **Tipi Wizzrobe**, **Yıldırım Wizzrobe**).
- **Boss'lar ve Ejderhalar:** `glossary.json` ile %100 uyumlu (`Felaket Ganon`, `Karanlık Canavar Ganon`, `Su/Ateş/Rüzgar/Yıldırım Laneti Ganon`, `Dinraal`, `Naydra`, `Farosh`, `Taş Talusu`, `Ateş Talusu`, `Buz Talusu`, `Hinox`, `Stalnox`, `Molduga`, `Molduking`).
- **NPC Adları (`NPC.json`):** Kişi özel adları aynen korunur (`Purah`, `Bolson`, `Beedle`, `Paya`, `Sidon` vb.); unvan ve nesneler Türkçeleştirilir (`Kral Dorephan`, `Kral Rhoam`, `Yaşlı Adam`, `Boynuzlu Heykel`, `Taş Tablet`, `Eski Günlük`, `Purah'ın Günlüğü`, `Kamera Kılavuzu`). Teknik geliştirici isimleri (`Champion demo 663 ... point light`) aynen bırakılır.
