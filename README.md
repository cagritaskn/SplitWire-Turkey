<p align="center">
  <img width="auto" height="128" src="https://github.com/cagritaskn/SplitWire-Turkey/blob/main/src/SplitWireTurkey/Resources/splitwire-logo-128.png">
</p>

# <p align="center"><strong>SplitWire-Turkey</strong></p>

<div align="center">

<strong>Multilingual README (TR/EN/RU/ES)</strong>

[![TR](https://img.shields.io/badge/README-TR-blue.svg)](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/README.md)
[![EN](https://img.shields.io/badge/README-EN-blue.svg)](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/.github/README_EN.md)
[![RU](https://img.shields.io/badge/README-RU-blue.svg)](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/.github/README_RU.md)
[![ES](https://img.shields.io/badge/README-ES-blue.svg)](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/.github/README_ES.md)

[![Build](https://github.com/cagritaskn/SplitWire-Turkey/actions/workflows/build.yml/badge.svg)](https://github.com/cagritaskn/SplitWire-Turkey/actions/workflows/build.yml)
[![Tests](https://github.com/cagritaskn/SplitWire-Turkey/actions/workflows/ci.yml/badge.svg)](https://github.com/cagritaskn/SplitWire-Turkey/actions/workflows/ci.yml)

</div>

# SplitWire-Turkey

**SplitWire-Turkey**, Türkiye'deki internet kullanıcıları için özel olarak tasarlanmış bir DPI aşımı ve tünelleme otomasyonu projesidir. İnternet bağlantı hızınızı etkilemeden kısıt aşımı yapmaya yarayan açık kaynak bir Windows uygulamasıdır. Bu araç, tek bir arayüzden birçok kısıt aşım yöntemini otomatik olarak kurmaya ve yönetmeye yarar. Hizmet kurulumu yaptığı için bilgisayarınızı yeniden başlattığınızda ilgili uygulamalara erişmek için fazladan bir işlem yapmanıza gerek kalmaz. Tamamen açık kaynak kodlu olan bu uygulamanın kaynak kodları repository'de bulunan /src klasörünün içinde mevcuttur.

---

## Videolu Kullanım Rehberi
**Recep Baltaş'ın hazırladığı aşağıdaki videolu rehberden kurulum ve kullanım talimatlarını takip edebilirsiniz:**

<a href="https://www.youtube.com/watch?v=LtwsTy568rw"> <img src="https://img.youtube.com/vi/LtwsTy568rw/maxresdefault.jpg" width="310"> </a> <br> <a href="https://www.youtube.com/watch?v=LtwsTy568rw"> <strong>SplitWire-Turkey Videolu Kullanım Rehberi</strong> </a>

---

# İndirme ve Kurulum 

## Setup Dosyası ile Kurulum (Tavsiye Edilir) [![Download Setup](https://img.shields.io/badge/Download-Setup-blue?logo=windows)](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.9/SplitWire-Turkey-Setup-Windows-1.5.9.exe)
- **[SplitWire-Turkey Setup](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.9/SplitWire-Turkey-Setup-Windows-1.5.9.exe)** kurulum paketini indirip SplitWire-Turkey kurulumunu gerçekleştirin. (SmartScreen "Windows kişisel bilgisayarınızı korudu" uyarısı alırsanız "Ek bilgi" yazısına tıkladıktan sonra "Yine de çalıştır" butonuna tıklayın, virüs taraması ve bu uyarı hakkında bilgi aşağıda verilmiştir)
- **SplitWire-Turkey** uygulamasını açın. 
- Uygulamanın kullanımı için **Kullanım Rehberleri** başlığını takip edin.

## ZIP Dosyası ile Kullanım (Tavsiye Edilmez) [![Download ZIP](https://img.shields.io/badge/Download-ZIP-blue?logo=windows)](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.9/SplitWire-Turkey-ZIP-Windows-1.5.9.zip)
- **[SplitWire-Turkey ZIP](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.9/SplitWire-Turkey-ZIP-Windows-1.5.9.zip)** dosyasını indirerek bir klasöre ayıklayın. 
- ZIP dosyasını ayıkladığınız klasörde bulunan **SplitWire-Turkey.exe** uygulamasını açın. (SmartScreen "Windows kişisel bilgisayarınızı korudu" uyarısı alırsanız "Ek bilgi" yazısına tıkladıktan sonra "Yine de çalıştır" butonuna tıklayın, virüs taraması ve bu uyarı hakkında bilgi aşağıda verilmiştir)
- Uygulamanın kullanımı için **Kullanım Rehberleri** başlığını takip edin.

---

# Kullanım Rehberleri

## WireSock Kullanımı

**Not:** Bu bölümdeki kurulumlar, yalnızca Discord uygulaması için (Eğer tarayıcı tünellemesini aktifleştirdiyseniz tarayıcılar da dahil) çalışır. Bu kurulumları gerçekleştirdikten sonra sisteminizi her yeniden başlatışınızda ilgili yöntem otomatik olarak çalışmaya başlar.

- **WS Standart Kurulum:** WireSock 3.8.2.1 ve ByeDPI-Drover birlikte kurulur; metin kanalları ByeDPI, sesli kanallar WireSock üzerinden tünellenir. (Tarayıcılar için de tünelleme yap seçeneği açık ise internet tarayıcılarında da tünelleme yapılır)

- **WS Alternatif Kurulum:** Yalnızca saf WireSock 3.8.2.1 kurulur (ByeDPI ve Drover olmadan), tüm trafik doğrudan WireSock üzerinden tünellenir. (Tarayıcılar için de tünelleme yap seçeneği açık ise internet tarayıcılarında da tünelleme yapılır)

- **WARP+ anahtarı (isteğe bağlı):** 1.1.1.1 uygulamasındaki WARP+ lisans anahtarınızı girerseniz WireSock/WARP kurulumunda oluşturulan profil bu hesaba bağlanır ve ücretsiz WARP yerine WARP+ kullanılır. Bir hesaba en fazla 5 cihaz bağlanabilir. Boş bırakırsanız ücretsiz WARP kullanılır.

- **Tarayıcılar için de tünelleme yap:** Discord uygulaması yanında; Chrome, Firefox, Opera, OperaGX, Brave, Vivaldi, Zen, Chromium ve Edge gibi popüler internet tarayıcıları için de tünelleme yapılır.

- **WireSock yineleyici kur:** WireSock'u belirli aralıklarla yeniden başlatan WTS görevini oluşturur. Yalnızca sorun yaşarsanız aktifleştirip kurulum yapın. Bu Windows Task Scheduler görevi, WireSock hizmetini belirli aralıklarla yeniden başlatır.

- **Klasör listesini özelleştir:** Discord haricinde bir uygulama için tünelleme yapmak isterseniz bu bölümü kullanabilirsiniz.
  - **Klasör Ekle:** Tünelleyeceğiniz uygulamanın bulunduğu klasörü seçerek listeye ekler.
  - **Listeyi Temizle:** Klasör listesini temizler.
  - **Özel Kurulum:** Hazırladığın klasör listesi için Wgcf ve WireSock kullanarak kurulum yapar.
  - **Özel Config Oluştur:** Hazırladığınız klasör listesi için konfigürasyon dosyası oluşturur.

- **Çıkış:** Programı kapatır.

**Not 2:** Eğer Discord uygulaması Checking for updates… ekranında kalırsa modeminizi kapatıp 15 saniye bekledikten sonra tekrar açın ve ardından bilgisayarınızı yeniden başlatın.

---

## ByeDPI Sayfası Kullanımı 

**Not:** Bu bölümdeki kurulumlar, yalnızca Discord uygulaması için (Eğer tarayıcı tünellemesini aktifleştirdiyseniz tarayıcılar da dahil) çalışır. Bu kurulumları gerçekleştirdikten sonra sisteminizi her yeniden başlatışınızda ilgili yöntem otomatik olarak çalışmaya başlar.

- **ByeDPI Split Tunneling Kurulum:** ByeDPI ve ProxiFyre araçlarını kullanarak yalnızca Discord uygulaması için DPI aşımı gerçekleştirilir. (Tarayıcılar için de tünelleme yap seçeneği açık ise internet tarayıcılarında da DPI aşımı yapılır)

- **Tarayıcılar için de tünelleme yap:** Discord uygulaması yanında; Chrome, Firefox, Opera, OperaGX, Brave, Vivaldi ve Edge gibi popüler internet tarayıcıları için de DPI aşımı yapılır. Tarayıcılar için tünelleme seçeneğini değiştirip tekrar kurulum yapmak için önce ByeDPI' Kaldır butonuna tıklayarak ByeDPI'ı kaldırmalısınız.

- **ByeDPI DLL Kurulum:** ByeDPI ve drover (DLL hijacking yöntemi) kullanılarak **YALNIZCA** Discord uygulaması için DPI aşımı gerçekleştirilir. Bu yöntem yalnızca Discord uygulaması için çalışır, tarayıcılar veya diğer programlar için çalışmaz.

- **ByeDPI'ı Kaldır:** ByeDPI'ı kaldırıp drover dosyalarını siler.

**Not 2:** Eğer Discord uygulaması Checking for updates… ekranında kalırsa modeminizi kapatıp 15 saniye bekledikten sonra tekrar açın ve ardından bilgisayarınızı yeniden başlatın.

**Not 3:** ByeDPI Split Tunneling, ProxiFyre'ı kullanır. ProxiFyre güvenlik nedeniyle, üst klasörlerinden birinin (genellikle C:\ sürücü kökünün) izinleri standart dışıysa hizmet olarak çalışmayı reddeder. Bu durum genellikle Windows hazır bir disk kalıbından kurulduğunda ya da disk başka bir bilgisayardan taşındığında oluşur. SplitWire-Turkey bu durumu kurulumdan önce tespit eder ve hiçbir değişiklik yapmadan uyarır. Bu durumda Zapret, GoodbyeDPI veya TUN yöntemlerini kullanabilir ya da C:\ kökünün izinlerini Windows varsayılanına döndürmek için aşağıdaki komutu **Yönetici olarak açılmış PowerShell**'de çalıştırabilirsiniz. Komut, mevcut izinleri önce `C:\C-root-acl-backup.txt` dosyasına yedekler ve yalnızca C:\ kökünün kendi iznini değiştirir; alt klasörlerin izinleri aynı kalır. İşlem birkaç dakika sürebilir.

```powershell
(Get-Acl C:\).Sddl | Set-Content C:\C-root-acl-backup.txt; $c=(Get-Acl C:\).Access | ? { $_.IdentityReference -like 'S-1-15-3-*' } | Select -First 1; $a=Get-Acl C:\; $a.SetSecurityDescriptorSddlForm('D:PAI(A;OICI;FA;;;BA)(A;OICI;FA;;;SY)(A;OICI;0x1200a9;;;BU)(A;OICIIO;SDGXGWGR;;;AU)(A;;LC;;;AU)' + $(if($c){"(A;;0x1000a1;;;$($c.IdentityReference))"}),'Access'); Set-Acl C:\ $a
```

---

## Zapret Sayfası Kullanımı 

**Not:** Bu bölümdeki kurulumlar, sistem geneli çalışır. Hız kaybına sebep olmasa da bazı web site ve uygulamalarda bağlantı sorunlarına yol açabilir. Bu kurulumları gerçekleştirdikten sonra sisteminizi her yeniden başlatışınızda ilgili yöntem otomatik olarak çalışmaya başlar.

- **Zapret Otomatik Kurulum:** Discord ve Roblox'a erişim sağlayan ayarı sizin için bulup kalıcı hizmet olarak kurar. Önce hazır ayarlar, gerekirse ağ taraması (blockcheck) ile bulunan ayarlar tek tek denenir ve her ayar Discord ve Roblox'a gerçekten bağlanılarak test edilir. İşlem en fazla 30 dakika sürer. Çalışan bir ayar bulunamazsa hiçbir hizmet kurulmaz ve DNS/DoH ayarlarınız eski haline döndürülür. Bulunan ayar **Otomatik Kurulum Ayarı** adıyla profil olarak kaydedilir ve yıldızlanır.

- **Tarama:** Hazır ayarlar çalışmazsa yapılan ağ taramasının (blockcheck) hızını seçer.
  - **Hızlı:** 2-10 dakika arası sürebilir.
  - **Standart:** 5-30 dakika arası sürebilir.
  - **Tam:** 10-50 dakika arası sürebilir.

> Bu süreler tahmini sürelerdir. Sisteminize ve internet sağlayıcınızın paket inceleme politikalarına göre değişiklik gösterebilir.

- **Hazır Ayar:** Zapret için önceden belirlenmiş parametrelerden birini seçer. (Bal Porsuğu'na hazır ayarlar için teşekkürler)

- **Yalnızca engellenen sitelere uygula (otomatik liste):** Açıkken Zapret, atlatmayı yalnızca gerçekten engellenen alan adlarına uygular. Bağlantısı birkaç kez başarısız olan alan adları otomatik olarak listeye eklenir; bu yüzden engellenen bir site ilk birkaç denemede açılmayabilir, sonrasında açılır.

- **Hazır Ayarı Düzenle:** Seçtiğiniz hazır ayar üzerinde ince ayar ya da değişiklik yapmanızı sağlayan metin kutusunu açar. Bu kutuda düzenleme yaptıktan sonra aşağıdaki butonları kullanarak kutudaki parametreler ile kurulum sağlayabilir ya da tek seferlik çalıştırabilirsiniz.

- **Profil (+ / −):** Hazır ayar listesinin yanındaki **+** butonu, kutudaki parametreleri isimli bir profil olarak (ör. Ev, Okul, Mobil veri) kaydeder. Profiller listede hazır ayarlardan sonra görünür; farklı ağlarda tek seçimle geçiş yapıp **Önayarlı Hizmet Kur** ile uygulayabilirsiniz. **−** butonu seçili profili siler (hazır ayarlar silinemez).

- **Yıldız (☆) ve Hızlı geçiş:** Hazır ayar listesinin yanındaki ☆ ile sık kullandığınız ayarları yıldızlayabilirsiniz. Hizmet kuruluyken sayfanın altında görünen **Hızlı geçiş** satırından yıldızlı bir ayar seçip **Geçiş Yap** butonuna tıklarsanız kurulu hizmet birkaç saniye içinde o ayarla yeniden başlatılır. Diğer ayarlarınız (DNS, dışlama listesi) değişmez.

- **Önayarlı Hizmet Kur:** Seçtiğiniz hazır ayar ile (Ya da düzenleme yaptıysanız düzenlenmiş hali ile) Zapret hizmetini kurar.

- **Önayarlı Tek Seferlik:** Seçtiğiniz hazır ayar ile (Ya da düzenleme yaptıysanız düzenlenmiş hali ile) Zapret'i tek seferlik çalıştırır. Açılan konsol penceresini kapattığınızda Zapret çalışmayı durdurur.

- **Zapret'i Kaldır:** Zapret'i kaldırır.

**Not 2:** Eğer Discord uygulaması Checking for updates… ekranında kalırsa modeminizi kapatıp 15 saniye bekledikten sonra tekrar açın ve ardından bilgisayarınızı yeniden başlatın.

---

## Zapret2 Sayfası Kullanımı

**Not:** Bu bölümdeki kurulumlar, sistem geneli çalışır. Hız kaybına sebep olmasa da bazı web site ve uygulamalarda bağlantı sorunlarına yol açabilir. Bu kurulumları gerçekleştirdikten sonra sisteminizi her yeniden başlatışınızda ilgili yöntem otomatik olarak çalışmaya başlar.

- **Zapret2 Otomatik Kurulum:** Discord ve Roblox'a erişim sağlayan ayarı sizin için bulup kalıcı hizmet olarak kurar. Önce hazır ayarlar, gerekirse ağ taraması (blockcheck) ile bulunan ayarlar tek tek denenir ve her ayar Discord ve Roblox'a gerçekten bağlanılarak test edilir. İşlem en fazla 30 dakika sürer. Çalışan bir ayar bulunamazsa hiçbir hizmet kurulmaz ve DNS/DoH ayarlarınız eski haline döndürülür. Bulunan ayar **Otomatik Kurulum Ayarı** adıyla profil olarak kaydedilir ve yıldızlanır.

- **Tarama:** Hazır ayarlar çalışmazsa yapılan ağ taramasının (blockcheck) hızını seçer.
  - **Hızlı:** 2-10 dakika arası sürebilir.
  - **Standart:** 5-30 dakika arası sürebilir.
  - **Tam:** 10-50 dakika arası sürebilir.

> Bu süreler tahmini sürelerdir. Sisteminize ve internet sağlayıcınızın paket inceleme politikalarına göre değişiklik gösterebilir.

- **Hazır Ayar:** Zapret2 için önceden belirlenmiş parametrelerden birini seçer. Türk Telekom, Superonline, Vodafone, Türksat Kablonet, Telekom Mobil, Turkcell Mobil ve Vodafone Mobil için hazır ayarlar dahildir; bu ayarlar Otomatik Kurulum'da tam taramadan önce otomatik olarak da denenir. (Bal Porsuğu'na hazır ayarlar için teşekkürler)

- **Hazır Ayarı Düzenle:** Seçtiğiniz hazır ayar üzerinde ince ayar ya da değişiklik yapmanızı sağlayan metin kutusunu açar. Bu kutuda düzenleme yaptıktan sonra aşağıdaki butonları kullanarak kutudaki parametreler ile kurulum sağlayabilir ya da tek seferlik çalıştırabilirsiniz.

- **Profil (+ / −):** Hazır ayar listesinin yanındaki **+** butonu, kutudaki parametreleri isimli bir profil olarak (ör. Ev, Okul, Mobil veri) kaydeder. Profiller listede hazır ayarlardan sonra görünür; farklı ağlarda tek seçimle geçiş yapıp **Önayarlı Hizmet Kur** ile uygulayabilirsiniz. **−** butonu seçili profili siler (hazır ayarlar silinemez).

- **Yıldız (☆) ve Hızlı geçiş:** Hazır ayar listesinin yanındaki ☆ ile sık kullandığınız ayarları yıldızlayabilirsiniz. Hizmet kuruluyken sayfanın altında görünen **Hızlı geçiş** satırından yıldızlı bir ayar seçip **Geçiş Yap** butonuna tıklarsanız kurulu hizmet birkaç saniye içinde o ayarla yeniden başlatılır. Diğer ayarlarınız (DNS, dışlama listesi) değişmez.

- **Dışlama Listesi Kullan:** Zapret2'nin DPI aşımı uygulamayacağı (dokunmayacağı) alan adı listesini kullanır. Kapatırsanız liste geçici olarak boşaltılır (Zapret2'i yeniden başlatmaya gerek yoktur, değişikliği otomatik uygular); tekrar açtığınızda aynı liste geri gelir.

- **Dışlama Listesini Düzenle:** Dışlama listesindeki alan adlarını düzenleyebileceğiniz metin kutusunu açar. Düzenledikten sonra Kaydet butonuna basarak değişiklikleri kaydedebilirsiniz.

- **Önayarlı Hizmet Kur:** Seçtiğiniz hazır ayar ile (Ya da düzenleme yaptıysanız düzenlenmiş hali ile) Zapret2 hizmetini kurar.

- **Önayarlı Tek Seferlik:** Seçtiğiniz hazır ayar ile (Ya da düzenleme yaptıysanız düzenlenmiş hali ile) Zapret2'i tek seferlik çalıştırır. Açılan konsol penceresini kapattığınızda Zapret2 çalışmayı durdurur.

- **Zapret2'i Kaldır:** Zapret2'i kaldırır.

**Not 2:** Eğer Discord uygulaması Checking for updates… ekranında kalırsa modeminizi kapatıp 15 saniye bekledikten sonra tekrar açın ve ardından bilgisayarınızı yeniden başlatın.

---

## GoodbyeDPI Sayfası Kullanımı

**Not:** Bu bölümdeki kurulum, sistem geneli çalışır. Hız kaybına sebep olmasa da bazı web site ve uygulamalarda bağlantı sorunlarına yol açabilir. Bu gibi sorunların önüne geçmek için "Blacklist kullan" seçeneğini aktifleştirebilirsiniz. Bu kurulumu gerçekleştirdikten sonra sisteminizi her yeniden başlatışınızda ilgili yöntem otomatik olarak çalışmaya başlar.

- **GoodbyeDPI Otomatik Kurulum:** Hazır ayarlar sırayla denenir ve Discord ve Roblox'a erişim sağlayan ilk ayar hizmet olarak kurulur. Çalışan bir ayar bulunamazsa hiçbir şey kurulmaz. Bulunan ayar **Otomatik Kurulum Ayarı** adıyla kaydedilir ve yıldızlanır.

- **Hazır Ayar:** GoodbyeDPI için önceden belirlenmiş parametrelerden birini seçer.

- **Hazır Ayarı Düzenle:** Seçtiğiniz hazır ayar üzerinde ince ayar ya da değişiklik yapmanızı sağlayan metin kutusunu açar. Bu kutuda düzenleme yaptıktan sonra aşağıdaki butonları kullanarak kutudaki parametreler ile kurulum sağlayabilir ya da tek seferlik çalıştırabilirsiniz.

- **Yıldız (☆) ve Hızlı geçiş:** Hazır ayar listesinin yanındaki ☆ ile sık kullandığınız ayarları yıldızlayabilirsiniz. Hizmet kuruluyken sayfanın altında görünen **Hızlı geçiş** satırından yıldızlı bir ayar seçip **Geçiş Yap** butonuna tıklarsanız kurulu hizmet birkaç saniye içinde o ayarla yeniden başlatılır. Diğer ayarlarınız (DNS, dışlama listesi) değişmez.

- **Blacklist Kullan:** GoodbyeDPI'ı yalnızca tercih edilen domainler için çalıştırır. Varsayılan olarak Discord, Roblox ve Wattpad için blacklist kullanılır.

- **Blacklisti Düzenle:** GoodbyeDPI'ın üzerinde etkili olacağı domain listesini düzenleyebileceğiniz metin kutusunu açar. Düzenlemeyi yaptıktan sonra Kaydet butonuna basarak değişiklikleri kaydedebilirsiniz.

- **Hizmet Kur:** Üst kısımda belirttiğiniz tercihlere göre (Hazır ayar ve blacklist tercihleri) GoodbyeDPI hizmetini kurar.

- **Tek Seferlik:** Üst kısımda belirttiğiniz tercihlere göre (Hazır ayar ve blacklist tercihleri) GoodbyeDPI'ı tek seferlik çalıştırır. Açılan konsol penceresini kapattığınızda GoodbyeDPI çalışmayı durdurur.

- **GoodbyeDPI'ı Kaldır:** GoodbyeDPI'ı kaldırır.

**Not 2:** Eğer Discord uygulaması Checking for updates… ekranında kalırsa modeminizi kapatıp 15 saniye bekledikten sonra tekrar açın ve ardından bilgisayarınızı yeniden başlatın.

---

## TUN Sayfası Kullanımı

**Not:** TUN, engellenen Discord (isteğe bağlı olarak Roblox) bağlantılarını sing-box ile oluşturulan sanal bir ağ bağdaştırıcısı üzerinden geçirir. Discord adları şifreli DNS (DoH) ile çözülür ve bağlantının ilk paketi parçalanarak DPI engeli aşılır. Proxy ayarı yapmaz, Discord'a DLL eklemez; diğer siteler ve uygulamalar etkilenmez. Kurulduktan sonra SplitWire-Turkey kapalıyken de çalışır ve bilgisayar her açıldığında otomatik olarak başlar.

- **TUN Hizmetini Kur:** Önce diğer aşım yöntemlerini (WireSock, Zapret, Zapret2, GoodbyeDPI, ByeDPI) kaldırır ve Discord'u kapatır, ardından TUN'u kurar. Kurulum, ağınızda çalışan yöntemi ve erişilebilen bir DoH sunucusunu kendisi seçer ve Discord'a bağlantıyı test eder. Windows DNS ve DoH ayarlarınız elle değiştirilmişse otomatik (DHCP) haline döndürülür; DnsCrypt-Proxy kuruluysa kaldırılır. Bu değişiklikler yalnızca gerektiğinde yapılır ve kurulumdan önce onay penceresinde belirtilir.

- **Geniş kapsamlı kurulum yap:** Açıkken Discord ve Roblox, uygulamada ve tarayıcıda TUN ile açılır. Kapalıyken yalnızca Discord kapsanır. Roblox oyun sunucularının trafiği TUN'a girmez, gecikme oluşmaz. Değiştirdikten sonra TUN'u yeniden kurmanız gerekir.

- **Durum:** TUN'un kurulu ve çalışır durumda olup olmadığını gösterir. Gelişmiş sekmesinden de durdurup başlatabilirsiniz.

- **TUN Hizmetini Kaldır:** TUN'u durdurur ve açılışta başlamasını engeller.

**Not 2:** Discord açılmazsa Onarım sekmesindeki **Discord Bağlantısını Test Et** butonunu kullanıp raporu bizimle paylaşabilirsiniz.

---

## Onarım Sayfası Kullanımı

**Not:** Bu sayfadaki butonları kullanarak Discord'un "Checking for updates…" ve "Starting…" ekranlarında takılı kalması sorunlarını çözmeyi deneyebilirsiniz. Önce Discord'u Onar butonunu kullanarak Discord'un sisteminizde yüklü olan standart versiyonunu onarmayı, bu başarısız olursa Discord PTB Yükle butonunu kullanarak alternatif "Public Test Build" versiyonunu indirerek sorununuzu çözmeyi deneyebilirsiniz. Discord PTB versiyonu, stabil genel kanaldan dağıtılan standart Discord versiyonundan güncelleme ve indirme yolları açısından farklı olan resmi bir Discord varyantıdır.

- **Discord'u Onar:** Discord'u tamamen kaldırır, Discord önbelleğini temizler (Hesabınızdan çıkış yapılır), ByeDPI kurulumunu yapar ve Discord'u, Discord resmi sitesinden yeniden indirerek yükler.

- **Discord PTB Yükle:** Discord PTB sürümünü yüklü ise kaldırıp Discord resmi sitesinden Discord PTB sürümünü indirip yükler.

- **Discord PTB için temiz kurulum yap:** Discord PTB Yükle butonuna tıklandığında bu seçenek aktif ise Discord PTB'yi yüklerken standart Discord'u kaldırır.

- **Durum Kontrolleri:** Yüklü Discord sürümlerini gösterir ve yükleme/kaldırma ile çalıştırma işlemlerini yapar.

- **Discord Bağlantısını Test Et:** Hiçbir ayarı değiştirmeden Discord ve Roblox bağlantısını sınar. Sistem DNS'inin cevabını şifreli DNS (DoH) ile karşılaştırarak DNS engelini, gerçek sunucuya TLS bağlantısı deneyerek DPI engelini, ayrıca IPv6 ve elle girilmiş DNS sorunlarını tespit eder; çalışan yöntemleri listeleyip ne yapmanız gerektiğini önerir. Hata bildirirken bu raporu da paylaşmanızı rica ederim.

**Not 2:** Eğer onarım sonucunda da sorun yaşıyorsanız, modeminizi kapatıp 15 saniye bekledikten sonra tekrar açarak sorunun giderilip giderilmediğini test edebilirsiniz. Sorununuz devam ederse Github sayfasının Issues kısmından hata raporu oluşturabilirsiniz. Github sayfasının linki yukarıdaki Hakkında kısmında mevcut.

---

## Gelişmiş Sayfası Kullanımı

- **Hizmetler:** SplitWire-Turkey'in kurduğu ya da kullanıcının kurduğu DPI aşma ve tünelleme ile ilgili hizmetlerin listesini gösterir. Zapret ve Zapret2 hizmetlerini kaldırmadan geçici olarak durdurup yeniden başlatabilirsiniz (ör. kurum/üniversite sitelerine girerken); bilgisayar yeniden başladığında hizmet otomatik olarak tekrar çalışır. TUN kuruluysa burada da görünür ve durdurulup başlatılabilir ya da kaldırılabilir.

- **DNS ve DoH ayarlarını her kurulumda gerçekleştir:** SplitWire-Turkey içerisinde yapılabilecek tüm aşım yöntemi kurulumlarında sistem geneli DNS ayarı otomatik olarak yapılır. Hangi yöntemin (DnsCrypt-Proxy ya da Google DNS/Quad9 ile DoH) kullanılacağı, hemen altındaki **DNS Yöntemi** switch'i ile belirlenir. Bu anahtarı kapatarak otomatik DNS ve DoH ayarlanmasını (dolayısıyla DnsCrypt-Proxy kurulumunu da) tamamen engelleyebilirsiniz.

- **DNS Yöntemi (DnsCrypt-Proxy / Windows DoH):** Açık olduğunda (ve üstteki DNS anahtarı açıkken), her kurulum/tek seferlik başlatma/blockcheck işleminde DnsCrypt-Proxy (şifreli DNS) otomatik olarak kurulup çalıştırılır; DNS sunucunuz 127.0.0.1 ve ::1'e yönlendirilir (düz metin sızıntı önlenir). DnsCrypt-Proxy zaten kuruluysa tekrar kurulmaz. Bu anahtar kapatılırsa sistem geneli yerel Windows DoH yöntemi (Google DNS ve Quad9) kullanılır. İki yöntem asla aynı anda kullanılmaz.

- **Tüm Hizmetleri Kaldır:** Listedeki tüm hizmetleri doğru sıra ile kaldırır, Discord klasöründe drover dosyalarını siler, WireSock Refresh ve TUN Task Scheduler görevlerini kaldırır.

- **DNS ve DoH Ayarlarını Geri Al:** SplitWire-Turkey içerisinde bulunan herhangi bir kurulum gerçekleştirildiğinde yapılan DNS ve DoH ayarlarını sıfırlayarak DNS ayarını "Otmatik (DHCP)" ve DoH ayarını "Kapalı" hale getirir.

- **SplitWire-Turkey'i Kaldır:** SplitWire-Turkey'in yaptığı tüm değişiklikleri geri alıp sisteminizi eski hale getirdikten sonra SplitWire-Turkey'i kaldırma aracını başlatır.

**Not:** WinDivert hizmeti, Zapret ya da GoodbyeDPI hizmetleri durdurulmadan kaldırılamaz. Bu sebeple birden fazla onay istenebilir.

---

## Dil Seçenekleri / Language Options / Варианты языка / Opciones de Idioma

- SplitWire-Turkey'i çalıştırdığınızda SplitWire-Turkey logosunun altında bulunan dil menüsü butonu ile dil seçeneklerini görüp programın dilini dğeiştirebilirsiniz. Şuan için Türkçe, English, Русский ve Español dilleri mevcut. [Türkçe README dosyasını açmak için buraya tıklayın](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/README.md)

- When you run SplitWire-Turkey, you can view language options and change the program's language using the language menu button located below the SplitWire-Turkey logo. Currently, Turkish, English, Русский and Español languages are available. [Click here to open English README file.](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/.github/README_EN.md)

- При запуске SplitWire-Turkey вы можете просматривать языковые опции и изменять язык программы с помощью кнопки языкового меню, расположенной под логотипом SplitWire-Turkey. В настоящее время доступны турецкий, английский, русский и испанский языки. [Нажмите здесь, чтобы открыть файл README на русском языке.](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/.github/README_RU.md)

- Al ejecutar SplitWire-Turkey, puede ver las opciones de idioma y cambiar el idioma del programa usando el botón del menú de idioma ubicado debajo del logotipo de SplitWire-Turkey. Actualmente, están disponibles los idiomas turco, inglés, ruso y español. [Haga clic aquí para abrir el archivo README en español.](https://github.com/cagritaskn/SplitWire-Turkey/blob/main/.github/README_ES.md)

---

## Önemli Notlar

> [!CAUTION]
> Windows Defender dışında bir antivirüs yazılımı kullanıyorsanız "Program Files\SplitWire-Turkey\res\byedpi\ciadpi.exe" ve "Program Files\SplitWire-Turkey\res\proxifyre\ProxiFyre.exe" isimli yürütülebilir dosyaları için ilgili antivirüs yazılımı güvenlik duvarında izin verecek kuralları el ile eklemeniz gerekebilir. Windows Defender için güvenlik duvarı kuralları otomatik olarak eklenir, ekstra bir işlem yapmanıza gerek yoktur. **Kullandığınız antivirüs yazılımının kendisine ait ağ güvenlik duvarı özelliği yoksa ya da Windows Defender dışında bir antivirüs yazılımı kullanmıyorsanız, bu uyarıyı görmezden gelebilirsiniz.**

> [!NOTE]
> WinDivert dosyalarının kullanımı Kaspersky isimli antivirüs yazılımı tarafından engellendiği için, sisteminizde Kaspersky yüklü iken GoodbyeDPI ve Zapret sekmelerini kullanamazsınız. Kaspersky'i sisteminizden tamamen kaldırdıktan sonra **[SplitWire-Turkey Setup](https://github.com/cagritaskn/SplitWire-Turkey/releases/download/1.5.9/SplitWire-Turkey-Setup-Windows-1.5.9.exe)** dosyasını indirip tekrar kurulum yaparsanız bu sekmeler aktif hale gelecektir. C:\Program Files\SplitWire-Turkey ve C:\ProgramData\SplitWire-Turkey klasörlerini Kaspersky istisnalarına ekleyip, SplitWire-Turkey'i tekrar indirip kurulum yaparak bu sorunu çözmeyi de deneyebilirsiniz.

> [!NOTE]
> Herhangi bir sebeple SplitWire-Turkey v1.5 ve sonrasındaki sürümlerde bulunan WinDivert dosyaları ile ilgili sorun yaşarsanız [SplitWire-Turkey Release 1.0.0](https://github.com/cagritaskn/SplitWire-Turkey/releases/tag/1.0.0) adresinden eski sürümü indirip kullanabilirsiniz.

> [!NOTE]
> SplitWire-Turkey açılışta internet servis sağlayıcınızın DNS'inin Discord adreslerini sahte adreslere yönlendirip yönlendirmediğini kontrol eder. Böyle bir durum tespit edilirse sizi uyarır ve tek tıkla DNS ayarını düzeltmeyi önerir.

> [!NOTE]
> Kurulan hizmetlerin dosyaları yalnızca yöneticilerin değiştirebildiği **C:\ProgramData\SplitWire-Turkey** klasöründe tutulur. Eski sürümlerden yükseltme yaparken mevcut hizmetler bu klasöre aşım yöntemi durmadan otomatik olarak taşınır. Kayıtlar (log) ve profiller **%LOCALAPPDATA%\SplitWire-Turkey** klasöründe kalır.

> [!NOTE]
> Yeni bir sürüm çıktığında açılışta güncelleme bildirimi gösterilir. Eski bir sürümü kullanmaya devam etmek istiyorsanız bildirimdeki **Bu sürümü bir daha bildirme** seçeneğini işaretleyebilirsiniz; daha yeni bir sürüm çıktığında yeniden bildirilir.

> [!NOTE]
> **[SplitCord-Turkey](https://github.com/cagritaskn/SplitCord-Turkey)** isimli yeni projemize de göz atabilirsiniz.

---

## SplitWire-Turkey macOS Sürümü

SplitWire-Turkey şuan için yalnızca Windows işletim sistemi için desteklenmektedir. MacOS işletim sistemi için, [a-mertdincer](https://github.com/a-mertdincer)'in paylaştığı [SplitWire-Turkey-macOS](https://github.com/a-mertdincer/SplitWire-Turkey-macOS) isimli uygulamayı kullanabilirsiniz.

---

## Karşılaşılabilecek Sorunlar ve Hata Bildirimi
- "Register failed"/"Config dosyası bulunamadı" hatası: Bazı internet sağlayıcıları ya da CloudFlare'in kendisi, ücretsiz API'sinin kullanımını çeşitli sebeplerle engelleyebiliyor. Bunun en sık görülen sebebi "abusive usage" olarak tanımlanan bölgesel aşırı kullanma istismarıdır. Bu sebeple wgcf, kayıt gerçekleştiremez ve konfigürasyon dosyası oluşturamaz ve bunun sonucunda "Register işlemi başarısız oldu. Return code: 1" hatası alınır. Böyle bir durumda maalesef Standart Kurulum, Alternatif Kurulum ve Özelleştirilmiş Kurulum yöntemleri işlevini yerine getiremez ve gerekli konfigürasyon dosyası oluşturulamaz. Geçici olarak bir VPN ya da proxy kullanılarak bu yasak aşılabilse dahi; Cloudflare API'sinden geçici olarak tünellenmiş şekilde oluşturulan private-key ve konfigürasyon dosyası, yalnızca tünellenilmiş haldeki makine için geçerli olacağından kullanıma yine engel olacaktır. Bu hatayı alıyorsanız diğer yöntemleri kullanmayı deneyebilirsiniz.

- Hizmet kurulumları sırasında hata: Hizmetler penceresi açıkken bu uygulamayı kullanmayın.

- "Checking for updates" ekranında kalma: Modeminizi kapatıp 15-30 saniye arasında bekledikten sonra tekrar başlatın. Daha sonra bilgisayarınızı yeniden başlatıp sorunun giderilip giderilmediğini test edin. Eğer giderilmediyse SplitWire-Turkey'i çalıştırıp Onarım sekmesini açın ve Discord'u Onar butonuna tıklayın. Bilgisayarınızı yeniden başlattıktan sonra sorunun giderilip giderilmediğini kontrol edin. Eğer yine sonuç alamazsanız SplitWire-Turkey'i çalıştırıp Onarım sekmesini açın ve Discord PTB Yükle butonuna tıklayıp kurulum tamamlandıktan sonra Başlat > Discord PTB yolu ile Discord PTB'yi çalıştırıp sorunun giderilip giderilmediğini kontrol edin.

- "Starting..." ekranında kalma: SplitWire-Turkey'i çalıştırıp Onarım sekmesini açın ve Discord'u Onar butonuna tıklayın. Bilgisayarınızı yeniden başlattıktan sonra sorunun giderilip giderilmediğini kontrol edin. Eğer yine sonuç alamazsanız SplitWire-Turkey'i çalıştırıp Onarım sekmesini açın ve Discord PTB Yükle butonuna tıklayıp kurulum tamamlandıktan sonra Başlat > Discord PTB yolu ile Discord PTB'yi çalıştırıp sorunun giderilip giderilmediğini kontrol edin. Sorununuz yine çözülmediyse C:\Users\\-Kullanıcı Adı-\AppData\Local\Discord\ konumundaki Update.exe'ye sağ tıklayıp Özellikler'i seçip, açılan pencerede Uyumluluk sekmesine gelip, "Bu programın çalıştırılacağı uyumluluk modu:" kutucuğunu tikleyip, Windows 8'i seçtikten sonra Uygula ve Tamam butonlarına basıp bilgisayarınızı yeniden başlatın ve sorunun giderilip giderilmediğini kontrol edin. Eğer yine sorununuz çözülmediyse bir önceki adımın aynısını uygulayıp bu sefer "Bu programın çalıştırılacağı uyumluluk modu:" kutucuğunu tikleyip, Windows 7'yi seçtikten sonra Uygula ve Tamam butonlarına basıp bilgisayarınızı yeniden başlatın ve sorunun giderilip giderilmediğini kontrol edin.

- Discord "Mesajlar yüklenemedi" hatası: Discord'un kendisi şüpheli IP değişiklikleri tespit ettiğinde ya da Cloudflare WARP kötüye kullanım tespit ettiğinde bu sorun yaşanıyor. Bu sorunu yaşarsanız, modeminizi kapatıp 15-30 saniye arasında bekledikten sonra tekrar başlatın. Daha sonra bilgisayarınızı yeniden başlatıp sorunun giderilip giderilmediğini test edin. Bu şekilde de çözüme ulaşamazsanız C:\Users\\-Kullanıcı Adı-\AppData\Roaming\discord klasörünü silerek Discord önbelleğini sıfırlamayı deneyebilirsiniz. (Bu yöntem Discord hesabınızdan çıkış yapacaktır, tekrar giriş yapmanız istenir) Eğer bu şekilde de çözüme ulaşamazsanız diğer yöntemleri deneyin.

- Hata raporu oluşturma: [SplitWire-Turkey Issues sayfası](https://github.com/cagritaskn/SplitWire-Turkey/issues)'na giderek sağ üstte bulunan **New Issue** butonuna tıklayıp, AppData\Local\SplitWire-Turkey\Logs klasöründeki .log dosyalarını da raporunuza ekleyerek bildirimde bulunabilirsiniz. Logs klasörünü SplitWire-Turkey programının Hakkında sayfasının en altında bulunan Logs Klasörünü Aç butonu ile açabilirsiniz.

- Discord istemcisiyle ilgili sorunlar yaşamaya devam ediyorsanız, alternatif olarak **[SplitCord-Turkey](https://github.com/cagritaskn/SplitCord-Turkey)** projesini deneyebilirsiniz.

---

## SplitWire-Turkey'i Sistemden Kaldırma ve Tüm Değişiklikleri Geri Alma
**SplitWire-Turkey'i** sisteminizden kaldırmanın birçok yolu vardır. Bunlar program içerisindeki **Gelişmiş** sekmesinde **SplitWire-Turkey'i Kaldır** butonunu kullanmak, programın kurulu olduğu konumdaki **unins000.exe** isimli kaldırma paketini kullanmak, Windows Program ekle veya kaldır penceresinde **SplitWire-Turkey**'i bulup sağdaki seçeneklerden Kaldır butonuna tıklayarak kaldırmak olarak sıralanabilir. Bu yollardan herhangi birini izleyerek tüm değişiklikleri geri alıp SplitWire-Turkey'i sisteminizden tamamen kaldırabilirsiniz.

> Eğer ZIP dosyasını indirip ayıklayarak kullanım sağlıyorsanız; **SplitWire-Turkey** içerisinde **Gelişmiş** sekmesinde **SplitWire-Turkey'i Kaldır** butonunu kullandıktan sonra, ZIP dosyasını ayıkladığınız klasörü ve C:\ProgramData\SplitWire-Turkey klasörünü kullanarak tüm değişiklikleri geri alıp SplitWire-Turkey'i sisteminizden tamamen kaldırabilirsiniz.

---

## Virüs & SmartScreen Uyarısı
Program açık kaynak kodlu olduğundan tüm kodu görüp inceleyebilirsiniz. Tüm program açık kaynak kodludur ve kaynak kodu /src klasörü içerisinden incelenebilir, tercih edilirse tekrar derlenebilir. Programı kullanmak istemeyen ve güvenmeyen kullanıcılar, programı kullanmak zorunda değildir, programı kullanmak kullanıcının inisiyatifindedir.
Dilerseniz tüm klasörü, kurulum dosyasını, .zip dosyasını ya da kaynak kodlarını [VirusTotal](https://www.virustotal.com/gui/home/upload) gibi bir sitede taratıp sonuçları inceleyebilir, dilerseniz C# dili biliyorsanız veya bilen bir tanıdığınız varsa başvurup kodun ne yapmaya çalıştığını anlayabilirsiniz.

> [!NOTE]
> **SmartScreen "Windows kişisel bilgisayarınızı korudu"** uyarısı, imzalanmamış yazılımların tamamında çalıştırmadan önce görünür. Bunun sebebi, yazılımların uluslararası kod imzalama sertifikasına tabi olma zorunluluğudur. Ancak bu imzalama işlemi döviz kuru üzerinden düzenli ödeme gerektirdiğinden ve ben bağımsız, gelir elde etmeyen bir geliştirici olduğumdan dolayı yazılımı imzalama girişiminde bulunamıyorum.

> [!NOTE]
> **[SplitWire-Turkey Setup dosyası VirusTotal sonuçlarında](https://www.virustotal.com/gui/file/27fbd91662613df3e7df888d229c9931b3d59c945c0934e7a936f847967ff853)** Dosyalarda küçük bir kullanıcı kesimi tarafından kullanılan antivirüs yazılımları tarafından hatalı algılanmış (false positive) virüs ya da zararlı yazılım bildirimleri algılanabilir ancak bunlar az kullanılan ve tespit yöntemleri güvenilir olmayan yazılımlardır. Algılanma sebebi, SplitWire-Turkey'in tek program içerisinden birden çok uygulama kurması ve sistem üzerinde birçok değişiklik yapmasıdır. (DNS değişikliği hizmet ve program paketi kurma, kaldırma gibi) Kaspersky ile ilgili durum ve tereddütleriniz için aşağıda verilen notları okumanızı tavsiye ederim.

> [!NOTE]
> **[SplitWire-Turkey ZIP dosyası VirusTotal sonuçlarında](https://www.virustotal.com/gui/file/e1713bd6d465d35dd06c1065363e311120a444eab40b54ab64c004da5705812c)** Dosyalarda küçük bir kullanıcı kesimi tarafından kullanılan antivirüs yazılımları tarafından hatalı algılanmış (false positive) virüs ya da zararlı yazılım bildirimleri algılanabilir ancak bunlar az kullanılan ve tespit yöntemleri güvenilir olmayan yazılımlardır. Algılanma sebebi, SplitWire-Turkey'in tek program içerisinden birden çok uygulama kurması ve sistem üzerinde birçok değişiklik yapmasıdır. (DNS değişikliği hizmet ve program paketi kurma, kaldırma gibi) Kaspersky ile ilgili durum ve tereddütleriniz için aşağıda verilen notları okumanızı tavsiye ederim.

> [!NOTE]
> **Ikarus "Trojan.Win64.MalwareX" ve Zillya "Trojan.Agent" uyarıları:** Bu adlar belirli bir zararlı yazılım ailesine ait değil; bu antivirüs yazılımlarının dosyanın davranışına bakarak verdiği genel, sezgisel (heuristic) etiketlerdir. SplitWire-Turkey; WinDivert sürücüsü, GoodbyeDPI, Zapret ve ByeDPI gibi ağ trafiğine müdahale eden araçları paketler, hizmet kurar ve DNS ayarlarını değiştirir. Bu davranışlar sezgisel tarama yapan antivirüs yazılımlarında bu tür genel uyarılara yol açabilir. VirusTotal sonuçlarında diğer antivirüs yazılımlarının neredeyse tamamı dosyayı temiz olarak gösterir.

> [!NOTE]
> **WinDivert** dosyaları Kaspersky ve birkaç antivirüs yazılımı tarafından RiskTool olarak algılanıyor. **not-a-virus:HEUR:RiskTool.Multi.WinDivert.gen** uyarı adından da anlaşılabileceği üzere bu dosyaların; **bir virüs değil**, yanlış kaynaklardan indirilen dosyalar ile kullanıldığında zararlı olabilecek bir araç olduğunu söylüyor. SplitWire-Turkey ve içerisindeki tüm eklentiler açık kaynaklı olduğundan WinDivert kütüphanesinin nasıl kullanıldığını takip edip, anlayabilirsiniz. Tespit açıklamalarına bakarsanız NotAVirus kelimesini görebilirisiniz. Bu tespit türü, GoodbyeDPI ve Zapret'in kullandığı açık kaynak WinDivert kütüphanesinin Windows üzerindeki ağ paketlerini manipüle etmesi sebebiyle bir risk aracı olarak tanımlanmasıdır. Bu kütüphane açık kaynaklı olup [WinDivert Github](https://github.com/basil00/WinDivert) adresinden erişilebilir. Maalesef hem Rus hem Türk yazılım geliştiricilerinin tüm çabalarına rağmen Rus hükümeti yanlısı Kaspersky ve onunla birlikte birkaç antivirüs yazılım şirketi raporları ve itirazları kabul etmediğinden ilgili antivirüs yazılımları sisteminizde yüklü ise WinDivert kullanan yöntemleri çalıştıramazsınız. Kaspersky ve diğer false positive veren antivirüs yazılımlarını sisteminizden kaldırarak tekrar kurulum yapıp WinDivert kullanan yöntemleri çalıştırabilir ya da [SplitWire-Turkey Release 1.0.0](https://github.com/cagritaskn/SplitWire-Turkey/releases/tag/1.0.0) adresinden eski WinDivert içermeyen sürümü indirip kullanabilirsiniz.

> [!NOTE]
> **Not-a-virus uyarıları genellikle bir uygulamanın tercih edildiğinde kötüye kullanılabileceği anlamına gelir.**
Not-a-virus:HEUR:RiskTool.Multi.WinDivertTool uyarısı, bu türden bir uyarıdır.
WinDivert kütüphanesi açık kaynaklı, Windows işletim sistemlerinde ağ paketlerini manipüle etmeye yarayan bir kütüphanedir. Bu kütüphane çeşitli yazılımlar ile işlevesellik kazanır. GoodbyeDPI'da bunlardan birisidir. GoodbyeDPI'ın WinDivert kütüphanesini kullanmaktaki amacı ağ paketlerinde ufak değişiklikler yaparak servis sağlayıcının doğru şekilde incelemesini engellemektir.
Ancak WinDivert'i kötü amaçla kullanabilecek yazılımlar da yazılabilir. Örneğin paketleri tamamen değiştirerek phishing, MITM saldırıları veya kullanıcı girdilerinin kaydı/gönderilmesi işlemleri yapan bir yazılım hazırlanabilir. **Ancak bu WinDivert kütüphanesini kötü amaçlı yapmaz. WinDivert kütüphanesini kötü amaçla kullanan yazılımı kötü amaçlı yapar.**
Kaspersky isimli antivirüs yazılımı ise bu konuda haklı ya da haksız olarak uyarı verse de asıl olay, Rus hükümetinin baskılarına boyun eğmesinden gelir. Rusya'da da bildiğiniz üzere bir internet özgürlüğü kısıtlaması var. Hükümet, kendi çatısı altındaki şirketlere olabildiğince aşım yöntemlerini engellemek için baskı yapıyor. Kaspersky isimli şirket de bu baskılara karşı durmuyor ve kabulleniyor. Birçok yolla aşım yapmaya yarayan yöntemlerin önüne geçmeye çalışıyor.
**Kısacası doğru kaynaktan indirme yaptığınız sürece SplitWire-Turkey bilgisayarınıza zarar veremez. İndirme yapacağınız her zaman, önce aderes çubuğuna bakıp URL'ye dikkat edin. SplitWire-Turkey'i yalnızca [bu sayfadan](https://github.com/cagritaskn/SplitWire-Turkey/releases/) indirip kullanın.**

---

## Teşekkürler ve Atıflar

- Yazılımın geliştirilmesine katkıda bulunan **[Techolay.net](https://techolay.net/sosyal/)** kurucusu **[Recep Baltaş](https://www.youtube.com/@Techolay/)**'a çok teşekkür ederim.
- **[ByeDPI Split Tunneling metodu](https://www.youtube.com/watch?v=rkBL_kHBfm4)** rehberi, Zapret presetleri ve tüm emekleri için **[Bal Porsuğu](https://www.youtube.com/@sauali)**'na çok teşekkür ederim.
- **[wgcf](https://github.com/ViRb3/wgcf)** by **[ViRb3](https://github.com/ViRb3)**
- **[ProxiFyre](https://github.com/wiresock/proxifyre)** by **[Vadim Smirnov](https://github.com/wiresock)**
- **[ByeDPI](https://github.com/hufrea/byedpi)** by **[hufrea](https://github.com/hufrea/)**
- **[WireSock](https://www.wiresock.net/)** by **[Vadim Smirnov](https://github.com/wiresock)**
- **[drover](https://github.com/hdrover/discord-drover)** by **[hdrover](https://github.com/hdrover)**
- **[GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI)** by **[ValdikSS](https://github.com/ValdikSS)**
- **[zapret](https://github.com/bol-van/zapret)** by **[bol-van](https://github.com/bol-van)**
- **[zapret2](https://github.com/bol-van/zapret2)** by **[bol-van](https://github.com/bol-van)**
- **[sing-box](https://github.com/SagerNet/sing-box)** by **[SagerNet](https://github.com/SagerNet)**
- **[dnscrypt-proxy](https://github.com/DNSCrypt/dnscrypt-proxy)** by **[DNSCrypt](https://github.com/DNSCrypt)**
- **[WinDivert](https://github.com/basil00/WinDivert)** by **[basil00](https://github.com/basil00)**
- **[SplitWire-Turkey-macOS](https://github.com/a-mertdincer/SplitWire-Turkey-macOS)** by **[a-mertdincer](https://github.com/a-mertdincer)**
- Pull request'leri ile katkıda bulunan **[DarkSavci](https://github.com/DarkSavci)**, **[Sikcey](https://github.com/Sikcey)** ve **[ramazansancar](https://github.com/ramazansancar)**'a teşekkür ederim.
- **Projeye katkısı olan diğer kişilere ve Patreon ile Github sponsorlarına da çok teşekkür ederim**

---

## Nasıl Çalışır

- Standart, Alternatif ve Özelleştirilmiş Kurulum
Öncelikle wgcf ile profil dosyası oluşturup WireSock istemcisi ile bu profil dosyasını kullanır ve yanlızca Discord için ayrık tünelleme başlatır.

- ByeDPI Split Tunneling ve ByeDPI DLL Kurulum
Öncelikle ByeDPI hizmeti kurulur ve ST metodunda ProxiFyre kullanarak bu proxy seçili uygulamalar için çalıştırılır, DLL metodunda ise drover dosyaları otomatik DLL enjeksiyonu ile Discord'un localhost'ta ByeDPI tarafından başlatılan proxy'nin kullanılmasını sağlar.

- Zapret, Zapret2 ve GoodbyeDPI Otomatik Kurulum
Önce hazır ayarlar, gerekirse Blockcheck taramasıyla bulunan parametreler tek tek denenir. Her ayar geçici olarak çalıştırılıp Discord ve Roblox'a gerçekten bağlanılarak test edilir; erişim sağlayan ilk ayar kalıcı hizmet olarak kurulur ve profil olarak kaydedilir. Tarama hızı seçimi parametre taramasının ne kadar basit ya da derin yapılacağını ayarlar.

- Zapret Önayarlı Kurulum ve Tek Seferlik
Önceden belirlenmiş hazır ayarlar (ya da düzenleme yaptıysanız düzenlenmiş halleri) ile Zapret hizmeti kurulur ya da tek seferlik çalıştırılır.

- Zapret2 Önayarlı Kurulum ve Tek Seferlik
Önceden belirlenmiş hazır ayarlar (ya da düzenleme yaptıysanız düzenlenmiş halleri) ile Zapret2 hizmeti kurulur ya da tek seferlik çalıştırılır.

- GoodbyeDPI Hizmet Kurulum ve Tek Seferlik
Önceden belirlenmiş hazır ayarlar (ya da düzenleme yaptıysanız düzenlenmiş halleri) ile GoodbyeDPI hizmeti kurulur ya da tek seferlik çalıştırılır.  Blacklist kullan seçeneği aktifse, yalnızca blacklist içindeki domainler için aşım uygulanır. (Varsayılan olarak Roblox, Discord ve Wattpad için ayarlıdır)

- TUN
sing-box ile bir sanal ağ bağdaştırıcısı (TUN) kurulur ve yalnızca Discord (geniş kapsamda Roblox da) alan adları bu bağdaştırıcıya yönlendirilir. Bu adlar şifreli DNS (DoH) ile çözülür, TLS el sıkışmasının ilk paketi parçalanarak DPI atlatılır. sing-box, bilgisayar açılışında SYSTEM hesabıyla çalışan bir Task Scheduler görevi ile başlatılır.

- Tüm Hizmetleri Kaldır
SplitWire-Turkey'in kurduğu ya da kullanıcı tarafından kurulan aşım hizmetleri listelenir ve tamamı doğru sıra ile kaldırılır. Bu işlemden sonra sisteminizde herhangi bir aşım yöntemi kalmaz.

- DNS Yöntemi (DnsCrypt-Proxy / Windows DoH) ve DNS ve DoH Ayarlarını Geri Al
SplitWire-Turkey içerisinde yaptığınız her kurulumdan önce, temiz kurulum için tüm hizmetler temizlenip ardından **Gelişmiş** sekmesindeki **DNS Yöntemi** switch'ine göre iki yöntemden biri (asla ikisi birden) uygulanır: switch açıkken DnsCrypt-Proxy kurulup DNS'iniz 127.0.0.1 ve ::1'e (şifreli DNS) yönlendirilir; switch kapalıyken Windows 11 destekli DoH aktif hale getirilip IPv4/IPv6 DNS ataması yapılır (Google birincil, Quad9 ikincil DNS; Windows 10 ve aşağısı için DoH desteklenmez). DNS ve DoH Ayarlarını Geri Al butonu ise hangi yöntem kullanılmış olursa olsun tüm bu ayarları geri alıp DNS atamalarını Otomatik (DHCP) haline döndürür ve DoH'u kapatır.

- SplitWire-Turkey'i Kaldır
Bu buton, tüm temizlik işlemlerini gerçekleştirip unins000.exe isimli kaldırma paketini çalıştırır. Bu butonla başlatılan işlemler tamamlandığında SplitWire-Turkey, daha önce sisteminize hiç kurulmamış gibi olur.

---

## Tekrar Derleme (Recompiling)

Gereksinimler:
- **Windows 10/11**
- **.NET 8.0 SDK**
- **Inno Setup 6** (yalnızca kurulum dosyası için: `winget install JRSoftware.InnoSetup`)

### Derleme Adımları

1. **Kaynak kodu indirin**
   ```bash
   git clone https://github.com/cagritaskn/SplitWire-Turkey.git
   cd SplitWire-Turkey\src
   ```

2. **Derleyin**
   ```bash
   build_simple.bat
   ```
   Betik uygulamayı derler, gerekli .NET 8 Desktop Runtime kurulum dosyalarını otomatik olarak indirir ve ZIP ile Setup dosyalarını `dist` klasörüne yazar. Çalışmaya hazır klasör `dist\stage` içindedir.
   - Yalnızca uygulama klasörü için: `build_simple.bat -NoInstaller -NoZip`
   - Sürüm numarası vererek: `build_version.bat 1.5.8` (sürümü projeye yazar, dosyaları Masaüstüne de kopyalar)

3. **Yalnızca C# projesi ve testler**
   ```bash
   dotnet build SplitWireTurkey -c Release
   dotnet test SplitWireTurkey.Tests -c Release
   ```

GitHub Actions üzerinde her push ve pull request'te **Tests** (birim testleri) ve **Build** (ZIP ve Setup derlemesi) iş akışları çalışır; Build, oluşturduğu dosyaları artefakt olarak yükler.

---

## Telif Hakkı

```
Copyright © 2025 Çağrı Taşkın

Bu proje MIT lisansı altında lisanslanmıştır.
Detaylar için LICENSE dosyasına bakın.
```

---

## Bağış ve Destek

Bu programı kullanmak tamamen ücretsizdir. Kullanımından herhangi bir gelir elde etmiyorum. Ancak çalışmalarıma devam edebilmem için aşağıda bulunan bağış adreslerinden beni destekleyebilirsiniz. Github üzerinden (bu sayfanın en üstünden) projeye yıldız da bırakabilirsiniz.

**GitHub Sponsor:**

[![Sponsor](https://img.shields.io/static/v1?label=Sponsor&message=%E2%9D%A4&logo=GitHub&color=%23fe8e86)](https://github.com/sponsors/cagritaskn)

**Patreon:**

[![Static Badge](https://img.shields.io/badge/cagritaskn-purple?logo=patreon&label=Patreon)](https://www.patreon.com/cagritaskn/membership)

---

## Sorumluluk Reddi Beyanı

**Bu yazılım eğitim amaçlı oluşturulmuştur.**

- Bu araç sadece kodlama eğitimi ve kişisel kullanım amaçlıdır
- Ticari kullanım için uygun değildir
- Geliştirici, bu yazılımın kullanımından doğabilecek herhangi bir zarardan sorumlu değildir
- Kullanıcılar bu yazılımı kendi sorumluluklarında kullanırlar
- Discord isimli programın seçilmesi, ilgili yazılımın DPI ile erişilemez kılınan bir program üzerinde denenmesi gerekmesidir
- Yasal düzenlemelere uygun kullanım kullanıcının sorumluluğundadır
> [!IMPORTANT]
> Bu programın kullanımından doğan her türlü yasal sorumluluk kullanan kişiye aittir. Uygulama yalnızca eğitim ve araştırma amaçları ile yazılmış ve düzenlenmiş olup; bu uygulamayı bu şartlar altında kullanmak ya da kullanmamak kullanıcının kendi seçimidir. Açık kaynak kodlarının paylaşıldığı Github isimli platformdaki bu proje, bilgi paylaşımı ve kodlama eğitimi amaçları ile yazılmış ve düzenlenmiştir.



