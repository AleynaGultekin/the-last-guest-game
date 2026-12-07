# The Last Guest – NPC diyalog backend'i

Unity → `POST /npc/reply` → Claude API → doğrulanmış JSON → Unity.
API anahtarı sadece bu klasördeki `.env` dosyasında durur; Unity'de anahtar yoktur.

## Kurulum (bir kez)
```bash
cd backend
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
cp .env.example .env   # sonra .env içine gerçek ANTHROPIC_API_KEY yazılır
```

## Çalıştırma
```bash
cd backend
source .venv/bin/activate
python -m uvicorn main:app --host 127.0.0.1 --port 8000
```
> `uvicorn` yerine `python -m uvicorn` kullan: conda kuruluysa yanlış ortam çalışabiliyor.

## Test
```bash
curl -s http://127.0.0.1:8000/health
```

## Uç nokta
`POST /npc/reply` → `{npcId, systemPrompt, history[], question}`
Cevap → `{ok, reply, emotion, playerTone, followUp, error}`.
`ok:false` ise Unity fallback cevabını gösterir. Her istek `backend/logs/` altına yazılır (git'e girmez).