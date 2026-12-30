using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 入口：进入 Play 后自动搭建靶场。场景里任意一个场景（默认 SampleScene）直接按 Play 即可。
    /// 如果场景里已经手动摆好了带 SandboxStats 的靶场，则不会重复生成。
    /// </summary>
    public static class PlaygroundBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindFirstObjectByType<SandboxStats>() != null) return;
            PlaygroundBuilder.Build();
            Debug.Log("[FeelSandbox] 靶场已生成：WASD 移动 · 鼠标视角 · 空格跳跃 · Shift 冲刺 · 左键射击 · R 装填 · Esc 释放鼠标");
        }
    }
}
