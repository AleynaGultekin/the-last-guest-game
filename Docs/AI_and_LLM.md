# The Last Guest – NPC Yapay Zekâsı, Diyalog ve LLM Entegrasyonu

**Hazırlayan:** Sinem (Developer 2)
**Kapsam:** NPC davranışları (FSM), algı sistemleri, yakalanma/checkpoint, diyalog akışı, LLM entegrasyonu ve Python backend.

---

## 1. Genel Mimari

```
Oyuncu ──► Algı (Vision / Hearing / Noise) ──► NPCController ──► NPCStateMachine ──► Durum (State)
                                                     │
                                                     └──► NPCAnimatorBridge ──► Animator (Idle/Walk/Run, Talk, Point…)

Oyuncu ──► DialogueNPC ──► DialogueManager ──► BackendLLMService ──► Python backend (127.0.0.1:8000) ──► Claude API
                                 ▲                                                   │
                                 └──────── LLMReplyValidator ◄───────────────────────┘
                                          (geçersizse sabit cevap / fallback)
```

---

## 2. NPC Davranışları – Sonlu Durum Makinesi (FSM)

Her NPC bir **NPCController** ve bir **NPCStateMachine** kullanır. Her davranış ayrı bir `NPCState` sınıfıdır; makine aynı anda tek bir durumu çalıştırır ve durumlar arası geçişi yönetir. Ayarlar `NPCBehaviourSettings` (ScriptableObject) üzerinden Inspector'dan değiştirilebilir.

| NPC tipi | Controller | Durumlar |
|---|---|---|
| Ortak | `NPCController` | `IdleState`, `WanderState`, `ObserveState` |
| Personel (Garson) | `StaffController` | `PatrolState`, `SuspiciousState`, `InvestigateState`, `PlayerDetectedState`, `AlertSecurityState` |
| Güvenlik | `SecurityController` | `GuardState`, `RespondState`, `ChaseState`, `SearchState`, `EscortState` |
| Misafir grubu | `GuestController`, `GuestGroup` | `TalkingState`, `PlayerApproachingState`, `PlayerLeavingState`, `SilentState`, `LookAtNoiseState` |
| Murat (şüpheli) | `MuratController` | `SocializeState`, `MuratObserveState`, `MuratFollowState`, `MuratConfrontState`, `MuratTalkState` |

**Yardımcı sistemler**
- **NPCAlertBroadcaster:** Bir NPC oyuncuyu fark ettiğinde belirli yarıçaptaki diğer NPC'lere (örn. güvenliğe) uyarı yayar.
- **StuckDetector:** NavMeshAgent bir yerde takılırsa algılar ve NPC'yi kurtarır.
- **StaffIndicator:** Personelin şüphe durumunu oyuncuya görsel olarak gösterir.
- **MuratZone / RestrictedArea:** Belirli alanlara girildiğinde NPC tepkisini tetikler.

---

## 3. Algı Sistemleri

- **VisionSensor:** Görüş mesafesi, görüş açısı ve engel (raycast) kontrolüyle oyuncuyu görür.
- **HearingSensor:** `NoiseSystem` üzerinden yayılan sesleri duyar; ses mesafesine göre tepki verir.
- **NoiseSystem / PlayerNoiseEmitter:** Oyuncunun koşma, kapı açma gibi eylemleri ses olayları üretir.
- **HidingSpot:** Oyuncu saklandığında NPC'lerin görüşünden çıkar.

---

## 4. Yakalanma ve Checkpoint

- **CaptureSystem:** Güvenlik oyuncuyu yakaladığında yakalanma akışını başlatır.
- **CheckpointManager / Checkpoint:** Oyuncu son checkpoint'e geri döner, NPC'ler başlangıç noktalarına sıfırlanır (`ResetToCheckpoint`).
- **Koruma süresi (grace period):** Sıfırlamadan sonra NPC'ler oyuncuyu **3 saniye** boyunca görmezden gelir. Bu sayede oyuncu checkpoint'te hemen tekrar yakalanmaz (yakalanma döngüsü engellenir).

---

## 5. Animasyon

- Karakterler **Mixamo**'dan alınmış Humanoid modellerdir; tüm NPC'ler aynı Animator Controller'ı (`NPC_Locomotion`) paylaşır (Humanoid retargeting).
- **NPC_Locomotion:** `Speed` parametresine bağlı blend tree (0 Idle / 1.5 Walk / 4 Run) + `Talk`, `LookAround`, `Point` durumları (`IsTalking`, `IsSuspicious`, `Point` parametreleri).
- **NPCAnimatorBridge:** NavMeshAgent hızını ve FSM durumunu Animator parametrelerine aktarır. Root Motion kapalıdır; hareketi NavMeshAgent yönetir.

---

## 6. Diyalog Sistemi

Konuşulabilen her NPC'de **DialogueNPC** bileşeni vardır: bir **Profile** (karakter kişiliği), bir **Questions** listesi ve **Encounters** (özel sahneler).

**Konuşma akışı (`DialogueManager.RunConversation`):**
1. Aktif bir **Encounter** varsa önce o oynatılır.
2. NPC'nin **Talk Condition**'ı sağlanmıyorsa (örn. `Min Chapter`), NPC sadece kısa bir cümle (bark) söyler.
3. NPC **cooldown**'daysa meşgul cümlesi söyler. Yeni bir delil bulunduysa cooldown beklenmez.
4. Aksi halde **soru listesi** açılır.

**Soru filtreleme (`DialogueOptionProvider`):** Bir soru, `Show Condition` sağlanıyorsa ve (`Hide After Asked` açıksa) daha önce sorulmadıysa listede görünür. Sorular önceliğe (`Priority`) göre sıralanır.

**Hikâye koşulları (`StoryCondition`):** Min/Max Chapter, gerekli/yasak bayraklar (flags) ve gerekli deliller (evidence). `Max Chapter = 0` sınır yok demektir.

---

## 7. LLM Entegrasyonu

Oyuncu soruyu **listeden seçer**; serbest metin yazılmaz. Bu, hikâyenin kontrol altında kalmasını sağlar.

Her sorunun (`DialogueQuestion`) içinde:
- **Answer Text:** Senaristin yazdığı doğru cevap (ipucunu taşır).
- **LLM Mode – Rephrase:** LLM bu cevabı NPC'nin kişiliği ve duygusuyla **yeniden söyler**.
- **Required Keywords:** LLM cevabında mutlaka geçmesi gereken kelimeler (saat, yer gibi ipuçları).
- **Grants Evidence / Sets Flags:** Soru sorulunca kazanılan delil ve bayraklar.

**Güvenlik katmanı – `LLMReplyValidator`:**
LLM cevabı zorunlu anahtar kelimeleri içermiyorsa, karakterden çıkıyorsa ya da biçim hatalıysa reddedilir ve **Answer Text olduğu gibi gösterilir**. Böylece LLM ipucunu bozamaz ya da yanlış bilgi veremez. Takip soruları (`followUp`) da aynı doğrulamadan geçer.

**Örnek (oyun içi test):**
> Soru: "Bu gece Murat Bey'i nerelerde gördünüz?"
> Nermin (3.0 sn, *afraid*): "Efendim, saat 21:55'te Murat Bey'i çalışma odasının kapısından çıkarken gördüm. Sonra salonda 'dokuzu çeyrek geçeden beri buradayım' dediğini duydum. Lütfen bunu benden duyduğunuzu ona söylemeyin."

---

## 8. Python Backend

Unity, API anahtarını **hiç görmez**. Anahtar yalnızca yerel backend'de durur.

- **Teknoloji:** FastAPI + uvicorn (`backend/main.py`)
- **Adres:** yalnızca `127.0.0.1:8000` (dışarıya açık değil)
- **Uç noktalar:**
  - `GET /health` → `{"ok": true, "model": "..."}`
  - `POST /npc/reply`
    - İstek: `{ npcId, systemPrompt, history[], question }`
    - Cevap: `{ ok, reply, emotion, playerTone, followUp, error }`
- **Loglar:** `backend/logs/`

### Kurulum ve çalıştırma
```bash
cd backend
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
cp .env.example .env        # .env içine ANTHROPIC_API_KEY yazılır
python -m uvicorn main:app --host 127.0.0.1 --port 8000
```
Kontrol: `curl -s http://127.0.0.1:8000/health`

> `backend/.env` **asla commit edilmez** (`.gitignore` içinde).

---

## 9. Fallback (Backend / İnternet Yoksa)

Backend kapalıysa ya da cevap zaman aşımına uğrarsa oyun **çökmez**:
- Unity bağlantı hatasını yakalar ve Console'a uyarı yazar (`[Backend] Ulaşılamadı … → fallback gösterilecek`).
- NPC, sorunun **Answer Text**'ini (senaryodaki sabit cevabı) gösterir.
- Oyun tamamen LLM olmadan da baştan sona oynanabilir.

**Ölçülen değerler:** LLM cevabı ~3–5 sn; backend kapalıyken fallback ~0.7 sn.

---

## 10. Karakter Modelleri – Kaynak

Karakter modelleri ve animasyonlar **Adobe Mixamo**'dan alınmıştır (https://www.mixamo.com):
- Lewis (Garson), Josh (Güvenlik), Joe (Murat), Leonard ve Suzie (Misafirler / Leyla)
