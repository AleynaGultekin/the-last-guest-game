namespace TheLastGuest.Dialogue
{
    // LLM bu cevaba ne kadar dokunabilir?
    public enum LLMMode
    {
        FixedOnly,   // Hep sabit metin (riskli seçimler, sahneler)
        Rephrase,    // LLM sabit cevabı kendi üslubuyla söyler; saat/isim/olgu değişmez, anahtar kelimeler kontrol edilir
    }

    // Yanlış seçimde ne olur? (GDD 5.6)
    public enum FailMode
    {
        CallSecurity,     // NPC güvenliği çağırır; oyuncu saklanırsa kurtulur
        ImmediateCapture  // Görevli o an yakalar (kapı görevlisi, Kemal'in kefaleti)
    }
}
