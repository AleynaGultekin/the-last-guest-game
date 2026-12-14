using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    // Personel: güvenliğe haber verir (oyuncunun son görüldüğü yer ile), "!" gösterir (S4c-3),
    // kısa süre bekler → Patrol.
    public class AlertSecurityState : NPCState
    {
        private readonly StaffController staff;
        private float timer;

        public AlertSecurityState(StaffController staff) : base(staff)
        {
            this.staff = staff;
        }

        public override string Name => "AlertSecurity";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            timer = npc.Settings.alertDuration;
            Vector3 lastSeen = npc.Vision.LastSeenPosition;

            // S4e: NPCAlertBroadcaster ile yakındaki güvenliğe de doğrudan haber verilecek
            if (CaptureSystem.Instance == null)
            {
                Debug.LogWarning($"[{npc.name}] Sahnede CaptureSystem yok, alarm verilemedi.", npc);
            }
            else if (CaptureSystem.Instance.AlarmActive)
            {
                Debug.Log($"[{npc.name}] Alarm zaten aktif, tekrar verilmedi.", npc);
            }
            else
            {
                CaptureSystem.Instance.RaiseAlarm(lastSeen, null);
                Debug.Log($"[{npc.name}] GÜVENLİĞE HABER VERDİ! Son görülen yer: {lastSeen}", npc);
            }
        }

        public override void Tick()
        {
            npc.FaceTowards(npc.Vision.LastSeenPosition);

            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(staff.Patrol);
        }
    }
}