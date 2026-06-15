# VR Olay Yeri İnceleme Eğitimi Simülasyonu

Sanal gerçeklik (VR) ortamında **adli olay yeri inceleme** eğitimi veren bir Unity projesi. Kullanıcı; kişisel koruyucu ekipmanları (eldiven, maske, galoş) giyer, olay yerini güvenlik şeridiyle çevirir, delilleri usulüne uygun toplar ve her modül sonunda bilgi testine girer. Bir yapay zekâ destekli "kriminal asistan" karakteri kullanıcıya rehberlik eder.

> ⚠️ **Bu depo yalnızca kaynak kodu içerir (hafif sürüm).**
> Üçüncü parti Asset Store paketleri, 3D modeller, ses/animasyon dosyaları ve Firebase native eklentileri boyut nedeniyle dahil **edilmemiştir**. Bu yüzden depo Unity'de tek başına derlenmez; amacı geliştirilen kodun ve sahne yapısının incelenmesidir.

## 🎯 Özellikler

- **Modüler eğitim akışı** — 4 ayrı eğitim modülü (`egitim_modul1..4`) ve sınıf ortamı sahneleri
- **Kişisel koruyucu ekipman (PPE) sistemi** — eldiven, maske, galoş giyme mantığı ve görsel geri bildirim
- **Delil toplama ve doğrulama** — adım bazlı görev takibi ve aksiyon doğrulama
- **Modüler sınav / quiz sistemi** — her modül için kilitlenebilir testler
- **Yapay zekâ asistanı** — Groq API üzerinden çalışan kriminal danışman karakteri
- **Görev & metrik sistemi** — performans takibi ve simülasyon raporu

## 🛠️ Kullanılan Teknolojiler

| Alan | Teknoloji |
| :--- | :--- |
| Motor | Unity **2022.3.60f1** (LTS) |
| VR | XR Interaction Toolkit, XR Hands, Meta Quest |
| Backend | Firebase |
| Yapay Zekâ | Groq API |
| Dil | C# |

## 📂 Depo İçeriği

```
Assets/
├── Scripts/ , Scriptler/ , AI_Scripts/   # C# kaynak kodu (68 script)
├── Scenes/                               # Eğitim ve sınıf sahneleri
├── prefablar/ , Prefabs/                 # Proje prefab'ları
└── Settings/                             # Render/proje ayarları
ProjectSettings/                          # Unity proje ayarları
Packages/                                 # Paket bağımlılıkları (manifest)
*.md                                      # Mimari & uygulama planları
```

## 🧩 Mimari

Sistem singleton tabanlı yöneticiler etrafında kurgulanmıştır:

- `CoreGameManager` — modül ilerlemesi ve genel oyun durumu (singleton)
- `PlayerState` — ekipman/nesne hafızası ve modül tamamlama durumu
- `QuizManager` / `TestKilitYoneticisi` — sınav ve kilit yönetimi
- `HandAppearanceManager` — eldiven/PPE görsel yönetimi
- `KriminalAIController` — yapay zekâ danışman entegrasyonu

Detaylı mimari için: [`implementation_plan.md`](implementation_plan.md), [`gorev_takip_implementation_plan.md`](gorev_takip_implementation_plan.md) ve `system_architecture_dbr.png`.

## 🚀 Projeyi Çalıştırma (tam sürüm için)

Bu hafif depo asset'leri içermediği için doğrudan çalıştırılamaz. Tam çalışır projeyi kurmak için gerekli üçüncü parti paketler Unity Package Manager / Asset Store üzerinden tekrar içe aktarılmalıdır.

1. Unity **2022.3.60f1** ile açın
2. Eksik paketleri (XR Interaction Toolkit, Firebase SDK, TextMesh Pro vb.) içe aktarın
3. `Assets/Scenes/sinif_egitimi_guncel.unity` sahnesini açın

---

🎓 Sanal Gerçeklik dersi proje çalışması — Olay Yeri İnceleme Eğitimi.
