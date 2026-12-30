using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 第一人称镜头手感（挂在相机上，相机是 Head 的子节点，Head 是玩家根节点子节点）：
    /// 鼠标视角、后坐力回弹、冲刺/开火 FOV、步伐晃动、侧移倾斜、落地下沉、待机呼吸。
    /// </summary>
    public class PlayerCameraRig : MonoBehaviour
    {
        [Header("引用")]
        public Transform body;
        public Transform head;
        public FirstPersonController controller;

        [Header("视角")]
        [Tooltip("每像素鼠标位移对应的角度")]
        public float degreesPerPixel = 0.08f;
        public float pitchLimit = 89f;

        [Header("FOV")]
        public float baseFov = 90f;
        public float sprintFovAdd = 6.5f;
        public float fovSmoothSpeed = 9f;

        [Header("步伐晃动")]
        public float bobAmplitude = 0.028f;
        [Tooltip("每移动 1 米推进的相位（弧度）")]
        public float bobCyclePerMeter = 0.42f;
        public float bobSprintMul = 1.25f;

        [Header("侧移倾斜")]
        public float strafeTiltDeg = 1.9f;
        public float tiltSmoothSpeed = 9f;

        [Header("落地下沉（弹簧）")]
        public float landDipImpulse = 1.9f;
        public float landDipStiffness = 190f;
        public float landDipDamping = 21f;

        [Header("后坐力回弹")]
        public float recoilRecoverSpeed = 11f;

        public Camera Cam { get; private set; }
        public float CurrentFov => Cam != null ? Cam.fieldOfView : baseFov;

        float _pitch;
        float _recoilPitch, _recoilYaw;
        float _bobPhase, _bobWeight;
        float _roll, _landY, _landYVel;
        float _fovKick;
        float _idleT;
        float _shake;

        void Awake()
        {
            Cam = GetComponent<Camera>();
        }

        /// <summary>叠加后坐力：pitchDeg 为正表示镜头向上抬</summary>
        public void AddRecoil(float pitchDeg, float yawDeg)
        {
            _recoilPitch += pitchDeg;
            _recoilYaw += yawDeg;
        }

        /// <summary>开火等瞬间的 FOV 脉冲</summary>
        public void AddFovKick(float deg)
        {
            _fovKick += deg;
        }

        /// <summary>落地时的镜头下沉冲量（strength 0..1）</summary>
        public void AddLanding(float strength)
        {
            _landYVel -= Mathf.Clamp01(strength) * landDipImpulse;
        }

        /// <summary>受击等瞬间的镜头震动强度（0..1，会快速衰减）</summary>
        public void AddShake(float amount)
        {
            if (amount > _shake) _shake = Mathf.Clamp01(amount);
        }

        /// <summary>重新部署：清空俯仰、后坐、震动、晃动等到干净状态</summary>
        public void ResetView()
        {
            _pitch = 0f;
            _recoilPitch = 0f;
            _recoilYaw = 0f;
            _bobPhase = 0f;
            _bobWeight = 0f;
            _roll = 0f;
            _landY = 0f;
            _landYVel = 0f;
            _fovKick = 0f;
            _shake = 0f;
            if (head != null) head.localRotation = Quaternion.identity;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            if (Cam != null) Cam.fieldOfView = baseFov;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 1) 鼠标视角：yaw 转身体，pitch 转头部枢轴
            Vector2 look = FpsInput.LookDelta;
            if (body != null) body.Rotate(0f, look.x * degreesPerPixel, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch - look.y * degreesPerPixel, -pitchLimit, pitchLimit);
            if (head != null) head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            // 2) 后坐力回弹
            float rec = Mathf.Exp(-recoilRecoverSpeed * dt);
            _recoilPitch *= rec;
            _recoilYaw *= rec;

            // 3) 步伐晃动
            float speed = controller != null ? controller.PlanarVelocity.magnitude : 0f;
            bool grounded = controller == null || controller.IsGrounded;
            float bobTarget = grounded ? Mathf.Clamp01(speed / 6f) : 0f;
            _bobWeight = MathX.ExpSmooth(_bobWeight, bobTarget, 10f, dt);
            bool sprinting = controller != null && controller.IsSprinting;
            _bobPhase += speed * bobCyclePerMeter * dt * (sprinting ? bobSprintMul : 1f);
            float amp = bobAmplitude * _bobWeight;
            float bobY = Mathf.Sin(_bobPhase * 2f) * amp;
            float bobX = Mathf.Cos(_bobPhase) * amp * 0.55f;

            // 4) 落地下沉弹簧
            MathX.Spring(ref _landY, ref _landYVel, 0f, landDipStiffness, landDipDamping, dt);

            // 5) 侧移倾斜
            float strafe = 0f;
            if (controller != null && body != null)
                strafe = Vector3.Dot(controller.PlanarVelocity, body.right);
            float rollTarget = Mathf.Clamp(-strafe / 6f, -1f, 1f) * strafeTiltDeg * _bobWeight;
            _roll = MathX.ExpSmooth(_roll, rollTarget, tiltSmoothSpeed, dt);

            // 6) FOV：基础 + 冲刺 + 开火脉冲
            _fovKick *= Mathf.Exp(-10f * dt);
            float fovTarget = baseFov + (sprinting ? sprintFovAdd : 0f) + _fovKick;
            if (Cam != null)
                Cam.fieldOfView = MathX.ExpSmooth(Cam.fieldOfView, fovTarget, fovSmoothSpeed, dt);

            // 7) 震动（受击）
            _shake *= Mathf.Exp(-9f * dt);
            float shakeRotX = 0f, shakeRotY = 0f;
            if (_shake > 0.002f)
            {
                float t = Time.time * 34f;
                shakeRotX = (Mathf.PerlinNoise(t, 1.37f) - 0.5f) * 4.2f * _shake;
                shakeRotY = (Mathf.PerlinNoise(7.91f, t) - 0.5f) * 4.2f * _shake;
            }

            // 8) 应用到相机局部姿态
            _idleT += dt;
            float idleY = Mathf.Sin(_idleT * 1.6f) * 0.0035f * (1f - _bobWeight); // 待机呼吸
            transform.localPosition = new Vector3(bobX, bobY + _landY + idleY + shakeRotX * 0.01f, 0f);
            transform.localRotation = Quaternion.Euler(-_recoilPitch + bobY * 40f + shakeRotX, _recoilYaw + shakeRotY, _roll);
        }
    }
}
