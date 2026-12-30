using UnityEngine;

namespace FeelSandbox
{
    /// <summary>本局战斗数据与命中反馈时间戳，由武器写入、HUD 读取</summary>
    public class SandboxStats : MonoBehaviour
    {
        public static SandboxStats Instance { get; private set; }

        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Kills { get; private set; }

        /// <summary>最近一次命中 / 击杀的时间（Time.time），HUD 用来做命中标记动画</summary>
        public float LastHitTime { get; private set; } = -99f;
        public float LastKillTime { get; private set; } = -99f;

        /// <summary>命中率 = 命中次数 / 射击次数（击杀的那一发也计入命中）</summary>
        public float Accuracy => Shots > 0 ? Mathf.Clamp01((float)Hits / Shots) : 0f;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void RegisterShot()
        {
            Shots++;
        }

        public void RegisterHit(bool kill)
        {
            Hits++;
            LastHitTime = Time.time;
            if (kill)
            {
                Kills++;
                LastKillTime = Time.time;
            }
        }
    }
}
