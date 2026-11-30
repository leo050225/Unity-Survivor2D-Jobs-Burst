using System.Collections.Generic;
using Config;
using Data;
using Gem;
using Jobs;
using Monster;
using Player;
using Pool;
using Projectile;
using Tools;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// 战斗核心模拟管线管理器（DOD + Jobs/Burst 纯数据驱动，LateUpdate 统一结算与表现层同步）
    /// </summary>
    public class CombatPipelineMgr : MonoBehaviour
    {
        public static CombatPipelineMgr Instance{get; private set;}   

        [Header("场景实体引用")]
        [SerializeField] private PlayerProgressionMgr playerProgressionMgr;
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private Camera mainCamera;

        [Header("表现层预制体（索引与对应枚举保持一致）")]
        [SerializeField] private MonsterEntity[] monsterPrefabs;
        // [0] PlayerBullet, [1] EnemyArrow, [2] TNT
        [SerializeField] private ProjectileEntity[] projectilePrefabs;
        [SerializeField] private GemEntity gemPrefabs;
        
        [Header("网格聚合配置")]
        [SerializeField] private int CellGemLimit = 3;

        [SerializeField] private const int MaxMonsters = 4000;
        [SerializeField] private const int MaxProjectiles = 1024;
        [SerializeField] private const int MaxGem = 2000;

        // 怪物位置双缓冲，规避并行 Job 的读写竞争与 Safety 报错
        private NativeArray<float2> _positionsA;
        private NativeArray<float2> _positionsB;
        private bool _isPingPongSwapped;
        private NativeArray<float2> currPos;
        private NativeArray<float2> nextPos;

        // 实体运行时纯数据容器
        private NativeArray<MonsterData> _monsters;
        private NativeArray<ProjectileData> _projectiles;
        private NativeArray<GemData> _gems;
        private NativeArray<VisibilityState> _monsterVisibilityState;

        // 九宫格空间哈希索引
        NativeParallelMultiHashMap<uint, int> _monsterSpatialMap;

        // 跨线程无锁事件队列（后台 Job 写入，主线程 LateUpdate 处理）
        private NativeQueue<ShootRequest> _shootRequests;
        private NativeQueue<PlayerDamageRequest> _playerDamgeRequests;
        private NativeQueue<MonsterHitRequest> _monsterHitRequests;
        private NativeQueue<DropRequest> _dropRequests;
        private NativeQueue<SpawnMonsterRequest> _spawnMonsterRequests;
        private NativeQueue<SpawnProjectileRequest> _spawnProjectileRequests;
        private NativeQueue<MeleeSlashRequest> _meleeSlashRequests;

        private NativeQueue<int> _magnetizedQueue;
        private NativeQueue<int> _collectedQueue;
        
        private JobHandle _pipelineHandle;
        private bool _hasScheduledThisFrame = false;

        // 主线程空间网格水晶登记表（用于同格超限就地聚合）
        private readonly Dictionary<uint, List<int>> _gridGemRegistry = new Dictionary<uint, List<int>>();
    
        // 数据槽位索引 -> 表现层对象池外壳映射
        private readonly Dictionary<int, MonsterEntity> _visibleMonsterViews = new Dictionary<int, MonsterEntity>();
        private readonly Dictionary<int, ProjectileEntity> _visibleProjectileViews = new Dictionary<int, ProjectileEntity>();
        private readonly Dictionary<int, GemEntity> _visibleGemView = new Dictionary<int, GemEntity>();

        public int GetMaxMonsterCapacity() => MaxMonsters;
        public int CurrentAliveMonsters { get; private set; } = 0;

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _positionsA = new NativeArray<float2>(MaxMonsters, Allocator.Persistent);
            _positionsB = new NativeArray<float2>(MaxMonsters, Allocator.Persistent);
            _monsters = new NativeArray<MonsterData>(MaxMonsters, Allocator.Persistent);
            _projectiles = new NativeArray<ProjectileData>(MaxProjectiles, Allocator.Persistent);
            _gems = new NativeArray<GemData>(MaxGem, Allocator.Persistent);
            _monsterVisibilityState = new NativeArray<VisibilityState>(MaxMonsters, Allocator.Persistent);

            _monsterSpatialMap = new NativeParallelMultiHashMap<uint, int>(MaxMonsters, Allocator.Persistent);

            _shootRequests = new NativeQueue<ShootRequest>(Allocator.Persistent);
            _playerDamgeRequests = new NativeQueue<PlayerDamageRequest>(Allocator.Persistent);
            _monsterHitRequests = new NativeQueue<MonsterHitRequest>(Allocator.Persistent);
            _dropRequests = new NativeQueue<DropRequest>(Allocator.Persistent);
            _spawnMonsterRequests = new NativeQueue<SpawnMonsterRequest>(Allocator.Persistent);
            _spawnProjectileRequests = new NativeQueue<SpawnProjectileRequest>(Allocator.Persistent);
            _meleeSlashRequests = new NativeQueue<MeleeSlashRequest>(Allocator.Persistent);

            _magnetizedQueue = new NativeQueue<int>(Allocator.Persistent);
            _collectedQueue = new NativeQueue<int>(Allocator.Persistent);

            currPos = _positionsA;
            nextPos = _positionsB;
            
            for (int i = 0; i < MaxMonsters; i++)
            {
                _monsters[i] = new MonsterData {IsDead = true};
            }
        }

        private void OnDestroy()
        {
            // 释放原生内存前必须等待所有后台 Job 完成
            _pipelineHandle.Complete();
            
            if(_positionsA.IsCreated) _positionsA.Dispose();
            if(_positionsB.IsCreated) _positionsB.Dispose();
            if(_monsters.IsCreated) _monsters.Dispose();
            if(_projectiles.IsCreated) _projectiles.Dispose();
            if(_gems.IsCreated) _gems.Dispose();
            if(_monsterVisibilityState.IsCreated) _monsterVisibilityState.Dispose();

            if(_monsterSpatialMap.IsCreated) _monsterSpatialMap.Dispose();

            if(_shootRequests.IsCreated) _shootRequests.Dispose();
            if(_playerDamgeRequests.IsCreated) _playerDamgeRequests.Dispose();
            if(_dropRequests.IsCreated) _dropRequests.Dispose();
            if(_monsterHitRequests.IsCreated) _monsterHitRequests.Dispose();
            if (_spawnMonsterRequests.IsCreated) _spawnMonsterRequests.Dispose();
            if (_spawnProjectileRequests.IsCreated) _spawnProjectileRequests.Dispose();
            if(_meleeSlashRequests.IsCreated) _meleeSlashRequests.Dispose();

            if(_magnetizedQueue.IsCreated) _magnetizedQueue.Dispose();
            if(_collectedQueue.IsCreated) _collectedQueue.Dispose();
        }

        private void Update()
        {
            // 暂停时跳过排程，防止后台管线空转
            if(Time.timeScale <= 0f) return;

            NativeArray<float2> lastFramePos = _isPingPongSwapped ? _positionsB : _positionsA;

            // 1. 先结算本帧之前收集的玩家近战挥砍请求（基于上一帧已建好的空间哈希表）
            if(!_meleeSlashRequests.IsEmpty())
            {
                var meleeSlashJob = new MeleeSlashJob
                {
                    request = _meleeSlashRequests,
                    MonsterPos = lastFramePos,
                    Monsters = _monsters,
                    SpatiaMap = _monsterSpatialMap,
                    monsterHitRequests = _monsterHitRequests,    
                };
                JobHandle meleeHandle = meleeSlashJob.Schedule(_pipelineHandle);
                meleeHandle.Complete();
            }

            // 2. 交换双缓冲并清空旧空间哈希表
            _isPingPongSwapped = !_isPingPongSwapped;
            currPos = _isPingPongSwapped ? _positionsB : _positionsA;
            nextPos = _isPingPongSwapped ? _positionsA : _positionsB;

            float dt = Time.deltaTime;
            float2 playerPos = new float2(playerStats.transform.position.x, playerStats.transform.position.y);
            _monsterSpatialMap.Clear();

            // 3. 构建空间哈希 -> 位移与排斥 -> 远程 AI（串行依赖以规避对 _monsters 的并发写入冲突）
            var buildSpatiaJob = new BuildSpatialHashJob
            {
                MonstersCurrPos = currPos,
                Monsters = _monsters,
                SpatialMap = _monsterSpatialMap.AsParallelWriter(),
            };
            JobHandle hashHandle = buildSpatiaJob.Schedule(MaxMonsters, 64);

            var locomotionJob = new MonsterLocomotionJob
            {
                DeltaTime = dt,
                PlayerPos = playerPos,
                PlayerRadius = playerStats.CollisionRadius,
                MonstersCurrPos = currPos,
                SpatialMap = _monsterSpatialMap,
                Monsters = _monsters,
                NextPositions = nextPos,
            };
            JobHandle movehandle = locomotionJob.Schedule(MaxMonsters, 64, hashHandle);

            var rangedAIJob = new MonsterRangedAIJob
            {
                DeltaTime = dt,
                PlayerPos = playerPos,
                MonstersCurrPos = currPos,
                Monsters = _monsters,
                ShootRequests = _shootRequests.AsParallelWriter(),
            };
            JobHandle aiHandle = rangedAIJob.Schedule(MaxMonsters, 64, movehandle);

            // 4. 投掷物模拟、近战碰玩家与相机视锥滞回检测
            var proJob = new ProjectileSimulationJob
            {
                DeltaTime = dt,
                PlayerPos = playerPos,
                PlayerRadius = 0.4f,
                MonstersCurrPos = currPos,
                SpatialMap = _monsterSpatialMap,
                Monsters = _monsters,
                Projectiles = _projectiles,
                MonsterHitRequest = _monsterHitRequests.AsParallelWriter(),
                PlayerDamageRequests = _playerDamgeRequests.AsParallelWriter(),
            };
            JobHandle projHandle = proJob.Schedule(MaxProjectiles, 32, aiHandle);
        
            var hitPlayerJob = new MonsterHitPlayerJob
            {
                PlayerPosition = playerPos,
                PlayerCollisionRadius = 0.4f,
                MonstersCurrPos = currPos,
                Monsters = _monsters,
                PlayerDamgeRequests = _playerDamgeRequests.AsParallelWriter(),
            };
            JobHandle  hitHandle = hitPlayerJob.Schedule(MaxMonsters, 64, projHandle);

            // 经验水晶独立操作 _gems，无需依赖怪物管线，与主链完全并行
            var gemJob = new GemSimulationJob
            {
                DeltaTime = dt,
                PlayerPosition = playerPos,
                PickRadius = playerStats.PickupRadius,
                Gems = _gems,
                MagnetizedQueue = _magnetizedQueue.AsParallelWriter(),
                CollectedQueue = _collectedQueue.AsParallelWriter(),
            };
            JobHandle gemHandle = gemJob.Schedule(MaxGem, 64);

            Vector3 camPos = mainCamera.transform.position;
            float otherSize = mainCamera.orthographicSize;
            float aspect = mainCamera.aspect;

            // 视锥内外双层边界（Hysteresis），防止边缘实体反复借还对象池抖动
            var visibilityJob = new MonsterVisibilityJob
            {
                camPos = new float2(camPos.x, camPos.y),
                innerBoundX = otherSize * aspect + 1.5f,
                innerBoundY = otherSize + 1.5f,
                outerBoundX = otherSize * aspect + 3.0f,
                outerBoundY = otherSize + 3.0f,
                MonstersPos = currPos,
                Monsters = _monsters,
                VisibilityRes = _monsterVisibilityState,
            };
            JobHandle visHandle = visibilityJob.Schedule(MaxMonsters, 64, hitHandle);

            _pipelineHandle = JobHandle.CombineDependencies(visHandle, gemHandle);
            _hasScheduledThisFrame = true;
        }

        private void LateUpdate()
        {   
            if(!_hasScheduledThisFrame) return;
            _hasScheduledThisFrame = false;

            // 阻塞線程 直到完成Handle
            _pipelineHandle.Complete();

            // 阶段 1：消费跨线程事件队列与业务数值结算
            ProcessMonsterDamge();
            ProcessPlayerDamge();
            ProcessShootRequests();
            ProcessMagnetizedDeregistration(); // 必须在掉落聚合前释放被吸走水晶占用的网格名额
            ProcessDropClustering();
            ProcessCollectedGems();

            // 阶段 2：消费外部生成请求（为下一帧模拟注入新实体数据）
            ProcessSpawnMonster();
            ProcessSpawnProjectile();

            // 阶段 C：表现层对象池外壳同步（放在数据写入之后，实现零延迟显示）
            SyncProjectileViews();
            SyncGemViews();
            SyncMonsterViews();
        }

        /// <summary>
        /// 结算怪物受击扣血、击退、受击白闪、飘字及死亡掉落事件
        /// </summary>
        private void ProcessMonsterDamge()
        {
            while(_monsterHitRequests.TryDequeue(out var req))
            {
                int idx = req.MonsterIndex;
                MonsterData m = _monsters[idx];
                if(m.IsDead) continue;

                m.CurrentHp -= req.Damage;
                m.KnockbackVelocity = req.KnockbackVelocity;
                m.KnockbackTimer = req.KnockbackTimer;

                if(_visibleMonsterViews.TryGetValue(idx, out var view))
                {
                    view.TriggerHitFlash();

                    if(DamageNumberManager.Instance != null)
                    {
                        DamageNumberManager.Instance.Spawn(currPos[idx], req.Damage);
                    }
                }

                if(m.CurrentHp <= 0f)
                {
                    GemBaseConfig cfg = m.Type == MonsterType.Torch_Purple || m.Type == MonsterType.Archer_Red
                        ? GemConfigTable.Get(1)
                        : GemConfigTable.Get(2);

                    m.IsDead = true;
                    CurrentAliveMonsters = Mathf.Max(0, CurrentAliveMonsters - 1);
                    _dropRequests.Enqueue(new DropRequest
                    {
                        MonsterIndex = idx,
                        Position = currPos[idx],
                        ExpValue = cfg.ExpValue,
                        Tier = cfg.Tier,
                    });
                }
                _monsters[idx] = m;
            }
        }

        /// <summary>
        /// 结算玩家受击事件（同帧多次命中时取最高单次伤害，由 PlayerStats 结合无敌帧扣血）
        /// </summary>
        private void ProcessPlayerDamge()
        {
            float maxDamge = 0f;
            while(_playerDamgeRequests.TryDequeue(out var req))
            {
                if(req.Damage > maxDamge) maxDamge = req.Damage;
            }

            if(maxDamge > 0f)
            {
                playerStats.TakeDamge(maxDamge);
            }
        }

        /// <summary>
        /// 消费敌方远程开火请求并写入空闲投掷物槽位
        /// </summary>
        private void ProcessShootRequests()
        {
            while(_shootRequests.TryDequeue(out var req))
            {
                for(int i = 0; i<MaxProjectiles; i++)
                {
                    if(!_projectiles[i].isActive)
                    {
                        float2 diff = req.Target - req.Origin;
                        float sqrDist = math.lengthsq(diff);
                        // 规避起点与目标重合时 rsqrt(0) 产生 NaN
                        float2 dir = sqrDist > 0.0001f ? diff * math.rsqrt(sqrDist) : new float2(1f, 0f);

                        ProjectileBaseConfig cfg = ProjectileConfigTable.Get(req.Type);
                        _projectiles[i] = new ProjectileData
                        {
                            Type = req.Type,
                            Position = req.Origin,
                            Direction = dir,
                            Speed = cfg.Speed,
                            Damage = req.Damage * cfg.DamgeMul,
                            Radius = cfg.Radius,
                            RemainingLife = cfg.RemainingLife,
                            Penetration = cfg.Penetration,
                            isActive = true,
                        };
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 将刚进入磁吸状态的水晶从空间网格登记表中注销，防止后续掉落聚合误判满格
        /// </summary>
        private void ProcessMagnetizedDeregistration()
        {
            while(_magnetizedQueue.TryDequeue(out int gemIdx))
            {
                var gem = _gems[gemIdx];
                uint cellHash = SpatialHashUtils.Hash(gem.Position);
                if(_gridGemRegistry.TryGetValue(cellHash, out var list))
                {
                    list.Remove(gemIdx);
                }
            }
        }

        /// <summary>
        /// 回收死亡怪物外壳，并按空间网格上限执行经验水晶生成或就地聚合
        /// </summary>
        private void ProcessDropClustering()
        {
            while(_dropRequests.TryDequeue(out var req))
            {
                if(_visibleMonsterViews.TryGetValue(req.MonsterIndex, out var view))
                {
                    ObjectPoolMgr.Instance.Despawn(view);
                    _visibleMonsterViews.Remove(req.MonsterIndex);
                }

                uint cellhash = SpatialHashUtils.Hash(req.Position);
                if(!_gridGemRegistry.TryGetValue(cellhash, out var list))
                {
                    list = new List<int>(CellGemLimit + 1);
                    _gridGemRegistry[cellhash] = list;
                }

                if(list.Count < CellGemLimit)
                {
                    int emptyIdx = AllocatorGemSlot();
                    if(emptyIdx != -1)
                    {
                        _gems[emptyIdx] = new GemData
                        {
                            Id = emptyIdx,
                            Position = req.Position,
                            ExpValue = req.ExpValue,
                            Tier = req.Tier,
                            IsMagnetized = false,
                            IsActive = true,
                            Velocity = float2.zero,
                        };
                        list.Add(emptyIdx);
                    }
                }
                else
                {
                    // 单格达到上限：回收旧水晶并按质心合并为 1 颗高阶大水晶
                    float totallExp = req.ExpValue;
                    float2 centerOfMass = req.Position;
                
                    for(int i = 0; i<list.Count; i++)
                    {
                        int oldIdx = list[i];
                        totallExp += _gems[oldIdx].ExpValue;
                        centerOfMass += _gems[oldIdx].Position;

                        var oldGem = _gems[oldIdx];
                        oldGem.IsActive = false;
                        _gems[oldIdx] = oldGem;
                    }

                    centerOfMass /= list.Count + 1;
                    list.Clear();

                    int aggregatedSlotIdx = AllocatorGemSlot();
                    if(aggregatedSlotIdx != -1)
                    {
                        _gems[aggregatedSlotIdx] = new GemData
                        {
                            Id = aggregatedSlotIdx,
                            Position = centerOfMass,
                            ExpValue = totallExp,
                            Tier = 2,
                            IsMagnetized = false,
                            IsActive = true,
                            Velocity = float2.zero,
                        };
                        list.Add(aggregatedSlotIdx);
                    }
                }
            }
        }

        private int AllocatorGemSlot()
        {
            for(int i = 0; i<MaxGem; i++)
            {
                if(!_gems[i].IsActive) return i;
            }
            return -1;
        }

        /// <summary>
        /// 汇总本帧拾取的经验水晶并通知玩家进度管理器结算升级
        /// </summary>
        private void ProcessCollectedGems()
        {
            float totallExpGained = 0f;
            while(_collectedQueue.TryDequeue(out int gemIdx))
            {
                var gem = _gems[gemIdx];
                totallExpGained += gem.ExpValue;

                gem.IsActive = false;
                gem.IsMagnetized = false;
                gem.Velocity = float2.zero;
                _gems[gemIdx] = gem;
            }

            if(totallExpGained > 0f && playerProgressionMgr != null)
            {
                playerProgressionMgr.AddExp(totallExpGained);
            }
        }

        /// <summary>
        /// 怪物生成请求
        /// </summary>
        private void ProcessSpawnMonster()
        {
            while(_spawnMonsterRequests.TryDequeue(out var req))
            {
                for(int i = 0; i<MaxMonsters; i++)
                {
                    if (_monsters[i].IsDead)
                    {
                        _positionsA[i] = req.SpawnPos;
                        _positionsB[i] = req.SpawnPos;
                        // 初始设为视野外，防止下一帧视锥 Job 计算前误用旧槽位的可见状态
                        _monsterVisibilityState[i] = VisibilityState.FarOutSide;
                        _monsters[i] = req.Data;
                        CurrentAliveMonsters++;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 投掷物生成请求
        /// </summary>
        private void ProcessSpawnProjectile()
        {
            while(_spawnProjectileRequests.TryDequeue(out var req))
            {
                float2 diff = req.Target - req.Origin;
                float sqrLen = math.lengthsq(diff);
                float2 dir = sqrLen > 0.0001f ? diff * math.rsqrt(sqrLen) : new float2(1f, 0f);

                for(int i = 0; i<MaxProjectiles; i++)
                {
                    if(!_projectiles[i].isActive)
                    {
                        _projectiles[i] = new ProjectileData
                        {
                            Type = req.ConFig.type,
                            Position = req.Origin,
                            Direction = dir,
                            Speed = math.min(req.ConFig.Speed + req.ExtraSpeed, 25f), // 叠加玩家继承移速并限制上限
                            Damage = playerStats.Damage * req.ConFig.DamgeMul,
                            Radius = req.ConFig.Radius,
                            RemainingLife = req.ConFig.RemainingLife,
                            KnockbackValue = 8f,
                            KnockbackTime = 0.15f,
                            Penetration = req.ConFig.Penetration,
                            isActive = true,
                        };
                        break;
                    }
                } 
            }
        }

        /// <summary>
        /// 投掷物外壳显隐
        /// </summary>
        private void SyncProjectileViews()
        {
            for(int i = 0; i<MaxProjectiles; i++)
            {
                ProjectileData p = _projectiles[i];
                if(!p.isActive)
                {
                    if(_visibleProjectileViews.TryGetValue(i, out var deadview))
                    {
                        ObjectPoolMgr.Instance.Despawn(deadview);
                        _visibleProjectileViews.Remove(i);
                    }
                    continue;
                }

                if(!_visibleProjectileViews.TryGetValue(i, out var view))
                {
                    int typeIndex = (int)p.Type;
                    if(typeIndex >= 0 && 
                        typeIndex < projectilePrefabs.Length && 
                        projectilePrefabs[typeIndex] != null)
                    {
                        view = ObjectPoolMgr.Instance.Spawn(
                            projectilePrefabs[typeIndex],
                            new Vector3(p.Position.x, p.Position.y, 0f),
                            Quaternion.identity
                        );
                        view.Init(new Vector3(p.Position.x, p.Position.y, 0f), p.Direction);
                        _visibleProjectileViews[i] = view;
                    }
                }

                if(view != null)
                {
                    view.UpdateTransform(p.Position, p.Direction);
                }
            }
        }

        /// <summary>
        /// 经验水晶外壳显隐
        /// </summary>
        private void SyncGemViews()
        {
            for(int i = 0; i<MaxGem; i++)
            {
                GemData data = _gems[i];
                if(!data.IsActive)
                {
                    if(_visibleGemView.TryGetValue(i, out var deadView))
                    {
                        ObjectPoolMgr.Instance.Despawn(deadView);
                        _visibleGemView.Remove(i);
                    }
                    continue;
                }

                if(!_visibleGemView.TryGetValue(i, out var view))
                {
                    if(gemPrefabs != null)
                    {
                        view = ObjectPoolMgr.Instance.Spawn(
                            gemPrefabs, 
                            new Vector3(data.Position.x, data.Position.y, 0f),
                            Quaternion.identity
                        );
                        view.SetTier(data.Tier);
                        _visibleGemView[i] = view;
                    }
                }

                if(view != null)
                {
                    view.UpdatePos(new Vector3(data.Position.x, data.Position.y, 0f));
                }
            }
        }

        /// <summary>
        /// 怪物外壳显隐 移动与朝向
        /// </summary>
        private void SyncMonsterViews()
        {
            float dt = Time.deltaTime;
            float playerPosX = playerStats.transform.position.x;

            for(int i = 0; i<MaxMonsters; i++)
            {
                MonsterData m = _monsters[i];
                if(m.IsDead)
                {
                    if(_visibleMonsterViews.TryGetValue(i, out var deadView))
                    {
                        ObjectPoolMgr.Instance.Despawn(deadView);
                        _visibleMonsterViews.Remove(i);
                    }
                    continue;
                }
                
                VisibilityState state = _monsterVisibilityState[i];
                float2 pos = currPos[i];
                float2 next = nextPos[i];
                // 按槽位微调 Z 轴偏移，避免同层大量 Sprite 重叠时产生闪烁
                float stableZ = i % 1024 * 0.0001f;

                switch(state)
                {
                    case VisibilityState.Inside:
                    {
                        if(!_visibleMonsterViews.TryGetValue(i, out var view))
                        {
                            int typeIndex = (int)m.Type;
                            if(typeIndex >= 0 && 
                                typeIndex < monsterPrefabs.Length && 
                                monsterPrefabs[typeIndex] != null)
                            {
                                view = ObjectPoolMgr.Instance.Spawn(
                                    monsterPrefabs[typeIndex],
                                    new Vector3(pos.x, pos. y, stableZ),
                                    Quaternion.identity
                                );
                                _visibleMonsterViews[i] = view;
                            }
                        }

                        if(view != null)
                        {
                            UpdateMonsterView(view, in m, pos, next, stableZ, playerPosX, dt);
                        }
                        break;
                    }

                    case VisibilityState.Hysteresis:
                    {
                        if(_visibleMonsterViews.TryGetValue(i, out var view))
                        {
                            UpdateMonsterView(view, in m, pos, next, stableZ, playerPosX, dt);
                        }
                        break;    
                    }

                    case VisibilityState.FarOutSide:
                    {
                        if(_visibleMonsterViews.TryGetValue(i, out var view))
                        {
                            ObjectPoolMgr.Instance.Despawn(view);
                            _visibleMonsterViews.Remove(i);
                        }
                        break;
                    }
                }
            }
        }
        
        /// <summary>
        /// 统一同步单只可见怪物的坐标、朝向、受击白闪与移动动画参数
        /// </summary>
        private void UpdateMonsterView(MonsterEntity view,in MonsterData m,float2 pos,float2 next,float stableZ,float playerPosX,float dt)
        {
            view.transform.position = new Vector3(pos.x, pos.y, stableZ);
            view.SetFacing(playerPosX - pos.x);
            view.UpdateFlash(dt);

            // 受击击退期间暂停移动动画播放
            if (m.KnockbackTimer > 0f || dt <= 0.0001f)
            {
                view.SetMoveAnim(0f, 0f);
                return;
            }

            float2 velocity = (next - pos) / dt;
            float speedSq = math.lengthsq(velocity);

            // 速度阈值（0.25 单位/秒的平方），过滤远程怪站定期间被挤推产生的微小抖动
            if (speedSq > 0.0625f)
            {
                float2 moveDir = velocity * math.rsqrt(speedSq);
                view.SetMoveAnim(moveDir.x, moveDir.y);
            }
            else
            {
                view.SetMoveAnim(0f, 0f);
            }
        }

        #region 外部调用接口

        /// <summary>
        /// 入队生成一只怪物
        /// </summary>
        public bool TrySpawnMonster(MonsterData data, float2 spawnPos)
        {
            _spawnMonsterRequests.Enqueue(new SpawnMonsterRequest
            {
                Data = data,
                SpawnPos = spawnPos,
            });
            return true;
        }

        /// <summary>
        /// 入队生成玩家投掷物 继承玩家移动速度
        /// </summary>
        public bool TrySpawnProjectile(float2 origin, float2 target, ProjectileType type, float extraSpeed)
        {
            _spawnProjectileRequests.Enqueue(new SpawnProjectileRequest
            {
                Origin = origin,
                Target = target,
                ConFig = ProjectileConfigTable.Get(type),
                ExtraSpeed = extraSpeed,
            });
            return true;
        }

        /// <summary>
        /// 入队玩家近战挥砍判定请求
        /// </summary>
        public void ExecuteMeleeSlashDamage(float2 centerPos, float radius, float damge, float KnockbackPower, float knockbackDuration)
        {
            if (!_pipelineHandle.IsCompleted)
            {
                _pipelineHandle.Complete();
            }

            _meleeSlashRequests.Enqueue(new MeleeSlashRequest
            {
                CenterPos = centerPos,
                Radius = radius,
                Damage = damge,
                KnockbackPower = KnockbackPower,
                KnockbackDuration = knockbackDuration,
            });
        }
        
        #endregion
    }
}