using UnityEngine;

namespace TheLastGuest.EditorTools
{
    // Malikanenin büyütülmüş yerleşimi: eski koordinatı yenisine çeviren parça parça doğrusal harita.
    // X ve Z ayrı ayrı esnetilir; yükseklik (Y) değişmez. Böylece bitişik odalar bitişik kalır.
    //
    //  Hol + koridor (x -7..7, z 0..12)  : her kenar x1,414  -> alan 2 katı
    //  Salon (x -21..-7) ve kış bahçesi (x -27..-21): her kenar x1,414 -> alan 2 katı
    //  Kütüphane (x 7..19, z 0..12)      : z x1,414, x x1,06 -> alan 1,5 katı
    //  z 0..12 bandının kuzeyindeki odalar (çalışma odası, mutfak, yemek odası, bodrum) aynı boyda kalıp kayar.
    //  Bahçe (z < 0) kaymaz, sadece genişliği odalara uyar.
    //
    // "Malikaneyi Büyüt" sahneye bu haritayı uygular ve "_MansionLayout_v2" işaretini koyar.
    // Kapı ve mobilya araçları sabit koordinatlarını Map ile çevirir; işaret yoksa harita etkisizdir.
    public static class MansionLayout
    {
        public const string MarkerName = "_MansionLayout_v2";

        public const float Big = 1.41421356f;     // alan 2 katı
        public const float LibraryX = 1.0607f;    // 1,5 / 1,414: kütüphane alanı 1,5 katı

        // (eski sınır, yeni sınır) çiftleri; aralar doğrusal, uçların dışı kaydırılır
        private static readonly float[] XOld = { -27f, -21f, -7f, 7f, 19f };
        private static readonly float[] XNew = BuildX();
        private static readonly float[] ZOld = { 0f, 12f };
        private static readonly float[] ZNew = { 0f, 12f * Big };

        private static float[] BuildX()
        {
            // 0 sabit: holün ortası
            float h = 7f * Big;                       // hol yarı genişliği
            float salon = -h - 14f * Big;             // -21'in yeni yeri
            float wg = salon - 6f * Big;              // -27'nin yeni yeri
            float lib = h + 12f * LibraryX;           // 19'un yeni yeri
            return new[] { wg, salon, -h, h, lib };
        }

        public static bool Applied => GameObject.Find(MarkerName) != null;

        public static float RawX(float x) => Piecewise(x, XOld, XNew);
        public static float RawZ(float z) => Piecewise(z, ZOld, ZNew);

        // İşaret varsa çevirir, yoksa olduğu gibi döner (kapı/mobilya araçları için)
        public static float X(float x) => Applied ? RawX(x) : x;
        public static float Z(float z) => Applied ? RawZ(z) : z;
        public static Vector3 Map(Vector3 p) => Applied ? new Vector3(RawX(p.x), p.y, RawZ(p.z)) : p;

        // Bir noktadaki yerel esneme katsayısı
        public static float FactorX(float x) => Slope(x, XOld, XNew);
        public static float FactorZ(float z) => Slope(z, ZOld, ZNew);

        private static float Piecewise(float v, float[] a, float[] b)
        {
            if (v <= a[0]) return b[0] + (v - a[0]);
            for (int i = 0; i < a.Length - 1; i++)
                if (v <= a[i + 1])
                    return b[i] + (v - a[i]) * (b[i + 1] - b[i]) / (a[i + 1] - a[i]);
            return b[a.Length - 1] + (v - a[a.Length - 1]);
        }

        private static float Slope(float v, float[] a, float[] b)
        {
            if (v <= a[0] || v >= a[a.Length - 1]) return 1f;
            for (int i = 0; i < a.Length - 1; i++)
                if (v <= a[i + 1]) return (b[i + 1] - b[i]) / (a[i + 1] - a[i]);
            return 1f;
        }
    }
}
