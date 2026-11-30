using System.Collections.Generic;
using Pool;
using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// 伤害飘字管理器 对象池 + 同屏上限淘汰
/// </summary>
public class DamageNumberManager : MonoBehaviour
{   
    public static DamageNumberManager Instance;

    [Header("引用与配置")]
    [SerializeField] private DamageNumberItem damageNumberPrefab;
    [SerializeField] private int maxActiveNumber = 150; // 同屏字數上限
    [SerializeField] private float defaultDuration = 0.6f;
    [SerializeField] private float spawnYOffser = 0.5f;

    [Header("样式配置")]
    [SerializeField] private Color normalColor = Color.white;   
    [SerializeField] private Color critColor = new Color(1f, 0.85f, 0.1f, 1f);   


    private readonly List<DamageNumberItem> _activeItems = new List<DamageNumberItem>(256);

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// 在指定 2D 世界坐标弹出伤害飘字
    /// </summary>
    public void Spawn(float2 worldPos, float damage, bool isCrit = false)
    {
        if(damageNumberPrefab == null || damage <= 0f) return;

        // 超出同屏上限时直接淘汰最旧的一条
        if(_activeItems.Count >= maxActiveNumber)
        {
            RecycleAt(0);
        }

        // 微小随机偏移 + 微负 Z 值，确保飘字始终渲染在怪物图层前方
        Vector3 spwanPos = new Vector3(
            worldPos.x + UnityEngine.Random.Range(-0.2f, 0.2f),
            worldPos.y + spawnYOffser + UnityEngine.Random.Range(-0.1f, 0.1f),
            -0.1f
        );

        var item = ObjectPoolMgr.Instance.Spawn(damageNumberPrefab, spwanPos, Quaternion.identity);
        Color color = isCrit ? critColor : normalColor;
        float scale = isCrit ? 1.3f : 1.0f;

        item.SetUp(spwanPos, damage, color, defaultDuration, scale);
        _activeItems.Add(item);
    }

    private void Update() {
        float dt = Time.deltaTime;
        if(dt <= 0f) return;

        for(int i = _activeItems.Count - 1; i>=0; i--)
        {
            if(_activeItems[i].Tick(dt))
            {
                RecycleAt(i);
            }
        }
    }

    private void RecycleAt(int index)
    {
        var item = _activeItems[index];
        ObjectPoolMgr.Instance.Despawn(item);

        // Swap-Back 移除：将末尾元素换到空位，避免 List.RemoveAt 触发整段数组搬移
        int lastIdx = _activeItems.Count - 1;
        _activeItems[index] = _activeItems[lastIdx];
        _activeItems.RemoveAt(lastIdx);
    }
}