using UnityEngine;

namespace FeelSandbox
{
    /// <summary>一件可携带物资</summary>
    public struct LootItem
    {
        public string Name;
        public string Rarity;
        public int Value;
        /// <summary>稀有度色（线性空间），用于 HUD 格位、拾取提示与掉落物发光</summary>
        public Color Color;
    }

    /// <summary>物资生成表：四档稀有度 + 各自名称池与价值区间</summary>
    public static class LootTable
    {
        public static readonly Color ColorWhite = MathX.Hex("#D9E2EE");
        public static readonly Color ColorBlue = MathX.Hex("#4FB6FF");
        public static readonly Color ColorPurple = MathX.Hex("#B47CFF");
        public static readonly Color ColorGold = MathX.Hex("#FFC24D");

        static readonly string[] NamesWhite = { "螺丝零件盒", "铜线卷", "旧电池组", "滤芯", "工具箱" };
        static readonly string[] NamesBlue = { "光学镜片", "无人机电机", "医疗凝胶", "加密硬盘", "战术手电" };
        static readonly string[] NamesPurple = { "显卡模组", "精密陀螺仪", "加密芯片", "军用夜视仪" };
        static readonly string[] NamesGold = { "金条", "反应堆核心", "军用级芯片" };

        /// <summary>补给箱产出：白 55% / 蓝 30% / 紫 12% / 金 3%</summary>
        public static LootItem RollCrate()
        {
            float r = Random.value;
            if (r < 0.55f) return Make("普通", ColorWhite, NamesWhite, 600, 1200);
            if (r < 0.85f) return Make("稀有", ColorBlue, NamesBlue, 1600, 2600);
            if (r < 0.97f) return Make("史诗", ColorPurple, NamesPurple, 3200, 4800);
            return Make("传说", ColorGold, NamesGold, 7000, 9600);
        }

        /// <summary>守卫掉落：白 70% / 蓝 30%</summary>
        public static LootItem RollDrop()
        {
            return Random.value < 0.7f
                ? Make("普通", ColorWhite, NamesWhite, 600, 1200)
                : Make("稀有", ColorBlue, NamesBlue, 1600, 2600);
        }

        static LootItem Make(string rarity, Color color, string[] pool, int min, int max)
        {
            return new LootItem
            {
                Name = pool[Random.Range(0, pool.Length)],
                Rarity = rarity,
                Value = Mathf.RoundToInt(Random.Range(min, max + 1) / 10f) * 10,
                Color = color,
            };
        }
    }
}
