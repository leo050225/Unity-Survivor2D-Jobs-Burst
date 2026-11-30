using System;
using Config;
using Data;
using Player;
using Unity.Mathematics;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// 局内时间推进与动态刷怪管理
    /// </summary>
    public class TimeCombatDirector : MonoBehaviour
    {
        [Header("核心管线引用")]
        [SerializeField] private CombatPipelineMgr pipelineMgr;
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private Camera mainCamera;

        [Header("怪物解锁时间（秒）")]
        [SerializeField] private float tier2UnlockTime = 120f;
        [SerializeField] private float tier3UnlockTime = 300f;

        [Header("每分钟怪物上限配置")]
        [SerializeField] private int baseMaxMonsterCap = 60;
        [SerializeField] private int capIncreasePerMinute = 25;
        [SerializeField] private int absoluteMaxCap = 800;

        [Header("刷怪节奏配置")]
        [SerializeField] private float spawnInterval = 1.5f;
        [SerializeField] private int baseSpawnPerTick = 8;
        [SerializeField] private int spawnIncreasePerMinute = 3;

        [Header("每分钟数值成长系数")]
        [SerializeField] private float hpGrowthPerMinute = 0.2f;
        [SerializeField] private float damageGrowthPerMinute = 0.1f;
        [SerializeField] private float speedGrowthPerMinute = 0.04f;

        public float GameTimer {get; private set;} = 0f;
        public int CurrentMinuteTier => Mathf.FloorToInt(GameTimer / 60f);

        private float _spawnCooldown = 0f;
        private float _spawnRadiusMin;
        private float _spawnRadiusMax;
        private float _lastCameraSize;
        private float _lastCameraAspect;
        private int _lastBroadcastSecond = -1;

        public event Action<int> OnTimeSecondChanged;

        void Awake()
        {
            if(pipelineMgr == null)
            {
                pipelineMgr = CombatPipelineMgr.Instance;
            }

            if(playerStats == null)
            {
                playerStats = PlayerStats.Instance;
            }

            if(mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            UpdateCameraSpawnBoundaries();
        }

        private void Update()
        {
            if(Time.timeScale <= 0f) return;

            if(pipelineMgr == null || playerStats == null) return;

            GameTimer += Time.deltaTime;

            // 仅在整秒变化时派发事件，避免每帧触发 HUD 文本刷新
            int currentSecond = Mathf.FloorToInt(GameTimer);
            if (currentSecond != _lastBroadcastSecond)
            {
                _lastBroadcastSecond = currentSecond;
                OnTimeSecondChanged?.Invoke(currentSecond);
            }

            // 相机缩放或窗口宽高比变化时，重新计算屏幕外安全刷怪环半径
            if(mainCamera != null &&
                (!Mathf.Approximately(mainCamera.orthographicSize, _lastCameraSize) || 
                !Mathf.Approximately(mainCamera.aspect, _lastCameraAspect)))
            {
                UpdateCameraSpawnBoundaries();   
            }

            _spawnCooldown -= Time.deltaTime;
            if(_spawnCooldown <= 0f)
            {
                _spawnCooldown = spawnInterval;
                TrySpawnBatch();
            }
        }

        /// <summary>
        /// 基于正交相机外接圆半径计算屏幕外安全环形生成带
        /// </summary>
        private void UpdateCameraSpawnBoundaries()
        {
            if(mainCamera == null) return;

            _lastCameraSize = mainCamera.orthographicSize;
            _lastCameraAspect = mainCamera.aspect;

            float camHalfHeight = _lastCameraSize;
            float camHalfWidth = _lastCameraSize * _lastCameraAspect;

            float sumSq = camHalfWidth * camHalfWidth + camHalfHeight * camHalfHeight;
            _spawnRadiusMin = sumSq * math.rsqrt(sumSq) + 2f;
            _spawnRadiusMax = _spawnRadiusMin + 5f;
        }

        /// <summary>
        /// 计算当前分钟动态上限，并向管线批量注入怪物纯数据
        /// </summary>
        private void TrySpawnBatch()
        {
            int minuteTier = CurrentMinuteTier;

            int currentMinuteCap = Mathf.Min(baseMaxMonsterCap + (minuteTier * capIncreasePerMinute), absoluteMaxCap);

            int currentAlive = pipelineMgr.CurrentAliveMonsters;
            if(currentAlive >= currentMinuteCap) return;

            int availableQuota = currentMinuteCap - currentAlive;
            int desiredSpawn = baseSpawnPerTick + (minuteTier * spawnIncreasePerMinute);
            int finalSpawnCount = Mathf.Min(desiredSpawn, availableQuota);
            if(finalSpawnCount <= 0) return;

            float hpMul = 1.0f + (minuteTier * hpGrowthPerMinute);
            float dmgMul = 1.0f + (minuteTier * damageGrowthPerMinute);
            // 移速成长封顶 +40%，防止后期怪速超过玩家导致无法拉扯
            float spdMul = 1.0f + Mathf.Min(minuteTier * speedGrowthPerMinute, 0.4f);

            Vector3 playerPos3D = playerStats.transform.position;
            float2 playerPos = new float2(playerPos3D.x, playerPos3D.y);

            for(int i = 0; i<finalSpawnCount; i++)
            {
                float angle = UnityEngine.Random.Range(0f, math.PI * 2);
                float radius = UnityEngine.Random.Range(_spawnRadiusMin, _spawnRadiusMax);
                float2 spawnPos = playerPos + new float2(math.cos(angle), math.sin(angle)) * radius;

                MonsterType type = RollMonsterType();
                MonsterData data = BuildMonsterData(type, hpMul, dmgMul, spdMul);

                if(!pipelineMgr.TrySpawnMonster(data, spawnPos))
                {
                    break;
                }
            }
        }

        /// <summary>
        /// 按局内时间随机抽取怪物类型
        /// </summary>
        private MonsterType RollMonsterType()
        {
            if(GameTimer < tier2UnlockTime)
            {
                return MonsterType.Torch_Purple;
            }
            else if(GameTimer < tier3UnlockTime)
            {
                return UnityEngine.Random.value < 0.35 ? MonsterType.Archer_Red : MonsterType.Torch_Purple;
            }
            
            float roll = UnityEngine.Random.value;
            if(roll < 0.45f) return MonsterType.Torch_Purple;
            if(roll < 0.75f) return MonsterType.Archer_Red;
            return MonsterType.TNT_Yellow;
        }


        /// <summary>
        /// 读取静态配置表基础数值并应用时间成长倍率
        /// </summary>
        private MonsterData BuildMonsterData(MonsterType type, float hpMul, float dmgMul, float speedMul)
        {
            MonsterBaseConfig cfg = MonsterConfigTable.Get(type);
            float finalHp = cfg.BaseHp * hpMul;

            return new MonsterData
            {
                Type = cfg.type,
                MaxHp = finalHp,
                CurrentHp = finalHp,
                MoveSpeed = cfg.BaseSpeed * speedMul,
                Damage = cfg.BaseAtk * dmgMul,
                CollisionRadius = cfg.CollisionRadius,
                // 错开初始攻击冷却，避免同批生成的远程怪同帧齐射
                AtkCooldownTimer = UnityEngine.Random.Range(0.2f, cfg.AtkCooldown),
                AtkCooldown = cfg.AtkCooldown,
                AtkRange = cfg.AtkRange,
                KnockbackVelocity = float2.zero,
                KnockbackTimer = 0f,
                IsDead = false,
            };
        }

        /// <summary>
        /// 调试接口：快速推进局内时间（秒）并立即触发刷怪检测
        /// </summary>
        public void AddGameTime(float seconds)
        {
            GameTimer = Mathf.Max(0f, GameTimer + seconds);

            int currentSecond = Mathf.FloorToInt(GameTimer);
            if (currentSecond != _lastBroadcastSecond)
            {
                _lastBroadcastSecond = currentSecond;
                OnTimeSecondChanged?.Invoke(currentSecond);
            }

            _spawnCooldown = 0f;
        }
    }
}