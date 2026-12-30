using UnityEngine;
using UnityEngine.InputSystem;

namespace FeelSandbox
{
    /// <summary>
    /// 输入封装：直接轮询新 Input System 的设备状态，不缓存到帧变量。
    /// 任何脚本在同一帧任意时刻读取结果一致，不受脚本执行顺序影响。
    /// </summary>
    public static class FpsInput
    {
        static int s_LockedFrame = -1;

        public static bool Locked => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>结算画面时由 RaidDirector 置为 true：屏蔽全部操作输入（移动/视角/开火/交互）</summary>
        public static bool InputBlocked;

        /// <summary>本帧刚刚锁定光标（用于屏蔽"点击恢复光标锁定"那一下的误开火）</summary>
        public static bool JustLocked => Time.frameCount == s_LockedFrame;

        static bool GameplayReady => !InputBlocked && Locked;

        public static void Lock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            s_LockedFrame = Time.frameCount;
        }

        public static void Unlock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>光标闸门：锁定状态按 Esc 释放，未锁定状态点击重新锁定（由 CursorGate 每帧调用一次）</summary>
        public static void TickCursorGate()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (Locked)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) Unlock();
            }
            else if (!InputBlocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Lock();
            }
        }

        /// <summary>WASD 移动意图（x 右 / y 前），长度已钳制到 1</summary>
        public static Vector2 Move
        {
            get
            {
                if (!GameplayReady) return Vector2.zero;
                var kb = Keyboard.current;
                if (kb == null) return Vector2.zero;
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                var v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        /// <summary>本帧鼠标位移（像素）</summary>
        public static Vector2 LookDelta
        {
            get
            {
                if (!GameplayReady || Mouse.current == null) return Vector2.zero;
                return Mouse.current.delta.ReadValue();
            }
        }

        public static bool JumpPressed
        {
            get
            {
                if (!GameplayReady || Keyboard.current == null) return false;
                return Keyboard.current.spaceKey.wasPressedThisFrame;
            }
        }

        public static bool JumpHeld
        {
            get
            {
                if (!GameplayReady || Keyboard.current == null) return false;
                return Keyboard.current.spaceKey.isPressed;
            }
        }

        public static bool SprintHeld
        {
            get
            {
                if (!GameplayReady || Keyboard.current == null) return false;
                var kb = Keyboard.current;
                return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }
        }

        public static bool FireHeld
        {
            get
            {
                if (!GameplayReady || Mouse.current == null || JustLocked) return false;
                return Mouse.current.leftButton.isPressed;
            }
        }

        public static bool FirePressed
        {
            get
            {
                if (!GameplayReady || Mouse.current == null || JustLocked) return false;
                return Mouse.current.leftButton.wasPressedThisFrame;
            }
        }

        public static bool ReloadPressed
        {
            get
            {
                if (!GameplayReady || Keyboard.current == null) return false;
                return Keyboard.current.rKey.wasPressedThisFrame;
            }
        }

        /// <summary>交互键（搜索箱子 / 撤离）是否按住</summary>
        public static bool InteractHeld
        {
            get
            {
                if (!GameplayReady || Keyboard.current == null) return false;
                return Keyboard.current.fKey.isPressed;
            }
        }

        public static bool InteractPressed
        {
            get
            {
                if (!GameplayReady || Keyboard.current == null) return false;
                return Keyboard.current.fKey.wasPressedThisFrame;
            }
        }
    }
}
