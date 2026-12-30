using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 枪械视图模型手感（挂在相机下的 Weapon 节点上）：
    /// 步伐摇摆、视角拖拽滞后、开火后坐弹簧回弹、冲刺收枪、装填下压。
    /// </summary>
    public class WeaponView : MonoBehaviour
    {
        public FirstPersonController player;

        [Header("基础姿态（相机局部空间）")]
        public Vector3 basePosition = new Vector3(0.26f, -0.235f, 0.46f);
        public Vector3 baseEuler = new Vector3(0f, -1.2f, 0f);

        [Header("视角拖拽滞后")]
        public float swayDegPerPixel = 0.035f;
        public float swayMaxDeg = 4.5f;
        public float swaySmoothSpeed = 11f;

        [Header("步伐摇摆")]
        public float bobX = 0.012f;
        public float bobY = 0.014f;
        public float bobPhasePerMeter = 2.6f;

        [Header("开火后坐（阻尼弹簧）")]
        public float kickSpring = 340f;
        public float kickDamping = 27f;
        [Tooltip("后坐冲量 → 向后位移峰值约 kickBackImpulse / sqrt(kickSpring) 米")]
        public float kickBackImpulse = 1.05f;
        [Tooltip("后坐冲量 → 枪口上抬峰值约 kickPitchImpulse / sqrt(kickSpring) 度")]
        public float kickPitchImpulse = 52f;

        [Header("装填 / 冲刺")]
        public float reloadDipY = 0.16f;
        public float reloadPitchDeg = 24f;
        public float reloadRollDeg = -14f;

        float _bobPhase, _bobWeight;
        Vector3 _sway;
        float _kickZ, _kickZVel;
        float _kickPitch, _kickPitchVel;
        float _reloadW, _sprintW;
        bool _reloading;

        /// <summary>开火时调用：strength 约 0.9~1.15 随机</summary>
        public void Kick(float strength)
        {
            _kickZVel -= strength * kickBackImpulse;
            _kickPitchVel += strength * kickPitchImpulse;
        }

        public void SetReloading(bool reloading)
        {
            _reloading = reloading;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Transform t = transform;
            if (player == null)
            {
                t.localPosition = basePosition;
                t.localRotation = Quaternion.Euler(baseEuler);
                return;
            }

            float speed = player.PlanarVelocity.magnitude;
            bool grounded = player.IsGrounded;

            // 步伐摇摆
            float bobTarget = grounded ? Mathf.Clamp01(speed / 6f) : 0f;
            _bobWeight = MathX.ExpSmooth(_bobWeight, bobTarget, 10f, dt);
            _bobPhase += speed * bobPhasePerMeter * dt * (player.IsSprinting ? 1.15f : 1f);
            Vector3 bobPos = new Vector3(Mathf.Cos(_bobPhase) * bobX, -Mathf.Abs(Mathf.Sin(_bobPhase)) * bobY, 0f) * _bobWeight;

            // 视角拖拽滞后（枪比镜头慢半拍）
            Vector2 look = FpsInput.LookDelta;
            Vector3 swayTarget = new Vector3(
                Mathf.Clamp(look.y * swayDegPerPixel, -swayMaxDeg, swayMaxDeg),
                Mathf.Clamp(-look.x * swayDegPerPixel, -swayMaxDeg, swayMaxDeg),
                Mathf.Clamp(-look.x * swayDegPerPixel * 0.6f, -swayMaxDeg * 0.6f, swayMaxDeg * 0.6f));
            _sway = MathX.ExpSmooth(_sway, swayTarget, swaySmoothSpeed, dt);

            // 后坐弹簧回到原位
            MathX.Spring(ref _kickZ, ref _kickZVel, 0f, kickSpring, kickDamping, dt);
            MathX.Spring(ref _kickPitch, ref _kickPitchVel, 0f, kickSpring * 0.8f, kickDamping * 0.9f, dt);

            // 装填 / 冲刺权重
            _reloadW = MathX.ExpSmooth(_reloadW, _reloading ? 1f : 0f, 9f, dt);
            bool sprinting = player.IsSprinting && !_reloading;
            _sprintW = MathX.ExpSmooth(_sprintW, sprinting ? 1f : 0f, 8f, dt);

            // 组合姿态
            Vector3 pos = basePosition + bobPos
                + new Vector3(0f, -_sway.x * 0.0009f, 0f)
                + new Vector3(0.015f, -0.035f, 0.02f) * _sprintW
                + new Vector3(0f, -reloadDipY, -0.03f) * _reloadW
                + new Vector3(0f, 0f, _kickZ);

            Vector3 euler = baseEuler
                + new Vector3(-_kickPitch + _sway.x, _sway.y, _sway.z)
                + new Vector3(14f, 0f, 16f) * _sprintW
                + new Vector3(reloadPitchDeg, 6f, reloadRollDeg) * _reloadW;

            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
        }
    }
}
