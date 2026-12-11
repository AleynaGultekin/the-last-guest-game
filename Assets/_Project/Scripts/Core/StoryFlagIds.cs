namespace TheLastGuest.Core
{
    // Hikâye bayraklarının adları tek yerde. Yazım hatası olmasın diye kodda hep bu sabitler kullanılır.
    // ScriptableObject'lerdeki (DialogueQuestion vb.) bayrak alanlarına da aynı metinler yazılır.
    public static class StoryFlagIds
    {
        // Bölüm 1
        public const string ReadSelimLetter = "readSelimLetter";            // Oyun başında Selim'in Kemal'e mektubu okundu
        public const string HeardInviteeName = "heardInviteeName";          // Kapı önünde "Doktor Erdem" konuşması dinlendi
        public const string EnteredMansion = "enteredMansion";              // Malikaneye girildi (Bölüm 2 başladı)
        public const string SawLeylaMuratArgument = "sawLeylaMuratArgument";

        // Bölüm 2
        public const string HeardMuratName = "heardMuratName";              // Salonda Murat'ın adı duyuldu
        public const string GuestQuestioned = "guestQuestioned";            // Yaklaşım B atlatıldı

        // Bölüm 3–4
        public const string MetKemal = "metKemal";
        public const string HasStudyKey = "hasStudyKey";
        public const string MuratSuspicious = "muratSuspicious";            // "Selim'i arıyorum" bir kez geçti
        public const string MuratWatching = "muratWatching";                // Zincir B sorusu soruldu → Murat Observe/Follow
        public const string MuratAlerted = "muratAlerted";

        // Kanıt zincirleri (EvidenceChainTracker yazar)
        public const string MotiveChainCompleted = "motiveChainCompleted";
        public const string TimelineChainCompleted = "timelineChainCompleted";

        // Gizli oda
        public const string DiscoveredSecretRoom = "discoveredSecretRoom";
        public const string FoundSelimBody = "foundSelimBody";

        // Sorulan sorular "asked:SORU_ID" biçiminde tutulur
        public const string AskedPrefix = "asked:";
        public static string Asked(string questionId) => AskedPrefix + questionId;
    }
}
