using UnityEngine;

namespace TheLastGuest.NPC
{
    // "X saniyede Y metreden az ilerlediysem takıldım" kontrolü.
    // Ayrı sınıf, çünkü Patrol ve Chase de kullanacak.
    public class StuckDetector
    {
        private Vector3 lastPosition;
        private float timer;

        public void Reset(Vector3 position)
        {
            lastPosition = position;
            timer = 0f;
        }

        public bool IsStuck(Vector3 currentPosition, float checkInterval, float minProgress)
        {
            timer += Time.deltaTime;
            if (timer < checkInterval) return false;

            float moved = Vector3.Distance(currentPosition, lastPosition);
            Reset(currentPosition);
            return moved < minProgress;
        }
    }
}
