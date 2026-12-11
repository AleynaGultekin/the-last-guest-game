# M4 — Diyalog, yakalanma / Game Over ve LLM katmanı

Branch: `aleyna/m4-dialogue-capture-llm`

Bu milestone GDD'nin 4.6, 5.5, 5.6, 7.2–7.4 ve 8. bölümlerini koda döker:

- Tek görüşmede en fazla 2 soru sorulur. Sonra NPC "Şimdi müsaadenizle." der ve 60 sn bekletir. Yeni bir kanıt bulunursa beklemeden konuşulabilir.
- Başarıyla sorulan soru bir daha gösterilmez. Kanıt toplandıkça yeni sorular açılır.
- Riskli seçimde gereken bilgi yoksa NPC güvenliği çağırır. Saklanan oyuncu kurtulur, yakalanan oyuncu Game Over olur. Kapı görevlisi ve Kemal'in kefaletinde oyuncu o an yakalanır.
- Game Over'dan sonra son checkpoint'e dönülür. Kanıtlar, sorulan sorular ve bayraklar korunur. Sadece oyuncunun konumu ve `IResettable` olan şeyler (NPC'ler, alarm) sıfırlanır.
- LLM (Claude, backend üzerinden) cevapları her oynayışta farklı kelimelerle söyler ve bir takip sorusu önerir. Kanıt taşıyan cevaplarda saat, isim ve olgular kilitlidir. Doğrulamadan geçmeyen cevap gösterilmez, sabit metin gösterilir. Backend kapalıysa oyun sabit metinlerle sonuna kadar oynanır.

---

## 1. Ne eklendi?

| Klasör | Script | Görevi |
|---|---|---|
| Core | `StoryFlags` | Hikâye bayrakları (`metKemal`, `asked:Q_...`). Game Over'da silinmez. |
| Core | `StoryFlagIds` | Bayrak adlarının listesi (yazım hatası olmasın) |
| Core | `StoryCondition` | "Ne zaman açık?" şartı: bölüm, bayrak, kanıt. Sorular, kapılar, tetikler kullanır. |
| Core | `ChapterManager` | Şu anki bölüm (1–5). Bölüm değişince checkpoint'i günceller. |
| Core | `Checkpoint`, `CheckpointManager`, `IResettable` | Dönüş noktaları ve "Bölüm başından tekrar" |
| Core | `FailOutcome` (SO) | Kaybetme sonunun başlığı ve metni |
| Core | `GameOverController` | Game Over durumu, tekrar dene, ana menü |
| Core | `CaptureSystem` | Alarm → yakalanma akışı, saklanma, yedek güvenlik sayacı |
| Core | `HidingSpot` | Saklanma alanı (trigger) |
| Core | `ChapterTrigger` | Alana girince bölüm ilerlet / bayrak yaz |
| Core | `GameManager` (değişti) | Playing dışındaki durumlarda `Time.timeScale = 0` |
| Interaction | `Door` (değişti) | Yeni alan: `requiredFlag` (örn. `hasStudyKey`) |
| Evidence | `ChainDefinition` (SO), `EvidenceChainTracker` | Zincir A/B tamamlanınca bayrak yazar |
| NPC/Core | `NPCProfile` (SO) | Karakter bilgisi, bildiği gerçekler, kilitli sırlar, sabit replikler |
| Dialogue | `DialogueQuestion` (SO) | Bir soru veya riskli cevap seçeneği |
| Dialogue | `DialogueEncounter` (SO) | NPC'nin oyuncuya soru sorduğu riskli an |
| Dialogue | `DialogueNPC` | NPC'ye eklenir, `IInteractable` (E – Konuş) |
| Dialogue | `DialogueManager` | Tüm diyalog kuralları |
| Dialogue | `DialogueOptionProvider` | Şu an hangi sorular görünür? |
| Dialogue | `ConversationHistory` | NPC başına son 6 mesaj (LLM bağlamı) |
| Dialogue | `EncounterTrigger` | Alana girince NPC kendiliğinden konuşur (Kemal sahnesi) |
| LLM | `ILLMService`, `BackendLLMService` | Backend'e istek, 10 sn zaman aşımı, istek sınırı, backend kapalıysa atlama |
| LLM | `PromptBuilder` | Sistem prompt'u: kişilik + sadece bildikleri + kurallar |
| LLM | `LLMReplyValidator` | LLM cevabını kontrol eder (anahtar kelime, saat, yasaklı kelime) |
| LLM | `LLMSettings` | Çevrimdışı mod (PlayerPrefs) |
| UI | `DialogueUI`, `DialogueOptionButton` | Alt panel, daktilo efekti, 1–9 tuşları |
| UI | `GameOverUI` | Kararma + başlık + iki buton |
| UI | `AlarmHUD` | "Güvenlik çağrıldı! Saklan." uyarısı |

### Hazır veri (Assets/_Project/Data)

GDD'deki bütün metinler ScriptableObject olarak eklendi. Unity'de açınca Inspector'dan düzenleyebilirsin.

- `NPCProfiles/`: Leyla, Murat, Kemal, Ayşe, Nermin, Baran, Kapı Görevlisi, Konuk
- `Dialogue/<Karakter>/`: 23 soru: GDD 4.6'daki 21 soru, Nermin'in anahtar sorusu ve Murat'a "[Baskı yap]" (koşulları, sabit cevapları, LLM anahtar kelimeleri)
- `Dialogue/Encounters/`: 5 riskli an ve seçenekleri (GDD 5.6)
  - `ENC_GUARD_GATE` (Bölüm 1, kapı), `ENC_GUEST_WHO` (Bölüm 2, Yaklaşım B), `ENC_KEMAL_BAIL` (Bölüm 3 açılışı), `ENC_NERMIN_KEY` (anahtar), `ENC_MURAT_STUDY` (Bölüm 4, çalışma odası)
  - Murat'a "[Baskı yap]" seçeneği `Dialogue/Murat/Q_MURAT_PRESS` içinde
- `Evidence/`: K1–K11 ve D1–D3 (`evidenceId` = "K1", "D2" ...)
- `Chains/`: `CH_A_Motive` (K1+K3+D1), `CH_B_Timeline` (K2+D2+D3)
- `Outcomes/`: `FO_Ejected`, `FO_WrongAccusation`, `FO_MuratCaught`, `FO_ConfrontationFailed`, `FO_ArgumentCaught`

---

## 2. Sahne kurulumu (önce `_Sandbox_Dev1`, çalışınca `Mansion`)

### 2.1 `_Systems` objesi

1. Hierarchy'de zaten `GameManager` ve `EvidenceManager` olan obje varsa onu kullan. Yoksa **Create Empty** → adı `_Systems`.
2. **Add Component** ile şunları ekle:

| Bileşen | Inspector ayarı |
|---|---|
| `StoryFlags` | Starting Flags: `readSelimLetter` (mektup sahnesi gelene kadar). Test için buraya başka bayraklar da yazabilirsin. |
| `ChapterManager` | Start Chapter: **1** (test ederken 3 yapıp doğrudan Bölüm 3'ten başlayabilirsin) |
| `CheckpointManager` | Player: sahnedeki `Player`. Checkpoints: aşağıdaki CP1–CP4 |
| `GameOverController` | Main Menu Scene: `MainMenu` |
| `CaptureSystem` | Default Caught Outcome: `FO_Ejected`. Use Fallback Security: ✓. Fallback Search Seconds: **12** |
| `EvidenceChainTracker` | Chains: `CH_A_Motive`, `CH_B_Timeline` |
| `DialogueManager` | Ui: `DialogueCanvas` objesi (2.3). Llm Service: aynı objedeki `BackendLLMService`. Max Questions Per Talk **2**, Cooldown Seconds **60**, Max Pool Options **3** (riskli seçenekler bu sayıya dahil değil, hep görünür), Use Follow Ups ✓ |
| `BackendLLMService` | Base Url `http://127.0.0.1:8000`, Timeout **10**, Max Requests Per Game **80**, Retry After Failure **30** |

`GameManager`'daki Player Movement ve Player Look alanları zaten atalı olmalı (M1b).

### 2.2 Checkpoint'ler

Her biri için **Create Empty** → `Checkpoint` bileşeni ekle. Objeyi zemine koy, mavi ok (Z) oyuncunun bakacağı yöne baksın.

| Obje adı | Checkpoint Id | Chapter | Nereye? (GDD 7.3) |
|---|---|---|---|
| `CP1_Garden` | CP1 | 1 | Bahçe kapısının önü |
| `CP2_Entrance` | CP2 | 2 | Malikanenin içi, giriş noktası |
| `CP3_Salon` | CP3 | 3 | Salon, Kemal tetik alanının **dışında** |
| `CP4_StudyKey` | CP4 | 4 | Personel koridoru, Nermin'in yanı |

Sonra `_Systems` → `CheckpointManager` → Checkpoints listesine dördünü sırayla sürükle.

### 2.3 Diyalog paneli (`DialogueCanvas`)

1. **GameObject → UI → Canvas**. Adı `DialogueCanvas`. Canvas Scaler: **Scale With Screen Size**, 1920×1080, Match 0.5. Sahnede `EventSystem` olduğunu kontrol et (Mansion'da var; modülü **InputSystemUIInputModule** olmalı).
2. `DialogueCanvas`'a sağ tık → **UI → Panel**. Adı `DialoguePanel`. Rect Transform: Anchor **bottom-stretch**, Height **320**, Color siyah, Alpha ~200.
3. `DialoguePanel` içine:
   - **UI → Image**, adı `Portrait`. Sol kenar, 220×220.
   - **UI → Text - TextMeshPro**, adı `NameLabel`. Portrenin sağı, üst satır, Font Size 32, Bold.
   - **UI → Text - TextMeshPro**, adı `LineLabel`. İsmin altı, genişlik ~1100, Font Size 28, Wrapping açık.
   - **UI → Text - TextMeshPro**, adı `Loading`. Metni `…`, Font Size 40. `LineLabel`'ın üstüne koy.
   - **Create Empty**, adı `Options`. Sağ tarafa yerleştir (genişlik ~600). **Add Component → Vertical Layout Group** (Spacing 8, Child Control Size: Width ✓ Height ✓, Child Force Expand Width ✓ Height ✗) ve **Content Size Fitter** (Vertical Fit: Preferred Size).
4. **Seçenek butonu prefab'ı:** `Options` içine **UI → Button - TextMeshPro** ekle, adı `OptionButton`. Layout Element ekle (Min Height 48). İçindeki yazının Alignment'ı sol, Font Size 24. Kök objeye `DialogueOptionButton` ekle, Label alanına içindeki Text'i sürükle. Sonra `OptionButton`'ı `Assets/_Project/Prefabs/UI` klasörüne sürükleyip prefab yap ve sahnedekini sil.
5. `DialogueCanvas`'a `DialogueUI` ekle ve alanları doldur: Panel = `DialoguePanel`, Portrait, Name Label, Line Label, Loading Indicator = `Loading`, Options Container = `Options`, Option Prefab = `OptionButton` prefab'ı. Characters Per Second **45**.

`DialogueUI`, `DialogueCanvas` üzerinde olmalı, `DialoguePanel` üzerinde değil (panel kapanınca script kapanmasın).

**Türkçe karakter kontrolü:** `LineLabel`'a "ğüşıöçİ" yaz. Kare görürsen: **Window → TextMeshPro → Font Asset Creator** ile LiberationSans.ttf'ten **Dynamic** bir font asset oluştur ve tüm TMP yazılarında onu kullan.

### 2.4 Game Over ekranı

1. **UI → Canvas**, adı `GameOverCanvas`, **Sort Order 10** (diyaloğun üstünde).
2. İçine **UI → Panel**, adı `GameOverPanel`, tam ekran, siyah, Alpha 230. Panele **Canvas Group** ekle.
3. Panelin içine: `Title` (TMP, Font Size 64), `Message` (TMP, Font Size 28), `RetryButton` (Button - TMP, yazısı "Bölüm başından tekrar"), `MenuButton` (yazısı "Ana menü").
4. `GameOverCanvas`'a `GameOverUI` ekle: Panel = `GameOverPanel` (Canvas Group), Title Label, Message Label, Retry Button, Main Menu Button. Fade Seconds **1.2**.

Butonların OnClick listesine Inspector'dan bir şey ekleme. Script kendisi bağlıyor.

### 2.5 Alarm uyarısı

1. Mevcut `Canvas` (InteractPrompt'un olduğu) içine **Create Empty**, adı `AlarmBanner`, üst orta. İçine bir TMP yazı, adı `AlarmText` (kırmızı, Font Size 32).
2. **`Canvas`'a** (AlarmBanner'a değil) `AlarmHUD` ekle: Root = `AlarmBanner`, Label = `AlarmText`.

### 2.6 Saklanma yerleri

Dolap, perde arkası gibi yerlere **Create Empty** → **Box Collider** (**Is Trigger** ✓) → `HidingSpot`. Scene görünümünde mavi kutu olarak görünür. Bölüm 2'deki tartışma koridoruna ve salona en az birer tane koy.

### 2.7 NPC'lere diyalog eklemek

NPC objesine (Sinem'in `NPCController`'ı olan obje) `DialogueNPC` ekle. Layer **NPC** olmalı ve bir Collider olmalı. `InteractionSystem`'in Interact Mask'ında **NPC** işaretli olmalı.

| NPC | Profile | Questions | Encounters | Talk Condition |
|---|---|---|---|---|
| Leyla | `NPC_leyla` | `Dialogue/Leyla` klasöründeki 5 soru | – | Min Chapter 3 |
| Murat | `NPC_murat` | `Dialogue/Murat` klasöründeki 7 soru | – | Min Chapter 3 |
| Kemal | `NPC_kemal` | `Dialogue/Kemal` klasöründeki 5 soru | `ENC_KEMAL_BAIL` | Min Chapter 3 |
| Ayşe | `NPC_ayse` | `Dialogue/Ayse` 2 soru | – | Min Chapter 3 |
| Nermin | `NPC_nermin` | `Dialogue/Nermin` 2 soru | – | Required Flags: `metKemal` |
| Baran | `NPC_baran` | `Dialogue/Baran` 2 soru | – | Min Chapter 3 |
| Kapı görevlisi | `NPC_guard` | – | `ENC_GUARD_GATE` | – |
| Genel konuklar | `NPC_guest` | – | `ENC_GUEST_WHO` | – |

Klasördeki tüm soruları seçip Questions listesinin başlığına sürüklersen hepsi tek seferde eklenir.

### 2.8 Tetik alanları

| Obje | Bileşen | Ayar |
|---|---|---|
| Kapı önündeki konuk grubu yanında, ~4 m küp | `ChapterTrigger` | Set Flags: `heardInviteeName`, Set Chapter 0 |
| Diğer giriş yolları (servis kapısı, kış bahçesi) içeride | `ChapterTrigger` | Condition: Max Chapter 1. Set Chapter **2**, Set Flags: `enteredMansion` |
| Salonda Murat'ın adının duyulduğu grup | `ChapterTrigger` | Condition: Min Chapter 2. Set Flags: `heardMuratName` |
| Tartışmadan kaçtıktan sonra salon girişi | `ChapterTrigger` | Condition: Min Chapter 2. Set Chapter **3** |
| Salonda Kemal'in yakınında | `EncounterTrigger` | Npc: Kemal'in `DialogueNPC`'si. Encounter: `ENC_KEMAL_BAIL` |

Ana kapı: kapının `Door` bileşeninde **Required Flag** = `enteredMansion`. Çalışma odası kapısı: **Required Flag** = `hasStudyKey`.

Tüm tetik objelerinde Box Collider **Is Trigger** ✓ olmalı.

---

## 3. LLM'i çalıştırmak

1. Backend'i başlat (backend/README.md): `cd backend && source .venv/bin/activate && python -m uvicorn main:app --host 127.0.0.1 --port 8000`
2. Play'e bas. Console'da `[LLM] Backend hazır` görmelisin.
3. Backend kapalıysa Console'da bir uyarı çıkar ve oyun sabit metinlerle devam eder. Bu normal davranış, hata değil.

**Tutarlılık nasıl korunuyor?**

- **Sabit içerik, değişen üslup:** Her sorunun `answerText`'i gerçektir. LLM'e "bu cevabı kendi üslubunla söyle, saat ve isimleri koru" denir.
- **Anahtar kelime kontrolü:** `requiredKeywords` (örn. Nermin için `21:55|ona beş kala`, `Murat`, `çalışma oda`) LLM cevabında yoksa sabit metin gösterilir.
- **Saat kontrolü:** LLM sabit cevapta olmayan bir saat yazarsa (örn. 21:40) cevap reddedilir.
- **Bilgi sınırı:** Her karakterin prompt'unda sadece kendi `knownFacts`'i var. Kilitli sırlar (`unlockableFacts`) şartı sağlanmadan prompt'a hiç girmez (örn. Leyla'nın vakıf bilgisi K3 bulunmadan girmez).
- **Riskli seçimler LLM'e kapalı:** Kapı, Kemal, Nermin, Murat seçenekleri `FixedOnly`. Sonucu sadece `successCondition` belirler.
- **Takip sorusu:** LLM'in önerdiği soru en fazla 80 karakter, `?` ile biter, saat içermez, havuzdaki bir soruya benzemez. Cevabında saat ve yasaklı kelime (ceset, öldürdü, gizli geçit, zimmet...) olamaz. Geçmezse karakterin `deflectLines`'ından biri söylenir.
- **Murat:** Prompt'unda sadece kendi yalanı (21:15'ten beri salondaydım) ve "inkâr et, Baran'ı işaret et" kuralı var. Gerçek prompt'a girmez. Böylece LLM yanlışlıkla itiraf edemez. GDD 7.4 "Murat'ın prompt'u gerçeği içerir" diyor; bunu bilerek daha güvenli tarafta tuttum. İstersen `NPC_murat` → Unlockable Facts'e iki zincir tamamken açılan bir gerçek satırı eklenebilir.

---

## 4. Test listesi

Önce **Bölüm 3'ten test** et: `ChapterManager` Start Chapter 3, `StoryFlags` Starting Flags'e `readSelimLetter` ve `metKemal` ekle.

- [ ] Leyla'ya E → panel açılır, oyuncu duramaz, imleç görünür, NPC'ler durur.
- [ ] 1–9 tuşları ve fare ile seçim yapılıyor. Space/tık daktilo efektini atlatıyor.
- [ ] 2 soru sonra "Şimdi müsaadenizle." ve görüşme kapanıyor. Hemen tekrar E → "Az önce konuştuk..." çıkıyor.
- [ ] Sorulan soru bir daha görünmüyor.
- [ ] Sahneye `EV_K3` atanmış bir `EvidencePickup` küpü koy ve topla → Leyla'da "Yeni vasiyette neyin değiştiğini..." açılıyor, beklemeden konuşulabiliyor. Cevap sonrası Console'da `Kanıt toplandı: Leyla: Vakıf Denetimi`.
- [ ] Ayşe'den D2'yi al → Nermin'de anahtar sorusu → "Ayşe Hanım..." seçeneği görünüyor ve anahtar veriliyor. Çalışma odası kapısı açılıyor. Console'da Bölüm 4 ve CP4.
- [ ] D2 olmadan Nermin'e "Murat Bey'den şüpheleniyorum" → panel kapanınca "Güvenlik çağrıldı! Saklan" ve 12 sn sayaç. Saklanma alanına girersen "Saklanıyorsun..." ve alarm biter. Girmezsen Game Over: "Malikaneden atıldın".
- [ ] Game Over → "Bölüm başından tekrar" → CP'de doğuyorsun. Toplanan kanıtlar ve sorulan sorular duruyor.
- [ ] Murat'a zincir yokken "[Baskı yap]" → güvenlik çağrılıyor.
- [ ] Bölüm 1 testi: Start Chapter 1, Kapı görevlisi → `heardInviteeName` yokken sadece kaybettiren seçenekler ve "Boş verin" var. Kaybettiren seçenek → hemen Game Over. Konuşmayı dinleyip gelince "Doktor Erdem..." çıkıyor, Bölüm 2 başlıyor, ana kapı açılıyor.
- [ ] Backend açıkken aynı soruyu iki ayrı oyunda sor: cümleler farklı, saatler ve isimler aynı. Bazen ek bir takip sorusu seçeneği çıkıyor.
- [ ] Backend kapalıyken her şey aynı şekilde oynanıyor, Console'da kırmızı hata yok.

---

## 5. Sinem için bağlantı noktaları

NPC/AI kodu Sinem'in. Bu milestone sadece çağırabileceği fonksiyonları ekler.

```csharp
// Diyalog başlayınca NPC Talk durumuna geçsin, bitince eski durumuna dönsün
DialogueManager.Instance.OnConversationStarted += npcId => { if (npcId == profile.npcId) ... };
DialogueManager.Instance.OnConversationEnded   += npcId => { ... };
DialogueManager.Instance.OnNpcLine += (npcId, emotion) => { /* animasyon */ };

// Güvenlik NPC'si
void OnEnable()  { CaptureSystem.RegisterSecurity(); CaptureSystem.OnAlarmRaised += GoToAlarm; }   // Respond
void OnDisable() { CaptureSystem.UnregisterSecurity(); CaptureSystem.OnAlarmRaised -= GoToAlarm; }
CaptureSystem.Instance.CatchPlayer();        // Escort: oyuncuya 1,2 m'den yaklaştı
CaptureSystem.Instance.ClearAlarm();         // Search 15 sn bitti, bulunamadı
CaptureSystem.Instance.IsPlayerHidden        // VisionSensor: saklanan oyuncu görülmez

// Murat
DialogueManager.Instance.StartEncounter(muratDialogueNpc, encMuratStudy);   // çalışma odasında oyuncuyu bulunca
CaptureSystem.Instance.CatchPlayer(foMuratCaught);                          // gizli geçitte Confront
StoryFlags.Instance.Has(StoryFlagIds.MuratWatching)                         // Observe/Follow'a geçiş şartı

// Checkpoint'te sıfırlanma: NPCController IResettable uygulayıp ResetToCheckpoint()'te
// başlangıç konumuna (Agent.Warp) ve ilk durumuna dönmeli.
```

Sahnede güvenlik NPC'si yokken `CaptureSystem`'in yedek sayacı yakalanmayı yapar. Sinem'in güvenliği `RegisterSecurity()` çağırınca sayaç otomatik devre dışı kalır.

---

## 6. Sonraki adım

M5: Suçlama ekranı ve yüzleşme (GDD 5.3–5.4), Kanıt Günlüğü, ana menü ve ayarlar menüsündeki "Çevrimdışı mod" toggle'ı (`LLMSettings.OfflineMode`).
