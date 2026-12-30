using UnityEngine;

namespace FeelSandbox
{
    /// <summary>玩家血量：受击扣血、镜头震动、受伤音效与红屏反馈，归零后通知 RaidDirector</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public float maxHealth = 100f;

        public float Health { get; private set; }
        public bool IsDead { get; private set; }
        public float LastHitTime { get; private set; } = -99f;
        public PlayerCameraRig Rig { get; set; }

        public float Health01 => Mathf.Clamp01(Health / maxHealth);

        /// <summary>受击红屏强度 1 → 0（约 0.4 秒衰减）</summary>
        public float DamageFlash => Mathf.Clamp01(1f - (Time.time - LastHitTime) / 0.4f);

        void Awake()
        {
            Health = maxHealth;
        }

        public void ResetHealth()
        {
            Health = maxHealth;
            IsDead = false;
            LastHitTime = -99f;
        }

        public void TakeDamage(float dmg)
        {
            if (IsDead) return;
            var director = RaidDirector.Instance;
            if (director != null && !director.IsRaiding) return;

            Health = Mathf.Max(0f, Health - dmg);
            LastHitTime = Time.time;
            if (Rig != null) Rig.AddShake(0.55f);
            SandboxSfx.PlayHurt();

            if (Health <= 0f)
            {
                IsDead = true;
                if (director != null) director.NotifyPlayerDied();
            }
        }
    }
}
