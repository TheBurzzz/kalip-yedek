# Kalıp Yedek

Gerber AccuMark kalıplarının (`C:\userroot\storage`) ve Gerber ayar klasörlerinin haftalık yedeğini alan küçük Windows programı.

![Kalıp Yedek pencereleri](docs/pencereler.png)

## Ne yapar?

- Her hafta seçtiğin gün ve saatte (ilk ayar: **Cuma 11:58**) sağ altta küçük bir pencere çıkar. **Yedekle**'ye basınca yedek alınır.
- Yedek, harici diskte tarihli bir klasöre alınır. Örneğin `E:\27.11.2026\storage`. Yanında Gerber ayar klasörleri de bulunur: `bprmtbl`, `system`, `csvtools`, `batch`.
- Sadece değişen dosyalar kopyalanır, değişmeyenler önceki yedekten bağlanır (NTFS sabit bağlantı). Buna rağmen her tarihli klasör tek başına tam bir yedektir. Haftalık yedek birkaç dakika sürer ve diskte neredeyse yer kaplamaz.
- Yedek, diskin anlık fotoğrafından (Windows Birim Gölge Kopyası) alınır. Bu yüzden yedek sürerken Gerber'de çalışmaya devam edilebilir.
- Yedek diski takılı değilse pencere bunu söyler. Diski takınca aynı satır yeşile döner: **"Yedek diski takıldı, şimdi yedekleyebilirsin"**. Diskin harfi değişse de diski tanır.
- Yedek bitince pencerede ve Windows bildiriminde **"Diski çıkarabilirsin"** yazar.
- O hafta yedek alınmazsa bilgisayar açılınca sorar.

## Yeni bilgisayara kurulum

1. **[KalipYedek-Kurulum.exe dosyasını indir](https://github.com/TheBurzzz/kalip-yedek/raw/main/KalipYedek-Kurulum.exe)** (her zaman en son sürüm).
2. Dosyaya çift tıkla. Windows "Bilgisayarınız korundu" derse **Ek bilgi → Yine de çalıştır**'a bas. İzin sorunca **Evet** de.
3. Sihirbaz üç şey sorar: **neyi** yedekleyelim, **nereye**, **ne zaman**.
4. Kurulum biter ve masaüstüne **Kalıp Yedek** kısayolu gelir.

Eski yedeklerin bulunduğu diski seçersen yeni bilgisayardaki ilk yedek de kısa sürer.

![Kurulum sihirbazı](docs/sihirbaz.png)

## Güncelleme

Kurulum dosyasını tekrar çalıştırmak gerekmez. Program açılınca GitHub'da yeni sürüm var mı diye bakar. Varsa sağ üstte **Güncelleme var** yazar. Ona basınca program yeni sürümü indirir, doğrular, kendini değiştirir ve yeniden açılır. Ayarlar ve yedekler olduğu gibi kalır. Yedek sürerken güncelleme yapılmaz.

## Yedekten geri yükleme

1. Gerber'i bütün bilgisayarlarda kapat.
2. `E:\<tarih>\storage` klasörünü kopyalayıp `C:\userroot` içine yapıştır. Sadece tek bir müşteri lazımsa `storage\<MÜŞTERİ>` klasörünü `C:\userroot\storage` içine yapıştırman yeterli.
3. Gerekirse ayar klasörlerini (`bprmtbl`, `system`…) de `C:\userroot` içine yapıştır.

Yedek klasöründeki dosyaları orada açıp değiştirme. Değişmeyen dosyalar haftalar arasında ortaktır; değişiklik hepsine yansır. Önce kopyala, sonra kullan.

## Ayarlar

Programın sağ üstündeki **Ayarlar**: neyin yedekleneceği, yedeğin nereye alınacağı (disk ya da klasör) ve hatırlatma günü/saati.

## Kaldırma

`C:\KalipYedek\KalipYedek.exe /kaldir` komutu hatırlatmaları ve kısayolu siler. Yedeklere dokunulmaz.

## Dosyalar

| Ne | Nerede |
|---|---|
| Program | `C:\KalipYedek\KalipYedek.exe` |
| Ayarlar | `C:\KalipYedek\ayarlar.txt` |
| İndirilen güncelleme (geçici) | `C:\KalipYedek\guncelleme\` |
| İş kaydı | `C:\KalipYedek\kayit\` |
| Her yedeğin içinde | `KalipYedek-liste.txt` (dosya listesi), `Kalıp Yedek bilgisi.txt` |

## Derleme

.NET SDK 8 ile `dotnet build -c Release` komutu `bin/Release/net48/KalipYedek.exe` dosyasını üretir. Program .NET Framework 4.8 kullanır, bu da Windows 10/11'de hazır gelir. Zamanlama ve liste mantığının testleri için: `cd test && dotnet run`.

Simge `python3 araclar/simge.py` ile çizilir (Pillow ve Shapely gerekir). Bu komut `simge.ico`, `logo.png` ve `logo_kucuk.png` dosyalarını üretir. Küçük boylarda sade, büyükte dikiş payı çizgili hâli kullanılır.

Yeni sürüm yayınlamak için:

1. `src/Program.cs` (`Surum`) ve `KalipYedek.csproj` (`Version`) içinde sürümü artır.
2. Derle ve exe'yi depo köküne `KalipYedek-Kurulum.exe` adıyla koy.
3. `surum.txt` dosyasını güncelle: `surum`, `boyut` (bayt), `sha256`, `notlar`. Program bu dosyaya bakar; boyut ya da SHA-256 tutmazsa güncellemeyi uygulamaz.

---

Created by Şamil Yeşil
