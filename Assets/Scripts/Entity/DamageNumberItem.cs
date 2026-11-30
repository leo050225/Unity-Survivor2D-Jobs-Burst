using Pool;
using TMPro;
using UnityEngine;

/// <summary>
/// 单个伤害飘字表现组件 不含 Update
/// </summary>
public class DamageNumberItem : MonoBehaviour, IPoolable
{
    [SerializeField] private TMP_Text textMesh;

    private Vector3 _pos;
    private Vector3 _velocity;
    private Color _baseColor;
    private float _elapsed;
    private float _duration;
    private float _baseScale;

    private void Awake()
    {
        if(textMesh == null)
        {
            textMesh = GetComponent<TMP_Text>();
        }
    }

    /// <summary>
    /// 初始化飘字位置、数值、颜色与弹跳初速度
    /// </summary>
    public void SetUp(Vector3 startPos, float damage, Color color, float duration, float scale)
    {
        _pos = startPos;
        _elapsed = 0f;
        _duration = duration;
        _baseScale = scale;
        _baseColor = color;

        _velocity = new Vector3(
            Random.Range(-0.8f, 0.8f),
            Random.Range(2.2f, 3.0f),
            0f
        );

        transform.position = _pos;
        transform.localScale = Vector3.one * _baseScale;

        if(textMesh != null)
        {
            // 使用 TMP 的 SetText 格式化重载，避免 float.ToString() 产生字符串 GC
            textMesh.SetText("{0:0}", damage);
            textMesh.color = _baseColor;
        }
    }

    /// <summary>
    /// 推进飘字弹跳、缩放与淡出动画；返回 true 表示生命周期结束可回收
    /// </summary>
    public bool Tick(float dt)
    {
        _elapsed += dt;
        if(_elapsed >= _duration)
        {
            return true;
        }

        float t = _elapsed / _duration;

        // 上抛后受重力减速下落
        _velocity.y -= 6.5f * dt;
        _pos += _velocity * dt;
        transform.position = _pos;

        // 前 20% 快速弹出放大，后 80% 缓慢回缩
        float scaleMul =  t < 0.2f
            ? Mathf.Lerp(0.7f, 1.252f, t / 0.2f)
            : Mathf.Lerp(1.25f, 0.9f, (t - 0.2f) / 0.8f);
        transform.localScale = Vector3.one * (_baseScale * scaleMul);

        // 后半程线性淡出
        if(textMesh != null && t > 0.5f)
        {
            Color c = _baseColor;
            c.a = Mathf.Lerp(1f, 0, (t - 0.5f) / 0.5f);
            textMesh.color = c;
        }
        
        return false;
    }

    public void OnSpawn()
    {
        _elapsed = 0f;
    }

    public void OnDespawn(){}
}
