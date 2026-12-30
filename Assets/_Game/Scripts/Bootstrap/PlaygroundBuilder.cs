using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeelSandbox
{
    /// <summary>
    /// 用代码搭出整个"缩微摸金"小图：氛围灯光、风格化几何场地、玩家与相机、程序化枪械、
    /// 巡逻守卫、补给箱、掉落物容器、撤离点、HUD 与局内规则中枢 RaidDirector。
    /// 不依赖任何场景/Prefab 资源，运行时由 PlaygroundBootstrap 调用。
    /// </summary>
    public static class PlaygroundBuilder
    {
        public static readonly Vector3 PlayerSpawn = new Vector3(0f, 0.08f, -8f);
        public static readonly Vector3 ExtractionPos = new Vector3(-19f, 0f, 18f);

        public static void Build()
        {
            var root = new GameObject("~FeelSandbox");
            var stats = root.AddComponent<SandboxStats>();
            FpsInput.InputBlocked = false;

            SetupAtmosphere();

            var arena = new GameObject("Arena").transform;
            arena.SetParent(root.transform, false);
            BuildArena(arena);

            BuildPlayer(root.transform, out var rig, out var controller, out var weapon, out var cam, out var health, out var inventory);

            var pickupsRoot = new GameObject("Pickups").transform;
            pickupsRoot.SetParent(root.transform, false);

            var director = root.AddComponent<RaidDirector>();
            director.player = controller.transform;
            director.controller = controller;
            director.rig = rig;
            director.weapon = weapon;
            director.health = health;
            director.inventory = inventory;
            director.spawnPos = PlayerSpawn;
            director.spawnYaw = 0f;
            director.pickupsRoot = pickupsRoot;
            director.extraction = BuildExtraction(root.transform);
            director.crates = BuildCrates(root.transform);

            var guards = BuildGuards(root.transform, pickupsRoot);

            var hudGo = new GameObject("HUD");
            hudGo.transform.SetParent(root.transform, false);
            var hud = hudGo.AddComponent<HudController>();
            hud.weapon = weapon;
            hud.stats = stats;
            hud.cam = cam;
            hud.rig = rig;
            hud.director = director;
            hud.health = health;
            hud.inventory = inventory;

            director.guards = guards;
            director.hud = hud;

            root.AddComponent<CursorGate>();
            SandboxSfx.Init(cam.gameObject);
        }

        // ============================================================
        // 氛围：冷色三点式环境光 + 暖色主光 + 轻雾
        // ============================================================
        static void SetupAtmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.43f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.20f, 0.25f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.12f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.fogColor = new Color(0.09f, 0.12f, 0.17f);

            Light light = Object.FindAnyObjectByType<Light>();
            if (light == null)
            {
                var go = new GameObject("Key Light");
                light = go.AddComponent<Light>();
            }
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.93f, 0.84f);
            light.intensity = 1.5f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            RenderSettings.sun = light;
        }

        // ============================================================
        // 场地几何
        // ============================================================
        static void BuildArena(Transform parent)
        {
            var floor = MaterialLibrary.Floor;
            var floorAlt = MaterialLibrary.FloorAlt;
            var wall = MaterialLibrary.Wall;
            var cover = MaterialLibrary.Cover;
            var cyan = MaterialLibrary.AccentCyan;
            var orange = MaterialLibrary.AccentOrange;

            // ---- 地面与围墙 ----
            Box(parent, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(48f, 0.5f, 48f), floor);
            Box(parent, "Wall_N", new Vector3(0f, 2.3f, 24.4f), new Vector3(49.6f, 4.6f, 0.8f), wall);
            Box(parent, "Wall_S", new Vector3(0f, 2.3f, -24.4f), new Vector3(49.6f, 4.6f, 0.8f), wall);
            Box(parent, "Wall_W", new Vector3(-24.4f, 2.3f, 0f), new Vector3(0.8f, 4.6f, 48f), wall);
            Box(parent, "Wall_E", new Vector3(24.4f, 2.3f, 0f), new Vector3(0.8f, 4.6f, 48f), wall);

            // 墙面发光腰线
            Decor(parent, "Band_N", new Vector3(0f, 3.55f, 23.96f), new Vector3(48f, 0.08f, 0.03f), cyan);
            Decor(parent, "Band_S", new Vector3(0f, 3.55f, -23.96f), new Vector3(48f, 0.08f, 0.03f), cyan);
            Decor(parent, "Band_W", new Vector3(-23.96f, 3.55f, 0f), new Vector3(0.03f, 0.08f, 48f), cyan);
            Decor(parent, "Band_E", new Vector3(23.96f, 3.55f, 0f), new Vector3(0.03f, 0.08f, 48f), cyan);

            // ---- 出生区标识（橙框）----
            Decor(parent, "SpawnPad", new Vector3(0f, 0.013f, -8f), new Vector3(4.6f, 0.026f, 4.6f), floorAlt);
            Decor(parent, "SpawnLine_N", new Vector3(0f, 0.03f, -5.74f), new Vector3(4.6f, 0.02f, 0.08f), orange);
            Decor(parent, "SpawnLine_S", new Vector3(0f, 0.03f, -10.26f), new Vector3(4.6f, 0.02f, 0.08f), orange);
            Decor(parent, "SpawnLine_W", new Vector3(-2.26f, 0.03f, -8f), new Vector3(0.08f, 0.02f, 4.6f), orange);
            Decor(parent, "SpawnLine_E", new Vector3(2.26f, 0.03f, -8f), new Vector3(0.08f, 0.02f, 4.6f), orange);

            // ---- 中轴跑道与地面刻度（从出生点向北，青色引导线指向地图深处）----
            Decor(parent, "LanePad", new Vector3(0f, 0.012f, 6.3f), new Vector3(7.2f, 0.024f, 23.4f), floorAlt);
            Decor(parent, "LaneEdge_L", new Vector3(-3.72f, 0.02f, 6.3f), new Vector3(0.09f, 0.02f, 23.4f), cyan);
            Decor(parent, "LaneEdge_R", new Vector3(3.72f, 0.02f, 6.3f), new Vector3(0.09f, 0.02f, 23.4f), cyan);
            Decor(parent, "Mark_10m", new Vector3(0f, 0.032f, 2f), new Vector3(7.44f, 0.02f, 0.06f), cyan);
            Decor(parent, "Mark_17m", new Vector3(0f, 0.032f, 9f), new Vector3(7.44f, 0.02f, 0.06f), cyan);
            Decor(parent, "Mark_24m", new Vector3(0f, 0.032f, 16f), new Vector3(7.44f, 0.02f, 0.06f), cyan);

            // ---- 立柱（带发光环）----
            var pillarPos = new[]
            {
                new Vector3(-15f, 0f, 3f), new Vector3(15f, 0f, 3f),
                new Vector3(-15f, 0f, 17f), new Vector3(15f, 0f, 17f),
            };
            for (int i = 0; i < pillarPos.Length; i++)
            {
                var p = pillarPos[i];
                Cyl(parent, "Pillar_" + i, new Vector3(p.x, 2.5f, p.z), new Vector3(1.5f, 2.5f, 1.5f), cover);
                DecorCyl(parent, "PillarRing_" + i, new Vector3(p.x, 4.3f, p.z), new Vector3(1.66f, 0.05f, 1.66f), orange);
            }

            // ---- 掩体箱（顶面带发光条）----
            Crate(parent, "Crate_1", new Vector3(-5.4f, 0.55f, -2.0f), new Vector3(2.0f, 1.1f, 1.6f), 14f, cover, orange);
            Crate(parent, "Crate_2", new Vector3(5.2f, 0.8f, -2.4f), new Vector3(1.7f, 1.6f, 1.7f), -8f, cover, orange);
            Crate(parent, "Crate_3", new Vector3(-9.2f, 0.5f, 4.2f), new Vector3(2.6f, 1.0f, 1.3f), -5f, cover, orange);
            Crate(parent, "Crate_4", new Vector3(4.6f, 0.55f, 3.2f), new Vector3(1.4f, 1.1f, 1.4f), 8f, cover, orange);
            Crate(parent, "Crate_5", new Vector3(-0.2f, 0.45f, 6.4f), new Vector3(2.2f, 0.9f, 1.1f), 2f, cover, orange);
            Crate(parent, "Crate_6", new Vector3(11.5f, 0.6f, -3.0f), new Vector3(1.8f, 1.2f, 1.8f), 18f, cover, orange);

            // ---- 出生点两侧矮墙 ----
            BoxRot(parent, "Bench_W", new Vector3(-10.0f, 0.6f, -10.5f), new Vector3(8f, 1.2f, 1.6f), cover, new Vector3(0f, 22f, 0f));
            BoxRot(parent, "Bench_E", new Vector3(10.0f, 0.55f, -11.5f), new Vector3(5f, 1.1f, 1.4f), cover, new Vector3(0f, -15f, 0f));

            // ---- 右侧高台 + 斜坡 ----
            Box(parent, "Podium", new Vector3(9.5f, 0.7f, 8.5f), new Vector3(7f, 1.4f, 6f), cover);
            Decor(parent, "PodiumPad", new Vector3(9.5f, 1.412f, 8.5f), new Vector3(5.6f, 0.02f, 4.6f), floorAlt);
            Decor(parent, "PodiumEdge", new Vector3(9.5f, 1.42f, 5.62f), new Vector3(6.6f, 0.02f, 0.08f), orange);
            BoxRot(parent, "Ramp", new Vector3(9.5f, 0.72f, 3.3f), new Vector3(3.2f, 0.28f, 5.6f), cover, new Vector3(-15.5f, 0f, 0f));

            // ---- 远景剪影塔楼（墙外的风格化天际线）----
            Box(parent, "Tower_1", new Vector3(-14f, 6f, 33f), new Vector3(7f, 12f, 7f), wall);
            Box(parent, "Tower_2", new Vector3(10f, 8f, 37f), new Vector3(9f, 16f, 9f), wall);
            Box(parent, "Tower_3", new Vector3(25f, 5f, 31f), new Vector3(6f, 10f, 6f), wall);
            Box(parent, "Tower_4", new Vector3(-2f, 9f, 45f), new Vector3(10f, 18f, 10f), wall);
            Decor(parent, "TowerLight_1", new Vector3(-14f, 7f, 29.46f), new Vector3(0.16f, 8f, 0.06f), orange);
            Decor(parent, "TowerLight_2", new Vector3(10f, 9f, 32.46f), new Vector3(0.2f, 11f, 0.06f), cyan);
            Decor(parent, "TowerLight_3", new Vector3(25f, 6f, 27.96f), new Vector3(0.14f, 6f, 0.06f), orange);
        }

        static void Crate(Transform parent, string name, Vector3 pos, Vector3 size, float yaw, Material mat, Material accent)
        {
            BoxRot(parent, name, pos, size, mat, new Vector3(0f, yaw, 0f));
            Vector3 topPos = pos + Vector3.up * (size.y * 0.5f + 0.02f);
            Decor(parent, name + "_Top", topPos, new Vector3(size.x * 0.45f, 0.04f, size.z * 0.42f), accent, new Vector3(0f, yaw, 0f));
        }

        // ---------------- 几何体辅助 ----------------

        static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 size, Material mat, Quaternion rot, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.transform.localRotation = rot;
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            return Prim(parent, PrimitiveType.Cube, name, pos, size, mat, Quaternion.identity, true);
        }

        static GameObject BoxRot(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3 euler)
        {
            return Prim(parent, PrimitiveType.Cube, name, pos, size, mat, Quaternion.Euler(euler), true);
        }

        static GameObject Decor(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Vector3? euler = null)
        {
            Quaternion rot = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity;
            return Prim(parent, PrimitiveType.Cube, name, pos, size, mat, rot, false);
        }

        static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            return Prim(parent, PrimitiveType.Cylinder, name, pos, size, mat, Quaternion.identity, true);
        }

        static GameObject DecorCyl(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            return Prim(parent, PrimitiveType.Cylinder, name, pos, size, mat, Quaternion.identity, false);
        }

        // ============================================================
        // 玩家 + 相机 + 武器 + 血量 / 背包
        // ============================================================
        static void BuildPlayer(Transform parent, out PlayerCameraRig rig, out FirstPersonController controller, out WeaponController weapon, out Camera cam, out PlayerHealth health, out RaidInventory inventory)
        {
            // ---- 玩家本体 ----
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(parent, false);
            playerGo.transform.position = PlayerSpawn;
            playerGo.layer = 2; // Ignore Raycast：玩家子弹射线不检测玩家自身，能量弹掩码单独包含此层

            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.32f;
            cc.skinWidth = 0.03f;
            cc.minMoveDistance = 0f;

            controller = playerGo.AddComponent<FirstPersonController>();
            inventory = playerGo.AddComponent<RaidInventory>();

            // ---- 头部枢轴（pitch）----
            var head = new GameObject("Head").transform;
            head.SetParent(playerGo.transform, false);
            head.localPosition = new Vector3(0f, 1.62f, 0f);

            // ---- 相机：复用场景里的 Main Camera（保留 URP 相机数据与后处理）----
            cam = Camera.main;
            if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
            GameObject camGo;
            if (cam == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.layer = 2;
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            else
            {
                camGo = cam.gameObject;
                camGo.layer = 2;
            }
            // 关掉场景里其它相机和多余 AudioListener
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
                if (c != cam) c.enabled = false;
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude))
                if (l.gameObject != camGo) l.enabled = false;

            camGo.transform.SetParent(head, false);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.identity;
            camGo.transform.localScale = Vector3.one;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 350f;
            cam.fieldOfView = 90f;

            var urp = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (urp == null) urp = camGo.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;

            // ---- 相机手感组件 ----
            rig = camGo.AddComponent<PlayerCameraRig>();
            rig.body = playerGo.transform;
            rig.head = head;
            rig.controller = controller;
            controller.Rig = rig;

            // ---- 血量 ----
            health = playerGo.AddComponent<PlayerHealth>();
            health.Rig = rig;

            // ---- 武器（视图模型）----
            var weaponRoot = new GameObject("Weapon");
            weaponRoot.transform.SetParent(camGo.transform, false);
            var view = weaponRoot.AddComponent<WeaponView>();
            view.player = controller;

            BuildGunModel(weaponRoot.transform, out var muzzle, out var flash);

            var wc = weaponRoot.AddComponent<WeaponController>();
            wc.cam = cam;
            wc.rig = rig;
            wc.view = view;
            wc.muzzle = muzzle;
            wc.muzzleFlash = flash;
            wc.Init(controller);
            weapon = wc;
        }

        /// <summary>程序化枪械模型：全部由基础方块拼成，无碰撞体，指向 +Z</summary>
        static void BuildGunModel(Transform root, out Transform muzzle, out GameObject flash)
        {
            var body = MaterialLibrary.GunBody;
            var metal = MaterialLibrary.GunMetal;
            var accent = MaterialLibrary.GunAccent;

            GunPart(root, "Receiver", body, new Vector3(0f, 0f, 0f), new Vector3(0.085f, 0.10f, 0.34f), Vector3.zero);
            GunPart(root, "Stock", body, new Vector3(0f, 0.005f, -0.26f), new Vector3(0.075f, 0.085f, 0.20f), Vector3.zero);
            GunPart(root, "StockCap", accent, new Vector3(0f, 0.005f, -0.352f), new Vector3(0.078f, 0.088f, 0.018f), Vector3.zero);
            GunPart(root, "Shroud", metal, new Vector3(0f, 0.018f, 0.30f), new Vector3(0.056f, 0.06f, 0.26f), Vector3.zero);
            GunPart(root, "Barrel", body, new Vector3(0f, 0.018f, 0.455f), new Vector3(0.034f, 0.034f, 0.08f), Vector3.zero);
            GunPart(root, "MuzzleBrake", metal, new Vector3(0f, 0.018f, 0.50f), new Vector3(0.062f, 0.066f, 0.075f), Vector3.zero);
            GunPart(root, "Magazine", body, new Vector3(0f, -0.115f, 0.035f), new Vector3(0.052f, 0.165f, 0.085f), new Vector3(12f, 0f, 0f));
            GunPart(root, "Grip", body, new Vector3(0f, -0.105f, -0.12f), new Vector3(0.06f, 0.14f, 0.07f), new Vector3(-16f, 0f, 0f));
            GunPart(root, "Rail", metal, new Vector3(0f, 0.078f, 0.06f), new Vector3(0.028f, 0.03f, 0.30f), Vector3.zero);
            GunPart(root, "RearSight", body, new Vector3(0f, 0.108f, -0.05f), new Vector3(0.05f, 0.035f, 0.03f), Vector3.zero);
            GunPart(root, "FrontSight", body, new Vector3(0f, 0.103f, 0.32f), new Vector3(0.02f, 0.034f, 0.018f), Vector3.zero);
            GunPart(root, "StripL", accent, new Vector3(-0.0435f, 0.005f, 0.04f), new Vector3(0.006f, 0.026f, 0.24f), Vector3.zero);
            GunPart(root, "StripR", accent, new Vector3(0.0435f, 0.005f, 0.04f), new Vector3(0.006f, 0.026f, 0.24f), Vector3.zero);
            GunPart(root, "HandStop", body, new Vector3(0f, -0.032f, 0.29f), new Vector3(0.05f, 0.05f, 0.10f), Vector3.zero);
            GunPart(root, "SightDot", accent, new Vector3(0f, 0.128f, -0.05f), new Vector3(0.012f, 0.012f, 0.012f), Vector3.zero);

            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root, false);
            muzzle.localPosition = new Vector3(0f, 0.018f, 0.56f);

            // 枪口闪光：自发光小球 + 点光源，默认关闭，由 WeaponController 按开火时间开关
            var flashGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashGo.name = "MuzzleFlash";
            var fc = flashGo.GetComponent<Collider>();
            if (fc != null) Object.Destroy(fc);
            flashGo.layer = 2;
            var fr = flashGo.GetComponent<Renderer>();
            fr.sharedMaterial = MaterialLibrary.MuzzleFlash;
            fr.shadowCastingMode = ShadowCastingMode.Off;
            flashGo.transform.SetParent(muzzle, false);
            flashGo.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            flashGo.transform.localScale = Vector3.one * 0.12f;

            var lightGo = new GameObject("MuzzleLight");
            lightGo.transform.SetParent(flashGo.transform, false);
            var pl = lightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.range = 9f;
            pl.intensity = 14f;
            pl.color = new Color(1f, 0.72f, 0.36f);
            pl.shadows = LightShadows.None;

            flashGo.SetActive(false);
            flash = flashGo;
        }

        static void GunPart(Transform parent, string name, Material mat, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.layer = 2;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; // 视图模型不投世界阴影
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
        }

        // ============================================================
        // 摸金元素：撤离点 / 补给箱 / 巡逻守卫
        // ============================================================
        static ExtractionZone BuildExtraction(Transform parent)
        {
            var go = new GameObject("ExtractionZone");
            go.transform.SetParent(parent, false);
            go.transform.position = ExtractionPos;
            var zone = go.AddComponent<ExtractionZone>();
            zone.radius = 2.6f;
            zone.BuildVisual();
            return zone;
        }

        static LootCrate[] BuildCrates(Transform parent)
        {
            var cRoot = new GameObject("LootCrates").transform;
            cRoot.SetParent(parent, false);

            // (位置, 配色变体 0=橙 1=青)
            var defs = new (Vector3 pos, int variant)[]
            {
                (new Vector3(2.6f, 0f, 2.2f), 0),       // 中路近点
                (new Vector3(-10.6f, 0f, -1.6f), 1),    // 左侧
                (new Vector3(13.8f, 0f, 6.8f), 0),      // 高台旁
                (new Vector3(-2.6f, 0f, 15.8f), 1),     // 远点中路
                (new Vector3(8.2f, 0f, 18.6f), 0),      // 远点右侧
                (new Vector3(11.4f, 1.425f, 7.0f), 1),  // 高台上
                (new Vector3(-16.5f, 0f, 14.0f), 0),    // 撤离点附近
            };

            var crates = new LootCrate[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var go = new GameObject("LootCrate_" + i);
                go.transform.SetParent(cRoot, false);
                go.transform.position = defs[i].pos;
                var crate = go.AddComponent<LootCrate>();
                crate.Setup(new[] { LootTable.RollCrate(), LootTable.RollCrate() }, defs[i].variant);
                crates[i] = crate;
            }
            return crates;
        }

        static EnemyGuard[] BuildGuards(Transform parent, Transform projectileRoot)
        {
            var gRoot = new GameObject("Guards").transform;
            gRoot.SetParent(parent, false);

            // (位置, 巡逻振幅, 巡逻频率Hz, 配色序号)
            var defs = new (Vector3 pos, float amp, float freq, int color)[]
            {
                (new Vector3(-3.2f, 0f, 1.8f), 3.0f, 0.16f, 0),    // 中路近点
                (new Vector3(3.4f, 0f, 6.0f), 2.6f, 0.20f, 1),     // 中路中距
                (new Vector3(0f, 0f, 13.5f), 3.4f, 0.14f, 2),      // 远点
                (new Vector3(-6.2f, 0f, 8.8f), 2.2f, 0.45f, 3),    // 左侧快速巡逻
                (new Vector3(6.8f, 0f, 15.6f), 3.0f, 0.32f, 4),    // 远点右侧巡逻
                (new Vector3(9.5f, 1.42f, 9.6f), 0f, 0f, 5),       // 高台哨位（不移动）
            };

            var guards = new EnemyGuard[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                var go = new GameObject("Guard_" + i);
                go.transform.SetParent(gRoot, false);
                go.transform.position = d.pos;

                var col = go.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 1.02f, 0f);
                col.height = 2.1f;
                col.radius = 0.44f;

                var guard = go.AddComponent<EnemyGuard>();
                guard.Setup(d.pos, d.amp, d.freq, i * 1.3f, MathX.Hex(MaterialLibrary.AccentHex[d.color]), projectileRoot, i);
                guards[i] = guard;
            }
            return guards;
        }
    }
}
