using UnityEngine;
using UnityEngine.InputSystem;

namespace Player
{   
    /// <summary>
    /// 玩家纯数学八向移动控制器 基于新版 Input System
    /// </summary>
    public class PlayerMove : MonoBehaviour
    {   
        public static PlayerMove Instance;

        [Header("输入配置")]
        [SerializeField] private InputActionReference moveActionRef;

        [Header("渲染引用")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private static readonly int HorizontalHash = Animator.StringToHash("horizontal");
        private static readonly int VerticalHash = Animator.StringToHash("vertical");
        private static readonly int IsKnockBackHash = Animator.StringToHash("isKnockBack");

        private const float _DiagonalFactor = 0.70710678f; // 1 / sqrt(2)，校正斜向移动速度

        private PlayerStats _stats;
        private Animator _animator;
        
        private Vector2 _rawInput;
        private Vector2 _moveDir;

        private bool _isKnockBack;
        private float _knockTimer;
        private Vector2 _knockDir;
        private float _knockForce;
        private float _knockDuration;
        private float _speedRatio;

        public Vector2 LastFacingDir{get;private set;} = Vector2.left;
        public Vector2 CurrentVelocity { get; private set; }
        public bool IsMoving => _moveDir != Vector2.zero;

        void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if(_stats == null)
            {
                _stats = GetComponent<PlayerStats>();
            }
            if(spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if(_animator == null)
            {
                _animator = GetComponent<Animator>();
            }
        }

        void OnEnable()
        {
            if(moveActionRef != null)
            {
                moveActionRef.action.Enable();
            }
        }

        void OnDisable() 
        {
            if(moveActionRef != null)
            {
                moveActionRef.action.Disable();
            }
        }

        void Update()
        {
            if((_stats != null && _stats.IsDead) || Time.timeScale <= 0f)
            {
                CurrentVelocity = Vector2.zero;
                return;
            }

            if(!_isKnockBack)
            {
                ReadInput();
                UpdateFacingDir();
                ApplyMovement();
            }
            else
            {
                CurrentVelocity = Vector2.zero;
                KnockBacking();
            }
        }
        

        /// <summary>
        /// 触发受击击退与短暂硬直
        /// </summary>
        public void Knockback(Vector2 dir, float force, float stunTime)
        {
            if(_isKnockBack || stunTime <= 0f) return;

            _isKnockBack = true;
            if(_animator != null)
            {
                _animator.SetBool(IsKnockBackHash, true);
            }

            _knockTimer = stunTime;
            _knockDir = dir;
            _knockForce = force;
            _knockDuration = stunTime;
        }

        /// <summary>
        /// 逐帧结算击退阻尼位移
        /// </summary>
        public void KnockBacking()
        {
            _speedRatio = _knockTimer / _knockDuration;
            transform.position += (Vector3)(_knockDir * (_knockForce * _speedRatio * Time.deltaTime));

            _knockTimer -= Time.deltaTime;
            if(_knockTimer <= 0f)
            {
                _isKnockBack = false;
                if(_animator != null)
                {
                    _animator.SetBool(IsKnockBackHash, false);
                }
            }
        }

        private void ReadInput()
        {
            _rawInput = moveActionRef != null ? 
                moveActionRef.action.ReadValue<Vector2>() : 
                Vector2.zero;

            int x = _rawInput.x > 0f ? 1 : (_rawInput.x < 0f ? -1 : 0);
            int y = _rawInput.y > 0f ? 1 : (_rawInput.y < 0f ? -1 : 0);
            
            if(_animator != null)
            {
                _animator.SetFloat(HorizontalHash, Mathf.Abs(x));
                _animator.SetFloat(VerticalHash, Mathf.Abs(y));
            }

            if(x != 0 && y != 0)
            {
                _moveDir.x = x * _DiagonalFactor;
                _moveDir.y = y * _DiagonalFactor;
            }
            else
            {
                _moveDir.x = x;
                _moveDir.y = y; 
            }
        }

        private void UpdateFacingDir()
        {
            if(_moveDir == Vector2.zero) return;

            LastFacingDir = _moveDir;

            if(spriteRenderer != null)
            {
                if(_moveDir.x > 0.01f)
                {
                    spriteRenderer.flipX = false;
                }
                else if(_moveDir.x < -0.01f)
                {
                    spriteRenderer.flipX = true;
                }
            }
        }

        private void ApplyMovement()
        {
            if(!IsMoving)
            {
                CurrentVelocity = Vector2.zero;
                return;
            }

            float speed = _stats != null ? _stats.MoveSpeed : 5f;
            CurrentVelocity = _moveDir * speed;
            transform.position += (Vector3)(CurrentVelocity * Time.deltaTime);
        }
    }
}