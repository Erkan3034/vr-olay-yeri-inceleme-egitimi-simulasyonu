# 🏗️ Modüler Görev & Metrik Sistemi — Tam Mimari Planı

---

# 🐛 META QUEST CONTROLLER & HAND APPEARANCE DÜZELTME PLANI

Meta Quest cihazında el modellerini `XR Controller` bileşeninin `Model Prefab` alanına eklediğinizde, bu eller oyun başladığında otomatik olarak **Clone** (kopya) olarak sahnede üretilir. `HandAppearanceManager` scripti başlangıçta var olan sabit objelerin `Renderer` bileşenlerini istediği için, sonradan üretilen kopya ellerin rengini değiştiremez. Geçici çözümünüz (görünmez ekstra eller koymak) sistemi kandırsa da performans ve mantık açısından uzun vadede sorun yaratır (gerçek eller boyanmaz).

Bu sorunun **kesin ve modern VR projelerindeki doğru çözümü** şöyledir:

## Proposed Changes

### [MODIFY] `Assets/Scriptler/HandAppearanceManager.cs`
- Inspector'da elle atanması beklenen sabit `rightHandRenderer` ve `leftHandRenderer` değişkenlerine olan bağımlılığı kaldıracağız veya esneteceğiz.
- Bunun yerine sahnedeki sabit duran "Left Controller" ve "Right Controller" objelerinin referanslarını (Transform) alacağız.
- Oyuncu eldiven giydiğinde script, bu controller objelerinin içine bakıp sonradan üretilmiş olan `(Clone)` kopyayı bulacak ve o kopyanın `Renderer` bileşenindeki materyali yeşile boyayacak.
- *Avantajı:* Gözlük değişse de (Quest 2, Quest Pro vs.) veya el prefablari değişse de sistem otomatik olarak doğru render'ı bulacaktır.

### Sahne İçi Düzenlemeler (Manuel Olarak Sizin Yapmanız Gerekenler Veya Birlikte Yapacağımız)
- **Görünmez Elleri Silmek:** Sahneyi hacklemek için koyduğunuz görünmez `SagEl` ve `SolEl` objelerini sahneden (Hierarchy) sileceğiz.
- **Script Referanslarını Güncellemek:** `HandAppearanceManager` objesine tıklayıp, scriptin Inspector paneline sahnede bulunan `XR Origin -> Camera Offset -> Left Controller` ve `Right Controller` objelerini sürükleyip bırakacağız.

## User Review Required

> [!IMPORTANT]
> - Bu yöntem, XR Controller'ın el modelini nasıl instantiate ettiğine harika bir uyum sağlar ve Meta Quest Pro dahil tüm gözlüklerde standart, güvenli şekilde çalışır.
> - Onayladığınız an `HandAppearanceManager.cs` dosyasını bu dinamik arama yöntemine göre güncelleyeceğim.

---
## 📊 Mevcut Sistem Analizi (20 Script Okundu)

Projenizdeki **tüm** scriptleri okudum ve aralarındaki bağlantıları haritaladım:

```mermaid
graph TD
    CGM[CoreGameManager] -->|Singleton, DontDestroy| PS[PlayerState]
    CGM -->|activeModuleIndex| QM[QuizManager]
    CGM -->|isModuleCompleted| TKY[TestKilitYoneticisi]
    PS -->|aktifEdilenNesneler| EI[EvidenceItem]
    PS -->|SartSaglaniyorMu| HAM[HandAppearanceManager]
    GM[GameManager] -->|currentStep| AV[ActionValidator]
    GM -->|CompleteStep| UM[UIManager]
    AV -->|pushBack| VPM[VRPlayerManager]
    SDK[SinifaDonusKapisi] -->|CompleteCurrentModule| CGM
    MS[ModulSecici] -->|activeModuleIndex| CGM
    KAI[KriminalAIController] -.->|Bağımsız, API| Groq
    SG[SeritGorevi] -->|UyariGoster| UM
```

### Kritik Bulgular

| Mevcut Script | Rolü | Yeni Sistemle İlişkisi |
| :--- | :--- | :--- |
| `CoreGameManager.cs` | Singleton, modül ilerlemesi, 4 bool dizi | **DOKUNMAYACAĞIM** — Yeni sistem onun `CompleteCurrentModule()` fonksiyonunu çağıracak |
| `PlayerState.cs` | Singleton, ekipman/nesne hafızası (string), modül tamamlama | **DOKUNMAYACAĞIM** — `NesneAktifEt()` ve `SartSaglaniyorMu()` zaten mükemmel. Yeni `SimulasyonRaporu` class'ı buraya eklenecek (ek alan, mevcut hiçbir şey silinmeyecek) |
| `QuizManager.cs` | Modüler sınav sistemi (ModulTesti listesi) | **DOKUNMAYACAĞIM** — Sonuçları yeni metrik sistemine de yazacak |
| `HandAppearanceManager.cs` | Eldiven görselini ve PlayerState ile bağlantıyı yönetir | **DOKUNMAYACAĞIM** — Maske ve Galoş için klonlayacağım (yeni PPE scriptleri) |
| `TestKilitYoneticisi.cs` | Sınav butonunun kilidini CoreGameManager'a sorar | **DOKUNMAYACAĞIM** |
| `GameManager.cs` | Basit step-based görev takibi | **DEPRECATED** olacak, `ModularTaskManager` onu replace edecek ama script silinmeyecek |
| `UIManager.cs` | Bildirim + görev listesi + karşılama | **DOKUNMAYACAĞIM** — Yeni TaskManager onun `UyariGoster()`, `GoreviTamamlaGorsel()` fonksiyonlarını kullanacak |
| `ActionValidator.cs` | Step-based trigger koruma | **DOKUNMAYACAĞIM** — Yeni görevlerle paralel çalışacak |
| `EvidenceItem.cs` | Delillerle etkileşim kontrolü | **DOKUNMAYACAĞIM** — Yeni görevler bunu genişletecek |
| `KriminalAIController.cs` | AI chat, Groq API | **DOKUNMAYACAĞIM** — Metrik sayacı dışarıdan artırılacak |

---

## FAZ 1: MODÜLER GÖREV VE METRİK SİSTEMİ

### Mimari Genel Bakış

```mermaid
graph LR
    subgraph "Yeni Sistem (Üzerine İnşa)"
        MTM[ModularTaskManager] -->|UyariGoster/GoreviTamamla| UM[UIManager ✅]
        MTM -->|SartSaglaniyorMu| PS[PlayerState ✅]
        MTM -->|CompleteCurrentModule| CGM[CoreGameManager ✅]
        MTM -->|Rapor Kaydet| SR[SimulasyonRaporu]
        SR -.->|Firebase Ready| FB[(Firebase)]
    end
    
    subgraph "Mevcut Sistem (Dokunulmaz)"
        CGM
        PS
        UM
        GM[GameManager ✅]
        EI[EvidenceItem ✅]
    end
```

---

### [NEW] `Assets/Scriptler/SimulasyonRaporu.cs`
Firebase-ready veri modeli. Tüm metrikleri tek bir `[Serializable]` sınıfta toplar.

```
- GorevTamamlamaSuresiSaniye (float)
- BaslangicZamani / BitisZamani (string, ISO 8601)
- YapilanHatalar (List<string>)
- CezaPuanlari (int, 100'den düşer)
- AIKullanimSayisi (int)  
- TamamlananGorevSayisi / ToplamGorevSayisi (int)
- ModulAdi (string)
- KullaniciID (string, CoreGameManager'dan)
- HesaplananBasariYuzdesi (property)
```

### [NEW] `Assets/Scriptler/ModularTaskManager.cs`
Ana merkez script. Inspector'dan yönetilen görev sistemi.

**Inspector'da göreceğiniz yapı:**
```
[Header("Görev Listesi")]
public List<GorevTanimi> gorevler; // <-- Buraya Inspector'dan görev eklenir

[System.Serializable]
public class GorevTanimi {
    public string GorevAdi;           // "Güvenlik Şeridini Çek"
    public string[] GerekenSartlar;   // ["Eldiven", "Galoş"] ← PlayerState ile haberleşir
    public int HataCezasi;            // -10
    public string HataMesaji;         // "Şerit çekmeden..."
    public string BasariMesaji;       // "Harika! Çevre güvenliği..."
    public bool OtomatikTamamlanir;   // Trigger ile mi, manual çağrı ile mi?
    public AudioClip tamamlanmaSesi;  // Tik sesi
}
```

**Çalışma mantığı:**
1. Sahne başladığında zamanlayıcı başlar
2. `AktifGoreviGoster()` → UIManager'daki görev paneline yazar
3. `GorevTamamla(int index)` → Şartları PlayerState'den kontrol eder, eksikse ceza yazar
4. Tüm görevler bittiğinde → `SimulasyonRaporu` oluşturur, `PlayerState.sonSimulasyonRaporu`'na kaydeder
5. Çıkış kapısını aktif eder

### [NEW] `Assets/Scriptler/GorevTetikleyici.cs`
Sahnedeki objelere (trigger, buton, soket) eklenen hafif tetikleyici. Bir objeyle etkileşim olduğunda `ModularTaskManager.GorevTamamla(index)` çağırır.

### [MODIFY] `Assets/Scriptler/PlayerState.cs` (Minimal Ekleme)
Sadece **2 yeni satır** eklenecek — mevcut hiçbir kod değişmeyecek:
```csharp
// YENİ: Simülasyon sonunda oluşturulan rapor verisi (Firebase'e gönderilecek)
public static SimulasyonRaporu sonSimulasyonRaporu;
```

---

## FAZ 2: 4 MODÜL SAHNE SENARYOLARI

### 🟦 MODÜL 1: Güvenlik ve İlk Müdahale

| Etkileşim | Obje | Mekanik | Metrik |
| :--- | :--- | :--- | :--- |
| Güvenli Yürüyüş Yolu | Zemin trigger'ları | Yanlış yere basarsa `GorevTetikleyici` → Ceza | -10: "Olay yeri rotası ihlali" |
| PPE Sıralı Giyme | Galoş → Maske → Eldiven (3 obje) | Sıra kontrolü ile `PlayerState.NesneAktifEt()` | -5: Her sıra hatası |
| Polis Şeridi | Mevcut `SeritGorevi` | Zaten çalışıyor, `GorevTamamla()` bağlantısı eklenecek | Görev tamamlama süresi |

**Yeni Scriptler:**
- `[NEW] PPEItem.cs` — Galoş, Maske, Eldiven için ortak kullanılacak. `requiredOrder` alanı ile sıra kontrolü
- `[NEW] SafeWalkZone.cs` — Zemin trigger'ları, ayak bastığında kontrol

**Yeni Sahne Objeleri (Geçici Placeholder):**
- 🔵 Mavi Kapsül → Galoş (masada)
- 🟢 Yeşil Küp → Maske (masada)
- Mevcut Eldiven objesi korunur

### 🟧 MODÜL 2: Delil Tespiti ve Fotoğraflama

| Etkileşim | Obje | Mekanik | Metrik |
| :--- | :--- | :--- | :--- |
| Numaratör Yerleştirme | 3 Soket + 3 Numaratör | `XRSocketInteractor` + doğru eşleştirme | -20: Delilin konumu değiştirildi |
| Geniş Açı Fotoğraf | Mevcut `FotografMakinesi` | Kamera ile uzak mesafe fotoğrafı | Görev adımı |
| Yakın Plan + Cetvel | Adli Cetvel objesi + Soket | Cetvel soketine yerleştirilmeden yakın plan kabul edilmez | -15: Cetvel koymadan çekim |

**Yeni Scriptler:**
- `[NEW] NumeratorSocket.cs` — Doğru numaratörü doğru soket'e eşleştirme
- `[NEW] ForensicPhotoValidator.cs` — Fotoğraf çekim kuralları (geniş açı → cetvel → yakın plan)
- `[NEW] EvidenceProtection.cs` — Delilin fiziksel olarak itilmesini/bozulmasını algılar

### 🟨 MODÜL 3: Delil Toplama Yöntemleri

| Etkileşim | Obje | Mekanik | Metrik |
| :--- | :--- | :--- | :--- |
| Kan Swapı | Swap çubuğu + Kan lekesi + Tüp | Kana sürt → 5sn kuruma barı → Tüpe koy | -15: Islak swap tüpe kondu |
| Silah Güvenliği | Tabanca + Cımbız + Güvenlik İstasyonu | Şarjör ayırma mekaniği → Sonra kutuya koy | -20: Şarjör çıkarılmadan kutulandı |
| Parmak İzi Tozlama | Fırça + Toz + Bant + İz Kartı | Fırça → İz belir → Bant yapıştır → Zıt renk karta koy | -10: Yanlış renk kart |

**Yeni Scriptler:**
- `[NEW] SwabMechanic.cs` — Swap + kuruma barı + tüp mekaniği
- `[NEW] WeaponSafetyStation.cs` — Şarjör ayırma simülasyonu
- `[NEW] FingerprintDusting.cs` — Tozlama + bant + kart eşleştirme
- `[NEW] DryingTimer.cs` — 5 saniyelik kuruma UI barı

### 🟩 MODÜL 4: Paketleme ve Mühür (Chain of Custody)

| Etkileşim | Obje | Mekanik | Metrik |
| :--- | :--- | :--- | :--- |
| Doğru Poşet Eşleştirme | 3 poşet tipi + deliller | Kanlı → Kağıt, Telefon → Faraday, vb. | -25: Kritik paketleme hatası |
| Mühürleme | Adli Mühür Bandı | Grab ile poşet ağzına sürtme | Görev adımı |
| Dijital İmza | VR Tablet/Form | Sanal klavye ile Memur adı + Tarih girişi | Form tamamlama süresi |

**Yeni Scriptler:**
- `[NEW] EvidencePackaging.cs` — Poşet-delil eşleştirme soket sistemi
- `[NEW] SealingMechanic.cs` — Bant ile mühürleme trigger'ı
- `[NEW] ChainOfCustodyForm.cs` — Dijital form + sanal klavye entegrasyonu

---

## Dosya Listesi Özeti

### Yeni Oluşturulacak Dosyalar (16 Script)
| # | Dosya | Açıklama |
| :--- | :--- | :--- |
| 1 | `SimulasyonRaporu.cs` | Firebase-ready veri modeli |
| 2 | `ModularTaskManager.cs` | Ana görev merkezi |
| 3 | `GorevTetikleyici.cs` | Objelere eklenen tetikleyici |
| 4 | `PPEItem.cs` | Koruyucu ekipman (Galoş/Maske/Eldiven) |
| 5 | `SafeWalkZone.cs` | Güvenli yürüyüş yol kontrolü |
| 6 | `NumeratorSocket.cs` | Numaratör-soket eşleştirme |
| 7 | `ForensicPhotoValidator.cs` | Fotoğraf çekim kuralları |
| 8 | `EvidenceProtection.cs` | Delilin bozulmasını algılama |
| 9 | `SwabMechanic.cs` | Biyolojik delil toplama |
| 10 | `WeaponSafetyStation.cs` | Silah güvenlik prosedürü |
| 11 | `FingerprintDusting.cs` | Parmak izi tozlama |
| 12 | `DryingTimer.cs` | Kuruma barı (UI) |
| 13 | `EvidencePackaging.cs` | Delil paketleme |
| 14 | `SealingMechanic.cs` | Mühürleme mekaniği |
| 15 | `ChainOfCustodyForm.cs` | Zincirleme kayıt formu |
| 16 | `AIUsageTracker.cs` | AI kullanım sayacı (KriminalAI dışından) |

### Değiştirilecek Dosyalar (Minimal)
| Dosya | Değişiklik | Risk |
| :--- | :--- | :--- |
| `PlayerState.cs` | +2 satır (sonSimulasyonRaporu field) | ⬇️ Çok Düşük |

### DOKUNULMAYACAK Dosyalar
`CoreGameManager.cs`, `QuizManager.cs`, `HandAppearanceManager.cs`, `TestKilitYoneticisi.cs`, `UIManager.cs`, `ActionValidator.cs`, `GameManager.cs`, `EvidenceItem.cs`, `FotografMakinesi.cs`, `KriminalAIController.cs`, `VirtualKeyboard.cs`, `VRPlayerManager.cs`, `AkilliKonumlandirici.cs`, `SinifaDonusKapisi.cs`, `GorevBitirici.cs`, `ModulSecici.cs`, `SeritGorevi.cs`, `SahneYenile.cs`, `EkipmanAktifEdici.cs`, `GloveItem.cs`

---

## User Review Required

> [!IMPORTANT]
> **Uygulama Stratejisi:** 16 scriptin tamamını tek seferde değil, **FAZ 1 önce** (4 temel script: SimulasyonRaporu, ModularTaskManager, GorevTetikleyici, PlayerState ekleme) yazıp test etmemizi, ardından FAZ 2'yi modül modül eklememizi öneriyorum. Bu şekilde her adımda compile error riski minimize edilir.

> [!WARNING]
> **Sahne Düzenlemeleri:** Yeni objeleri (Galoş, Maske, Numaratörler, Soketler) sahnelere eklemek için her modül sahnesine ayrıca girmem gerekecek. Şu an sadece `egitim_modul1` sahnesi var — diğer modül sahneleri (`modul2`, `modul3`, `modul4`) henüz oluşturulmuş mu? Yoksa yeni mi oluşturacağız?

## Open Questions

1. **Sahne Durumu:** `modul1.unity` sahnesi Modül 2 için mi, yoksa `egitim_modul1.unity`'nin yedeği mi? Modül 2, 3, 4 için sahneler mevcut mu?
2. **XR Interaction Toolkit versiyonu:** Projede `XRGrabInteractable` kullanılıyor. Soket sistemi için `XRSocketInteractor` mevcut mu? (Paket versiyonunu kontrol edeyim mi?)
3. **Onay:** FAZ 1 (temel altyapı: 4 script) ile başlamamı onaylıyor musunuz?

## Verification Plan

### Automated Tests
- Her yeni script yazıldıktan sonra `mcp_unityMCP_refresh_unity` ile compile kontrolü
- Console log'larında hata taraması

### Manual Verification
- FAZ 1 sonrası: `egitim_modul1` sahnesine ModularTaskManager eklenip Inspector'dan görev tanımı yapılabildiğinin testi
- Görev tamamlandığında UIManager'a mesaj gidip gitmediği
- Sahne bittiğinde SimulasyonRaporu'nun PlayerState'e yazılıp yazılmadığı
