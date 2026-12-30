using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 入口：进入 Play 后自动搭建"缩微摸金"小图。在任意场景（默认 SampleScene）直接按 Play 即可。
    /// 如果场景里已经手动摆好了带 SandboxStats 的靶场，则不会重复生成。
    /// </summary>
    public static class PlaygroundBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<SandboxStats>() != null) return;
            PlaygroundBuilder.Build();
            Debug.Log("[FeelSandbox] 缩微摸金已部署：WASD 移动 · Shift 冲刺 · Space 跳跃 · 左键射击 · R 装填 · F 搜索箱子/撤离 · 4 分钟内带物资撤离，阵亡或超时全丢");
        }
    }
}
