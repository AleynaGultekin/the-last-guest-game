namespace TheLastGuest.Core
{
    // Checkpoint'e dönülünce sıfırlanması gereken her şey bunu uygular
    // (NPC'ler başlangıç noktasına ve ilk durumuna, alarm kapanır, vb.).
    // Kanıtlar ve hikâye bayrakları bunu UYGULAMAZ, çünkü korunmaları gerekir.
    public interface IResettable
    {
        void ResetToCheckpoint();
    }
}
