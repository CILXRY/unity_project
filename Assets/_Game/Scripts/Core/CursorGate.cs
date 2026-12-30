using UnityEngine;

namespace FeelSandbox
{
    /// <summary>光标闸门组件：进入 Play 锁定光标，Esc 释放，点击重新锁定</summary>
    public class CursorGate : MonoBehaviour
    {
        void OnEnable()
        {
            FpsInput.Lock();
        }

        void OnDisable()
        {
            FpsInput.Unlock();
        }

        void Update()
        {
            FpsInput.TickCursorGate();
        }
    }
}
