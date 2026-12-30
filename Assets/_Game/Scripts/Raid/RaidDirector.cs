using UnityEngine;
using UnityEngine.InputSystem;

namespace FeelSandbox
{
    public enum RaidState
    {
        Raiding,   // 行动中
        Extracted, // 撤离成功
        Dead,      // 阵亡
        Timeout,   // 超时未撤离
    }

    /// <summary>
    /// 一局"缩微摸金"的规则中枢：计时、补给箱按住搜索、撤离点停留判定、结算与重新部署。
    /// 所有交互进度都集中在这里驱动，补给箱/撤离点本身只负责数据与外观。
    /// </summary>
    public class RaidDirector : MonoBehaviour
    {
        public static RaidDirector Instance { get; private set; }

        [Header("规则")]
        [Tooltip("一局时限（秒）")]
        public float raidDuration = 240f;
        [Tooltip("在撤离点内需要停留的时间（秒）")]
        public float extractTime = 2.5f;

        // ---- 引用（由 PlaygroundBuilder 注入，不显示在 Inspector）----
        [HideInInspector] public Transform player;
        [HideInInspector] public FirstPersonController controller;
        [HideInInspector] public PlayerCameraRig rig;
        [HideInInspector] public WeaponController weapon;
        [HideInInspector] public HudController hud;
        [HideInInspector] public PlayerHealth health;
        [HideInInspector] public RaidInventory inventory;
        [HideInInspector] public ExtractionZone extraction;
        [HideInInspector] public Transform pickupsRoot;
        [HideInInspector] public Vector3 spawnPos = new Vector3(0f, 0.08f, -8f);
        [HideInInspector] public float spawnYaw = 0f;
        [HideInInspector] public EnemyGuard[] guards;
        [HideInInspector] public LootCrate[] crates;

        // ---- 对外状态（HUD 读取）----
        public RaidState State { get; private set; } = RaidState.Raiding;
        public bool IsRaiding => State == RaidState.Raiding;
        public float TimeLeft => _timeLeft;
        public float ExtractProgress => _extractProgress;
        public string PromptText => _promptText;
        public float PromptProgress => _promptProgress;

        public int TotalGuards => guards != null ? guards.Length : 0;

        public int AliveGuards
        {
            get
            {
                int n = 0;
                if (guards != null)
                    for (int i = 0; i < guards.Length; i++)
                        if (guards[i] != null && guards[i].Alive) n++;
                return n;
            }
        }

        public int LastRunCount { get; private set; }
        public int LastRunValue { get; private set; }
        public bool LastRunExtracted { get; private set; }
        public int BestValue { get; private set; }
        public bool IsNewRecord { get; private set; }

        public Transform PlayerTransform => player;
        public RaidInventory Inventory => inventory;
        public PlayerHealth Health => health;

        const string BestKey = "Raid.BestValue";

        float _timeLeft;
        float _extractProgress;
        string _promptText = "";
        float _promptProgress;

        void Awake()
        {
            Instance = this;
            BestValue = PlayerPrefs.GetInt(BestKey, 0);
            _timeLeft = raidDuration;
            FpsInput.InputBlocked = false;
        }

        void Start()
        {
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsRaiding)
            {
                if (dt <= 0f) return;
                _timeLeft -= dt;
                if (_timeLeft <= 0f)
                {
                    _timeLeft = 0f;
                    EndRun(RaidState.Timeout);
                    return;
                }
                UpdateInteraction(dt);
            }
            else
            {
                // 结算画面：SPACE 或 R 重新部署
                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame)) Restart();
            }
        }

        void UpdateInteraction(float dt)
        {
            _promptText = "";
            _promptProgress = 0f;

            // 找最近的未开补给箱
            LootCrate near = null;
            if (player != null && crates != null)
            {
                float best = float.MaxValue;
                Vector3 pp = player.position;
                for (int i = 0; i < crates.Length; i++)
                {
                    var c = crates[i];
                    if (c == null || c.Opened) continue;
                    Vector3 d = c.transform.position - pp;
                    if (Mathf.Abs(d.y) > 2.2f) continue;
                    float dist = new Vector2(d.x, d.z).magnitude;
                    if (dist > c.interactRange) continue;
                    if (dist < best)
                    {
                        best = dist;
                        near = c;
                    }
                }
            }

            // 撤离判定优先
            bool inZone = extraction != null && player != null && extraction.Contains(player.position);
            if (inZone)
            {
                _extractProgress += dt / Mathf.Max(0.1f, extractTime);
                _promptText = "正在撤离… 留在区域内不要离开";
                _promptProgress = Mathf.Clamp01(_extractProgress);
                if (_extractProgress >= 1f)
                {
                    _extractProgress = 1f;
                    EndRun(RaidState.Extracted);
                    return;
                }
            }
            else
            {
                _extractProgress = Mathf.MoveTowards(_extractProgress, 0f, dt * 1.6f);
            }

            // 补给箱交互：按住 F 累积进度
            if (!inZone && near != null)
            {
                bool hasSpace = inventory != null && inventory.HasSpace;
                _promptText = hasSpace ? "按住 F 搜索补给箱" : "背包已满 —— 前往撤离点带走物资";
                if (hasSpace && FpsInput.InteractHeld)
                {
                    near.InteractProgress += dt / Mathf.Max(0.1f, near.searchTime);
                    if (near.InteractProgress >= 1f)
                    {
                        near.InteractProgress = 1f;
                        OpenCrate(near);
                    }
                }
                else
                {
                    near.InteractProgress = Mathf.MoveTowards(near.InteractProgress, 0f, dt * 2.5f);
                }
                _promptProgress = Mathf.Clamp01(near.InteractProgress);
            }

            // 其它箱子的按住进度衰减
            if (crates != null)
            {
                for (int i = 0; i < crates.Length; i++)
                {
                    var c = crates[i];
                    if (c == null || c == near || c.Opened) continue;
                    c.InteractProgress = Mathf.MoveTowards(c.InteractProgress, 0f, dt * 2.5f);
                }
            }
        }

        void OpenCrate(LootCrate crate)
        {
            if (crate == null || crate.Opened) return;
            crate.Open();
            SandboxSfx.PlayOpen();

            bool overflowShown = false;
            for (int i = 0; i < crate.Items.Count; i++)
            {
                var item = crate.Items[i];
                if (inventory != null && inventory.Add(item)) continue;

                // 背包已满：剩余物品掉落在箱子旁，腾出格位后可以回来捡
                Vector3 off = new Vector3(Random.Range(-0.6f, 0.6f), 0.28f, Random.Range(0.75f, 1.05f));
                LootPickup.Spawn(crate.transform.position + off, item, pickupsRoot);
                if (!overflowShown && hud != null)
                {
                    hud.Toast("背包已满，剩余物资掉落在原地", new Color(1f, 0.62f, 0.45f, 1f));
                    overflowShown = true;
                }
            }
        }

        void OnItemAdded(LootItem item)
        {
            if (hud != null) hud.Toast("[" + item.Rarity + "] " + item.Name + "  +¥" + item.Value.ToString("N0"), item.Color);
            SandboxSfx.PlayPickup();
        }

        /// <summary>守卫被击杀时回调：掉落一件物资</summary>
        public void NotifyGuardKilled(EnemyGuard guard)
        {
            if (guard == null || pickupsRoot == null) return;
            Vector3 p = guard.transform.position + Vector3.up * 0.45f;
            LootPickup.Spawn(p, LootTable.RollDrop(), pickupsRoot);
        }

        public void NotifyPlayerDied()
        {
            if (IsRaiding) EndRun(RaidState.Dead);
        }

        void EndRun(RaidState state)
        {
            if (State != RaidState.Raiding) return;
            State = state;
            bool extracted = state == RaidState.Extracted;
            LastRunCount = inventory != null ? inventory.Count : 0;
            LastRunValue = inventory != null ? inventory.TotalValue : 0;
            LastRunExtracted = extracted;

            IsNewRecord = false;
            if (extracted && LastRunValue > BestValue)
            {
                BestValue = LastRunValue;
                IsNewRecord = true;
                PlayerPrefs.SetInt(BestKey, BestValue);
                PlayerPrefs.Save();
            }

            if (extracted) SandboxSfx.PlaySuccess(); else SandboxSfx.PlayFail();
            FpsInput.InputBlocked = true;
            FpsInput.Unlock();
            _promptText = "";
            _promptProgress = 0f;
        }

        /// <summary>重新部署：不重建场景，只把本局状态原地复位</summary>
        void Restart()
        {
            State = RaidState.Raiding;
            _timeLeft = raidDuration;
            _extractProgress = 0f;
            _promptText = "";
            _promptProgress = 0f;

            if (inventory != null) inventory.Clear();
            if (health != null) health.ResetHealth();

            if (player != null)
            {
                player.position = spawnPos;
                player.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
            }
            if (controller != null) controller.ResetMotion();
            if (rig != null) rig.ResetView();
            if (weapon != null) weapon.ResetWeapon();

            if (guards != null)
                for (int i = 0; i < guards.Length; i++)
                    if (guards[i] != null) guards[i].ResetGuard();

            if (crates != null)
                for (int i = 0; i < crates.Length; i++)
                    if (crates[i] != null) crates[i].ResetCrate();

            if (pickupsRoot != null)
                for (int i = pickupsRoot.childCount - 1; i >= 0; i--)
                    Destroy(pickupsRoot.GetChild(i).gameObject);

            if (hud != null) hud.ClearToasts();

            FpsInput.InputBlocked = false;
            FpsInput.Lock();
        }
    }
}
