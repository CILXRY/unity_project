using UnityEngine;

namespace FeelSandbox
{
    /// <summary>
    /// 第一人称移动手感：加速/减速、冲刺、土狼时间、跳跃缓冲、松键截断、空中保留冲量。
    /// 挂在带 CharacterController 的玩家根节点上；yaw 由 PlayerCameraRig 旋转根节点。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("移动")]
        [Tooltip("步行速度 m/s")]
        public float walkSpeed = 6.0f;
        [Tooltip("冲刺速度 m/s")]
        public float sprintSpeed = 8.7f;
        [Tooltip("地面上加速到目标速度的加速度 m/s²")]
        public float groundAccelerate = 65f;
        [Tooltip("松开方向键后的减速度 m/s²")]
        public float groundDecelerate = 85f;
        [Tooltip("空中方向控制加速度 m/s²")]
        public float airAccelerate = 26f;

        [Header("跳跃与重力")]
        public float gravity = 24f;
        [Tooltip("跳跃最大高度（米）")]
        public float jumpHeight = 1.15f;
        [Tooltip("上升途中松开空格时保留的上升速度比例")]
        public float jumpCutMultiplier = 0.5f;
        [Tooltip("离开平台后仍可起跳的宽限时间（秒）")]
        public float coyoteTime = 0.12f;
        [Tooltip("落地前提前按跳的缓冲时间（秒）")]
        public float jumpBufferTime = 0.12f;
        public float maxFallSpeed = 40f;

        public PlayerCameraRig Rig { get; set; }
        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public Vector3 PlanarVelocity => _planar;
        public Vector3 Velocity => _planar + Vector3.up * _verticalVel;

        CharacterController _cc;
        Vector3 _planar;
        float _verticalVel;
        float _lastGroundedTime = -99f;
        float _jumpBufferedUntil = -1f;
        bool _jumpCut;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        /// <summary>重新部署时清空运动状态（位置与朝向由 RaidDirector 设置）</summary>
        public void ResetMotion()
        {
            _planar = Vector3.zero;
            _verticalVel = 0f;
            _jumpCut = false;
            _jumpBufferedUntil = -1f;
            _lastGroundedTime = -99f;
            IsSprinting = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool groundedAtStart = _cc.isGrounded;
            if (groundedAtStart)
            {
                _lastGroundedTime = Time.time;
                if (_verticalVel < 0f) _verticalVel = -2f; // 轻微下压保证贴地斜坡不飘
            }

            // ---- 平面移动：加速 / 减速 ----
            Vector2 mv = FpsInput.Move;
            Vector3 wishDir = transform.forward * mv.y + transform.right * mv.x;
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            bool wantSprint = FpsInput.SprintHeld && mv.y > 0.15f;
            float targetSpeed = wantSprint ? sprintSpeed : walkSpeed;
            if (!groundedAtStart) targetSpeed = Mathf.Max(targetSpeed, _planar.magnitude); // 空中不因起跳降速

            Vector3 targetVel = wishDir * targetSpeed;
            float accel;
            if (groundedAtStart) accel = wishDir.sqrMagnitude > 0.0001f ? groundAccelerate : groundDecelerate;
            else accel = airAccelerate;
            _planar = Vector3.MoveTowards(_planar, targetVel, accel * dt);

            // ---- 跳跃：输入缓冲 + 土狼时间 + 松键截断 ----
            if (FpsInput.JumpPressed) _jumpBufferedUntil = Time.time + jumpBufferTime;

            bool canJump = Time.time <= _jumpBufferedUntil && Time.time - _lastGroundedTime <= coyoteTime;
            if (canJump)
            {
                _verticalVel = Mathf.Sqrt(2f * gravity * jumpHeight);
                _jumpBufferedUntil = -1f;
                _lastGroundedTime = -99f;
                _jumpCut = false;
            }
            if (!canJump && _verticalVel > 0f && !FpsInput.JumpHeld && !_jumpCut)
            {
                _verticalVel *= jumpCutMultiplier;
                _jumpCut = true;
            }

            // ---- 重力与位移 ----
            float fallSpeed = _verticalVel < 0f ? -_verticalVel : 0f;
            _verticalVel -= gravity * dt;
            if (_verticalVel < -maxFallSpeed) _verticalVel = -maxFallSpeed;

            Vector3 motion = (_planar + Vector3.up * _verticalVel) * dt;
            _cc.Move(motion);

            // ---- 落地反馈 ----
            bool groundedNow = _cc.isGrounded;
            if (groundedNow && !groundedAtStart && fallSpeed > 3.0f)
            {
                float strength = Mathf.InverseLerp(3f, 16f, fallSpeed);
                if (Rig != null) Rig.AddLanding(strength);
                SandboxSfx.PlayLand(strength);
            }

            IsGrounded = groundedNow;
            IsSprinting = groundedNow && wantSprint && _planar.sqrMagnitude > walkSpeed * walkSpeed * 0.72f;
        }
    }
}
