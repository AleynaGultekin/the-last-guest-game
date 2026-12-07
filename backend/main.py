# The Last Guest – NPC diyalog backend'i
# Unity → POST /npc/reply → Claude API → doğrulanmış JSON → Unity
import json
import os
import traceback
from datetime import datetime
from pathlib import Path

import anthropic
from dotenv import load_dotenv
from fastapi import FastAPI
from pydantic import BaseModel

load_dotenv(override=True)  # backend/.env her zaman öncelikli (terminaldeki eski anahtarı ezer)

# ---- Ayarlar (.env'den) ----
CLAUDE_MODEL = os.getenv("CLAUDE_MODEL", "claude-opus-5-5")
CLAUDE_EFFORT = os.getenv("CLAUDE_EFFORT", "low")
MAX_TOKENS = int(os.getenv("MAX_TOKENS", "1024"))

# ---- Doğrulama kuralları ----
MAX_REPLY_CHARS = 400
FORBIDDEN_WORDS = ["yapay zeka", "dil modeli", "claude", "anthropic", "prompt"]
EMOTIONS = ["calm", "nervous", "angry", "afraid", "friendly"]
PLAYER_TONES = ["polite", "neutral", "accusing", "threatening"]

# ---- Log klasörü (.gitignore'da) ----
LOG_DIR = Path(__file__).parent / "logs"
LOG_DIR.mkdir(exist_ok=True)

client = anthropic.Anthropic()  # ANTHROPIC_API_KEY'i ortamdan kendisi okur
app = FastAPI()

# Claude'un uymak ZORUNDA olduğu JSON şeması (structured outputs)
RESPONSE_SCHEMA = {
    "type": "object",
    "properties": {
        "reply": {"type": "string"},
        "emotion": {"type": "string", "enum": EMOTIONS},
        "playerTone": {"type": "string", "enum": PLAYER_TONES},
        "followUp": {"type": "string"},
    },
    "required": ["reply", "emotion", "playerTone", "followUp"],
    "additionalProperties": False,
}


# ---- Unity'den gelen ve Unity'ye giden veri ----
class ChatMessage(BaseModel):
    role: str      # "user" (oyuncu) veya "assistant" (NPC)
    content: str


class NpcRequest(BaseModel):
    npcId: str
    systemPrompt: str              # Unity'deki PromptBuilder hazırlar
    history: list[ChatMessage] = []
    question: str


class NpcResponse(BaseModel):
    ok: bool
    reply: str = ""
    emotion: str = "calm"
    playerTone: str = "neutral"
    followUp: str = ""
    error: str = ""


def validate(data: dict) -> str | None:
    """Sorun varsa açıklamasını, yoksa None döndürür."""
    reply = data.get("reply", "").strip()
    if not reply:
        return "boş cevap"
    if len(reply) > MAX_REPLY_CHARS:
        return f"çok uzun cevap ({len(reply)} karakter)"
    lower = reply.lower()
    for word in FORBIDDEN_WORDS:
        if word in lower:
            return f"yasaklı kelime: {word}"
    return None


def ask_claude(req: NpcRequest) -> dict:
    messages = [m.model_dump() for m in req.history]
    messages.append({"role": "user", "content": req.question})

    response = client.messages.create(
        model=CLAUDE_MODEL,
        max_tokens=MAX_TOKENS,
        system=req.systemPrompt,
        messages=messages,
        output_config={
            "effort": CLAUDE_EFFORT,
            "format": {"type": "json_schema", "schema": RESPONSE_SCHEMA},
        },
    )
    text = next(block.text for block in response.content if block.type == "text")
    return json.loads(text)


def write_log(req: NpcRequest, result: dict | None, error: str) -> None:
    entry = {
        "time": datetime.now().isoformat(timespec="seconds"),
        "npcId": req.npcId,
        "question": req.question,
        "result": result,
        "error": error,
    }
    log_file = LOG_DIR / f"{datetime.now():%Y-%m-%d}.jsonl"
    with open(log_file, "a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


@app.get("/health")
def health():
    return {"ok": True, "model": CLAUDE_MODEL}


@app.post("/npc/reply", response_model=NpcResponse)
def npc_reply(req: NpcRequest):
    last_error = ""
    for attempt in range(2):  # 1 deneme + 1 yeniden deneme
        try:
            data = ask_claude(req)
                
        except Exception as e:  # ağ, anahtar, kota, JSON hatası...
            cause = e.__cause__ or e.__context__
            last_error = f"API hatası: {e} | sebep: {cause!r}"
            print(f"[deneme {attempt + 1}] {last_error}")
            traceback.print_exception(cause or e)
            continue

        problem = validate(data)
        if problem is None:
            write_log(req, data, "")
            return NpcResponse(ok=True, **data)
        last_error = problem

    # İki deneme de başarısız → Unity fallback cevabını gösterecek
    write_log(req, None, last_error)
    return NpcResponse(ok=False, error=last_error)