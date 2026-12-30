using UnityEngine;

namespace FeelSandbox
{
    /// <summary>受重力影响的火花粒子（用 LineRenderer 画拖尾短线）：随寿命淡出、变细后自毁</summary>
    public class FxSpark : MonoBehaviour
    {
        LineRenderer _lr;
        Vector3 _pos;
        Vector3 _velocity;
        float _life;
        float _age;
        float _trailLength;
        float _gravity;
        float _width;
        Color _color;

        public void Init(LineRenderer lr, Vector3 origin, Vector3 velocity, float lifeTime, float trailLength, Color color, float lineWidth, float gravityAccel)
        {
            _lr = lr;
            _pos = origin;
            _velocity = velocity;
            _life = Mathf.Max(0.01f, lifeTime);
            _age = 0f;
            _trailLength = trailLength;
            _color = color;
            _width = lineWidth;
            _gravity = gravityAccel;
            ApplyVisual(1f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _life);
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            _velocity += Vector3.down * (_gravity * Time.deltaTime);
            _pos += _velocity * Time.deltaTime;
            _trailLength *= 1f - 2.4f * Time.deltaTime; // 拖尾逐渐缩短
            ApplyVisual(1f - t);
        }

        void ApplyVisual(float fade)
        {
            Vector3 tail = _pos - _velocity.normalized * Mathf.Max(0.002f, _trailLength);
            _lr.SetPosition(0, tail);
            _lr.SetPosition(1, _pos);
            float a = fade * fade;
            float w = Mathf.Max(0.004f, _width * fade);
            _lr.startWidth = w * 0.35f;
            _lr.endWidth = w;
            _lr.startColor = new Color(_color.r, _color.g, _color.b, _color.a * a * 0.5f);
            _lr.endColor = new Color(_color.r, _color.g, _color.b, _color.a * a);
        }
    }
}
