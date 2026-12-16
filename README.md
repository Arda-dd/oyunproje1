# ArtiChef
Unity 6 ile geliştirildi.

[itch.io](https://arda-dd.itch.io/artichef)

[YouTube](...)

## Hikaye

O gün sonunda geldi. Aylarca mutfakta ter döktün, sayısız tabak hazırladın ve ArtiChef yarışmasında finale kadar yükseldin. Şimdi bütün hünerlerini sergileme vakti!

Kurallar basit: 150 saniye içinde ne kadar çok yemek teslim edersen o kadar çok puan alırsın. Domatesleri doğra, çorbayı yakmadan ocaktan al, siparişleri tezgahtan uçur.

Ama o da ne? Tezgahın karşısında seni bir insan değil, bir robot bekliyor! ArtiChef'in kuralları değişmiş: Finalde artık bir yapay zeka aşçıyla yarışıyorsun. 
Üstelik bu robot dürüst oynamıyor. Yüzüne un fırlatıyor, seni donduruyor, ayağının altına yağ döküyor, malzemeni çalıyor, kontrollerini ters çeviriyor, hatta mutfağın ışıklarını söndürüyor.
Ve bilmediğin bir şey daha var: Bu robot farklı. Seninle her yarıştığında seni izliyor, hangi hilenin ne zaman işe yaradığını öğreniyor ve her turda biraz daha akıllanıyor.

Ona karşı şansın var mı?

Daha da önemlisi... **Cesaretin var mı?**

## Oyun Görselleri

- Ana Oyun Ekranı

<img width="1273" height="713" alt="Ekran görüntüsü 2026-12-16 201046" src="https://github.com/user-attachments/assets/32af752e-b151-41c0-89d1-d5fcdb15840c" />

- Rakip Un Attığı Andaki Ekran

<img width="1265" height="704" alt="Ekran görüntüsü 2026-12-16 201101" src="https://github.com/user-attachments/assets/8db1163e-b60b-4097-9275-b10149abab59" />

- Sabotajlar

<img width="477" height="438" alt="Ekran görüntüsü 2026-12-16 201148" src="https://github.com/user-attachments/assets/11625f16-693c-4062-bfc9-93302d1f1b7d" />

- Rakip

<img width="177" height="158" alt="Ekran görüntüsü 2026-12-16 201115" src="https://github.com/user-attachments/assets/db47045b-43eb-4892-ab6c-23bb91b04697" />

- Oyuncu

<img width="212" height="203" alt="Ekran görüntüsü 2026-12-16 201109" src="https://github.com/user-attachments/assets/86cea9e5-c46e-4ec7-aebc-ca2a16f8e3aa" />


## Nasıl Oynanır?

Klasik **WASD** kontrolleriyle karakterine yön verirsin, **E** ile eşyalarla etkileşime girersin, **Esc** ya da **P** ile oyunu duraklatabilirsin. **I** tuşuyla yapay zeka panelini açıp rakibin kararlarını canlı izleyebilirsin. Oyunu tam ekran butonuyla tam ekran oynayabilirsin.

Rakip aşçı senden daha yavaş hareket eder, ama sabotajlarıyla bunu fazlasıyla telafi etmeye çalışır.

Ekranın üstünde o anki sipariş ve sıradaki adım görünür. **Siparişe dikkat et**, yanlış yemeği hazırlarsan emeğin çöpe gider!

- **Salata (10 puan):** domates al → kesme tahtasında doğra → tabağa koy → teslim et
- **Çorba (15 puan):** patates al → tencereye koy → pişir → teslim et. Çorba pişince fazla bekletirsen yanar, yanan çorbayı temizlemen gerekir.

## Yapay Zekalı Rakip

Rakip aşçı, sadece C# ile yazılmış bir DQN modeliyle karar verir. Hiçbir API kullanmaz ve tamamen kullanıcının cihazında çalışır.

- **Ağ:** 27 → 64 → 64 → 8
- **Girdi:** İki tarafın tarif ilerlemesi ve puanı, kalan süre, sabotajlar vb.
- **Öğrenme:** Epsilon-greedy ile keşfeden model her 0,25 saniyede bir karar verir ve oyun oynandıkça eğitilir.
- **Kural tabanlı karar yok:** Hangi aksiyonun çalışacağını yalnızca model seçer.

### AI Aksiyonları

| # | Aksiyon | Etki | Bekleme süresi |
|---|---|---|---|
| 0 | Yemeğe devam | Kendi siparişini hazırlar | – |
| 1 | Un atma | Ekranın 2 sn boyunca un ile kaplanır | 8 sn |
| 2 | Dondurma | 1,2 sn hareket edemezsin | 10 sn |
| 3 | Yağ dökme | Senin tarafına yağ döker, 8 sn yerde kalır; basarsan kayarsın | 12 sn |
| 4 | Malzeme çalma | Elindeki ya da tezgahtaki malzemeni anında yok eder | 9 sn |
| 5 | Bekleme | Hiçbir şey yapmaz | – |
| 6 | Kontrolleri ters çevirme | 2 sn boyunca W aşağı, A sağa götürür | 18 sn |
| 7 | Işıkları söndürme | 3 sn boyunca sadece etrafını görürsün | 15 sn |

### AI Ödül ve Cezaları

| Olay | Ödül / Ceza |
|---|---|
| Kendi yemeğini teslim etmek | +1 |
| Oyuncunun yemek teslim etmesi | −1 |
| Sabotajın işe yaraması | +0,3 |
| Bekleme süresindeki ya da etkisiz bir aksiyon | −0,05 |
| Kendi yemeğini yakmak | −0,5 |
| Turu kazanmak / kaybetmek | +5 / −5 |

### Eğitimli ve Eğitimsiz Mod

Ana menüde hem eğitimli hem de eğitimsiz yapay zeka ile oynayabilirsin. 
İkisi de aynı yapay zeka modelini kullanıyor: Eğitimsiz rakip ilk turlarda rastgele hamleler yapar ve seninle oynadıkça öğrenir, eğitimli rakip ise önceden çalışmış olarak gelir. 
İstersen eğitimsiz modeli sıfırlayıp en baştan öğrenmesini de sağlayabilirsin 😉

- **Eğitimsiz Yapay Zeka ile Başla:** Rakip rastgele ağırlıklarla ve tamamen rastgele kararlarla (ε = 1,0) başlar. Her tur sonunda ε azalır ve rakip öğrendiklerini kullanmaya başlar.
- **Eğitimli Yapay Zeka ile Başla:** Rakip, bot oyuncuya karşı önceden eğitilmiş modelle (ε = 0,1) başlar ve oynadıkça öğrenmeye devam eder.
- **Yapay Zeka İstatistikleri:** Rakibin tur tur nasıl geliştiği kaydedilir. Bu butona tıklayarak nasıl geliştiğini bir grafikle görebilirsin.

Biten her tur tarayıcına kaydedilir. Eğitimli ve eğitimsiz modun ilerlemesi ayrı tutulur, sayfayı yenilesen de kaybolmaz. İstatistik grafiği son 50 turu gösterir.

## Ekip Üyeleri

- **Arda Tınmazoğlu:** DQN çekirdeği ve kayıt altyapısı, mutfak oynanışı ve tur sistemi, rakibin ilk 4 sabotajı ve ödül sistemi, eğitim sahnesi ve modelin eğitilmesi, WebGL.

- **Eray Bal:** Işıkları söndürme aksiyonu, eğitimde yapay zekaya rakip olan kural tabanlı bot oyuncu, karakter, mutfak ve malzeme görselleri ve animasyonları, sesler ve müzik.

- **Ebrar Sude Yılmaz:** Kontrolleri ters çevirme aksiyonu, eğitimsiz/eğitimli mod seçimi ve modelin kaydedilmesi, ana menü, pause menüsü, yapay zeka istatistik ekranı.

## Kaynaklar

Görsel ve seslerin kaynakları ve lisansları:
- [Görseller](Assets/Art/CREDITS.md)
- [Sesler ve müzik](Assets/Resources/Audio/CREDITS.md)
