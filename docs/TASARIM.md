# Oyun Tasarım Dokümanı: PRİZMA: Renk Kulesi

## Özet
| | |
|---|---|
| Tür | 2D dikey platform / beceri |
| Platform | Windows (Unity 6000.7.1f1) |
| Oturum süresi | ~2 dakika |
| Hedef | Süre bitmeden kulenin tepesindeki prizmaya ulaşmak, en yüksek skoru yapmak |

## Temel döngü
1. Yukarıdaki platformun rengine bak → **rengini ona çevir** → zıpla.
2. Düşen damlaya bak → rengi tutuyorsa yakala (+puan, +boya), tutmuyorsa ya ondan kaç ya da rengini değiştir.
3. Yol yoksa ya da testere varsa → **boya topu at**: platformu kendi rengine boya, testereyi yok et.
4. Kristallerle süre kazan, bayraklarla kontrol noktası al. Prizmaya ulaşınca kalan süre bonus olur.

Ana gerilim: **platform için doğru renk ≠ damla için doğru renk.** Oyuncu sık sık iki hedeften birini seçmek
zorunda kalır.

## Renk kuralları
| Platform rengi | Oyuncu aynı renkse | Oyuncu farklı renkse |
|---|---|---|
| Kırmızı / Yeşil / Mavi | Katı (basılır) | Hayalet (içinden düşülür, %25 opak) |
| Nötr (beyaz) | Katı | Katı |

Platformlar **tek yönlüdür** (`PlatformEffector2D`): renk ne olursa olsun alttan geçilir.

## Sayısal ayarlar
| Parametre | Değer | Gerekçe |
|---|---|---|
| Yerçekimi ölçeği (oyuncu) | 3 | Daha "sıkı", hızlı düşen bir his |
| Zıplama impulsu | 12 | Kalkış hızı 12 b/sn → tepe yüksekliği `12² / (2·9,81·3)` ≈ **2,45 birim** |
| Koşu hızı | 6 b/sn | Havada kalma ~0,8 sn → ~4,9 birim yatay menzil |
| Platform boyutu | 3 × 0,5 birim | 48×8 piksel sprite, 16 PPU |
| Platformlar arası dikey boşluk | 1,6 – 2,1 | Zıplama yüksekliğinin (2,45) altında |
| Yatay adım (merkezden merkeze) | ≤ 4 | Koşu menzilinin altında |
| Jump buffer / coyote time | 0,12 sn / 0,1 sn | Erken basılan zıplamayı kaçırmaz; kenardan düştükten hemen sonra da zıplatır |
| Zıplama pedi | 17 b/sn | ≈ 4,9 birim yükseklik (iki platform atlatır) |
| Başlangıç süresi | 100 sn | 45 platform × ~1,5 sn ≈ 70 sn + hata payı |
| Can / boya | 3 / 5 (en fazla 10) | |
| Damla aralığı | 1,3–2,4 sn → tepede ×0,55 | Zorluk eğrisi |
| Damla hızı | 2,2 → 4,5 b/sn | Zorluk eğrisi |
| Testere olasılığı | 0 → %40 (yüksekliğe göre doğrusal) | İlk 5 platformda testere yok |

## Puan tablosu
| Olay | Puan |
|---|---|
| Rengi tutan damla (Daire / Kare / Üçgen) | +2 / +4 / +6 ve +1 boya |
| Rengi tutmayan damla | −1 / −2 / −3 |
| Testereyi boya topuyla yok etme | +5 |
| Kontrol noktası | +5 |
| Kazanınca kalan her saniye | +10 |
| Skor < 0 | Skor 0'a çekilir, −1 can |

## Kule üretim kuralları (`TowerGenerator`)
1. 45 platform. Her platform bir öncekinin `1,6–2,1` birim üstünde, yatayda `±4` birim kaydırılmış ve ekran
   sınırına (`yarı genişlik − 2`) kırpılmış.
2. Her 10. platform **kontrol noktasıdır**: nötr, boyanamaz, üstünde bayrak var.
3. 3. platformdan sonra %7 olasılıkla platform yerine zıplama pedi.
4. Kalan platformların %15'i nötr, geri kalanı rastgele renkli.
5. 5. platformdan sonra `%40 × ilerleme` olasılıkla testere, yoksa %18 olasılıkla zaman kristali.
6. En tepeye 2 kat geniş nötr platform ve prizma konur. Prizmanın yüksekliği `GameManager`'a bildirilir
   (kule yüzdesi göstergesi için).
7. `seed = 0` ise her oyun farklıdır. Sabit bir seed girilirse hep aynı kule üretilir (test ve sunum için).

## Görsel dil
- Koyu lacivert gece arka planı ve parallax yıldızlar; oyun nesneleri doygun renklerde öne çıkar.
- Renk alan her nesne beyaz çizilir ve `SpriteRenderer.color` ile boyanır; renk her zaman aynı paletten gelir
  (`ColorPalette`).
- Geçilemeyen platformlar yarı saydamdır. Oyuncu "basabileceğim yerler"i bir bakışta görür.
- Hasar sonrası dokunulmazlık süresince oyuncu sprite'ı yanıp söner.
