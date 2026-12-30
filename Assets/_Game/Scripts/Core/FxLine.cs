using UnityEngine;
using UnityEngine.Rendering;

namespace FeelSandbox
{
    /// <summary>一次性的发光线段（弹道拖尾）：随时间淡出后自毁</summary>
    public class FxLine : MonoBehaviour
    {
        LineRenderer _lr;
        float _life;
        float _age;
        Color _start;
        Color _end;

        public void Init(LineRenderer lr, float lifeTime)
        {
            _lr = lr;
            _life = Mathf.Max(0.01f, lifeTime);
            _age = 0f;
            _start = lr.startColor;
            _end = lr.endColor;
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
            float a = 1f - t;
            _lr.startColor = new Color(_start.r, _start.g, _start.b, _start.a * a);
            _lr.endColor = new Color(_end.r, _end.g, _end.b, _end.a * a);
        }
    }
}
