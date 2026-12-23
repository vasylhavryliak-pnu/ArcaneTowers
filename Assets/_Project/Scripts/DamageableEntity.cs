using System.Collections.Generic;
using UnityEngine;

public enum Team
{
    Player,
    Enemy
}

public abstract class DamageableEntity : MonoBehaviour
{
    public static readonly List<DamageableEntity> ActiveEntities = new List<DamageableEntity>();
    private static Sprite whitePixelSprite;

    [Header("Entity Core")]
    [SerializeField] protected Team team = Team.Player;
    [SerializeField] protected float maxHealth = 100f;
    [SerializeField] protected float bodyRadius = 0.25f;

    [Header("Health Bar")]
    [SerializeField] private float hpBarWidth = 0.8f;
    [SerializeField] private float hpBarHeight = 0.11f;
    [SerializeField] private float hpBarExtraOffsetY = 0.16f;
    [SerializeField] private bool hideHealthBarWhenFull = true;

    [Header("Damage Flash")]
    [SerializeField] private Color flashColor = new Color(1f, 0.55f, 0.55f, 1f);
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Animation")]
    [SerializeField] protected bool enableAnimations = true;
    [SerializeField] private float hitAnimDuration = 0.14f;
    [SerializeField] private float hitShakeAmplitude = 0.055f;
    [SerializeField] private float hitSquashAmount = 0.08f;
    [SerializeField] private float attackAnimDuration = 0.2f;
    [SerializeField] private float meleeLungeDistance = 0.22f;
    [SerializeField] private float recoilSquashAmount = 0.1f;
    [SerializeField] private float recoilDistance = 0.08f;
    [SerializeField] private float spawnAnimDuration = 0.24f;
    [SerializeField] private float deathAnimDuration = 0.22f;

    public Team EntityTeam => team;
    public float MaxHealth => maxHealth;
    public float CurrentHealth { get; protected set; }
    public float BodyRadius => bodyRadius;
    public bool IsAlive { get; protected set; } = true;
    public virtual bool IsFlying => false;
    protected virtual bool PlaySpawnAnimationOnStart => false;

    protected SpriteRenderer spriteRenderer;
    protected Transform visualTransform;
    protected MatchManager matchManager => MatchManager.Instance;
    protected float animPhase;

    private SpriteRenderer rootSpriteRenderer;
    private Color baseColor = Color.white;
    private bool baseColorInitialized;
    private float flashTimer;

    private float hitAnimTimer;
    private float attackAnimTimer;
    private Vector2 attackAnimDir = Vector2.up;
    private bool attackIsMelee;
    private float spawnAnimTimer;

    private float pulseAnimTimer;
    private float pulseAnimDuration = 0.3f;
    private float pulseAmpX;
    private float pulseAmpY;
    private float pulseHopHeight;
    private bool pulseStartImmediate;

    private bool isDying;
    private float deathAnimTimer;
    private float deathTiltDir = 1f;

    private GameObject hpBarRoot;
    private SpriteRenderer hpBarFill;
    private float hpBarInnerWidth;

    protected virtual void Awake()
    {
        SetupVisualChild();
        CurrentHealth = maxHealth;
        IsAlive = true;
        animPhase = Random.Range(0f, Mathf.PI * 2f);
        deathTiltDir = animPhase > Mathf.PI ? 1f : -1f;
    }

    protected virtual void OnEnable()
    {
        if (!ActiveEntities.Contains(this))
            ActiveEntities.Add(this);
    }

    protected virtual void OnDisable()
    {
        ActiveEntities.Remove(this);
    }

    protected virtual void Start()
    {
        if (!baseColorInitialized && spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
            baseColorInitialized = true;
        }

        CreateHealthBar();
        UpdateHealthBar();

        if (enableAnimations && PlaySpawnAnimationOnStart)
        {
            spawnAnimTimer = Mathf.Max(0.01f, spawnAnimDuration);
        }
    }

    protected virtual void Update()
    {
        float dt = Time.deltaTime;

        if (isDying)
        {
            deathAnimTimer -= dt;
            if (deathAnimTimer <= 0f)
            {
                Destroy(gameObject);
            }
            return;
        }

        if (flashTimer > 0f && spriteRenderer != null)
        {
            flashTimer = Mathf.Max(0f, flashTimer - dt);
            spriteRenderer.color = Color.Lerp(baseColor, flashColor, flashTimer / Mathf.Max(0.001f, flashDuration));
        }

        if (hitAnimTimer > 0f)
            hitAnimTimer = Mathf.Max(0f, hitAnimTimer - dt);

        if (attackAnimTimer > 0f)
            attackAnimTimer = Mathf.Max(0f, attackAnimTimer - dt);

        if (spawnAnimTimer > 0f)
            spawnAnimTimer = Mathf.Max(0f, spawnAnimTimer - dt);

        if (pulseAnimTimer > 0f)
            pulseAnimTimer = Mathf.Max(0f, pulseAnimTimer - dt);
    }

    protected virtual void LateUpdate()
    {
        ApplyVisualAnimation();
    }

    private void SetupVisualChild()
    {
        rootSpriteRenderer = GetComponent<SpriteRenderer>();
        if (rootSpriteRenderer == null)
        {
            spriteRenderer = null;
            visualTransform = null;
            return;
        }

        GameObject visualObj = new GameObject("Visual");
        visualObj.transform.SetParent(transform, false);
        visualObj.transform.localPosition = Vector3.zero;
        visualObj.transform.localRotation = Quaternion.identity;
        visualObj.transform.localScale = Vector3.one;

        SpriteRenderer visualSR = visualObj.AddComponent<SpriteRenderer>();
        visualSR.sprite = rootSpriteRenderer.sprite;
        visualSR.color = rootSpriteRenderer.color;
        visualSR.sharedMaterial = rootSpriteRenderer.sharedMaterial;
        visualSR.sortingLayerID = rootSpriteRenderer.sortingLayerID;
        visualSR.sortingOrder = rootSpriteRenderer.sortingOrder;
        visualSR.flipX = rootSpriteRenderer.flipX;
        visualSR.flipY = rootSpriteRenderer.flipY;
        visualSR.drawMode = rootSpriteRenderer.drawMode;
        if (rootSpriteRenderer.drawMode != SpriteDrawMode.Simple)
            visualSR.size = rootSpriteRenderer.size;
        visualSR.spriteSortPoint = rootSpriteRenderer.spriteSortPoint;
        visualSR.maskInteraction = rootSpriteRenderer.maskInteraction;
        visualSR.renderingLayerMask = rootSpriteRenderer.renderingLayerMask;

        rootSpriteRenderer.enabled = false;

        visualTransform = visualObj.transform;
        spriteRenderer = visualSR;
    }

    protected void SyncBaseColor()
    {
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
            baseColorInitialized = true;
        }
    }

    protected void PlayAttackAnim(Vector3 targetPos, bool isMelee)
    {
        if (!enableAnimations) return;

        Vector2 dir = new Vector2(targetPos.x - transform.position.x, targetPos.y - transform.position.y);
        attackAnimDir = dir.sqrMagnitude > 0.0001f
            ? dir.normalized
            : (team == Team.Player ? Vector2.up : Vector2.down);

        attackIsMelee = isMelee;
        attackAnimTimer = Mathf.Max(0.01f, attackAnimDuration);
    }

    protected void PlayPulseAnim(float duration, float scaleAmpX, float scaleAmpY, float hopHeight, bool startImmediate)
    {
        if (!enableAnimations) return;

        pulseAnimDuration = Mathf.Max(0.01f, duration);
        pulseAnimTimer = pulseAnimDuration;
        pulseAmpX = scaleAmpX;
        pulseAmpY = scaleAmpY;
        pulseHopHeight = hopHeight;
        pulseStartImmediate = startImmediate;
    }

    protected void StartDeathFade()
    {
        if (!enableAnimations || deathAnimDuration <= 0.001f)
        {
            Destroy(gameObject);
            return;
        }

        isDying = true;
        deathAnimTimer = deathAnimDuration;
    }

    protected virtual void GetLocomotionPose(out Vector3 worldOffset, out float rotZ, out float scaleMultX, out float scaleMultY)
    {
        worldOffset = Vector3.zero;
        rotZ = 0f;
        scaleMultX = 1f;
        scaleMultY = 1f;
    }

    private void ApplyVisualAnimation()
    {
        if (visualTransform == null) return;

        if (!enableAnimations)
        {
            visualTransform.localPosition = Vector3.zero;
            visualTransform.localRotation = Quaternion.identity;
            visualTransform.localScale = Vector3.one;
            return;
        }

        Vector3 worldOffset = Vector3.zero;
        float rotZ = 0f;
        float scaleX = 1f;
        float scaleY = 1f;

        if (isDying)
        {
            float p = Mathf.Clamp01(1f - deathAnimTimer / Mathf.Max(0.001f, deathAnimDuration));
            float s = p < 0.25f
                ? Mathf.Lerp(1f, 1.15f, p / 0.25f)
                : Mathf.Lerp(1.15f, 0.25f, (p - 0.25f) / 0.75f);

            scaleX = s;
            scaleY = s;
            rotZ = deathTiltDir * p * 22f;

            if (spriteRenderer != null)
            {
                float alpha = Mathf.Lerp(baseColor.a, 0f, p);
                spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }
        }
        else
        {
            GetLocomotionPose(out worldOffset, out rotZ, out scaleX, out scaleY);

            if (spawnAnimTimer > 0f && spawnAnimDuration > 0.001f)
            {
                float t = Mathf.Clamp01(1f - spawnAnimTimer / spawnAnimDuration);
                worldOffset.y += (1f - t) * (1f - t) * 0.28f;

                float s;
                if (t < 0.65f)
                {
                    float k = t / 0.65f;
                    s = Mathf.Lerp(0.35f, 1.12f, 1f - (1f - k) * (1f - k));
                }
                else
                {
                    float k = (t - 0.65f) / 0.35f;
                    s = Mathf.Lerp(1.12f, 1f, k);
                }

                scaleX *= s;
                scaleY *= s;
            }

            if (attackAnimTimer > 0f && attackAnimDuration > 0.001f)
            {
                float p = Mathf.Clamp01(1f - attackAnimTimer / attackAnimDuration);
                if (attackIsMelee)
                {
                    float thrust = p < 0.3f ? (p / 0.3f) : Mathf.Clamp01(1f - (p - 0.3f) / 0.7f);
                    worldOffset.x += attackAnimDir.x * meleeLungeDistance * thrust;
                    worldOffset.y += attackAnimDir.y * meleeLungeDistance * thrust;
                    scaleX *= 1f - 0.06f * thrust;
                    scaleY *= 1f + 0.12f * thrust;
                }
                else
                {
                    float kick = p < 0.25f ? (p / 0.25f) : Mathf.Clamp01(1f - (p - 0.25f) / 0.75f);
                    worldOffset.x -= attackAnimDir.x * recoilDistance * kick;
                    worldOffset.y -= attackAnimDir.y * recoilDistance * kick;
                    scaleX *= 1f + recoilSquashAmount * kick;
                    scaleY *= 1f - recoilSquashAmount * kick;
                }
            }

            if (hitAnimTimer > 0f && hitAnimDuration > 0.001f)
            {
                float decay = hitAnimTimer / hitAnimDuration;
                worldOffset.x += Mathf.Sin(hitAnimTimer * 70f) * hitShakeAmplitude * decay;
                scaleX *= 1f + hitSquashAmount * decay;
                scaleY *= 1f - hitSquashAmount * decay;
            }

            if (pulseAnimTimer > 0f && pulseAnimDuration > 0.001f)
            {
                float t = Mathf.Clamp01(1f - pulseAnimTimer / pulseAnimDuration);
                float ease = pulseStartImmediate ? (1f - t) * (1f - t) : Mathf.Sin(t * Mathf.PI);
                scaleX *= 1f + pulseAmpX * ease;
                scaleY *= 1f + pulseAmpY * ease;
                worldOffset.y += pulseHopHeight * Mathf.Sin(t * Mathf.PI);
            }
        }

        Vector3 lossy = transform.lossyScale;
        float safeX = Mathf.Abs(lossy.x) > 0.0001f ? lossy.x : 1f;
        float safeY = Mathf.Abs(lossy.y) > 0.0001f ? lossy.y : 1f;

        visualTransform.localPosition = new Vector3(worldOffset.x / safeX, worldOffset.y / safeY, 0f);
        visualTransform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        visualTransform.localScale = new Vector3(scaleX, scaleY, 1f);
    }

    public virtual void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        flashTimer = flashDuration;
        hitAnimTimer = hitAnimDuration;
        UpdateHealthBar();

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    public virtual void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f) return;

        float previous = CurrentHealth;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        UpdateHealthBar();

        if (CurrentHealth > previous && pulseAnimTimer <= 0f)
        {
            PlayPulseAnim(0.22f, 0.08f, 0.1f, 0.04f, false);
        }
    }

    protected void Die()
    {
        if (!IsAlive) return;

        IsAlive = false;
        ActiveEntities.Remove(this);

        flashTimer = 0f;
        hitAnimTimer = 0f;
        attackAnimTimer = 0f;
        spawnAnimTimer = 0f;
        pulseAnimTimer = 0f;

        if (hpBarRoot != null)
            hpBarRoot.SetActive(false);

        if (spriteRenderer != null)
            spriteRenderer.color = baseColor;

        OnDied();
    }

    protected abstract void OnDied();

    private void CreateHealthBar()
    {
        if (hpBarRoot != null || spriteRenderer == null) return;

        Sprite pixel = GetWhiteSprite();

        hpBarRoot = new GameObject("HealthBar");
        hpBarRoot.transform.SetParent(transform, false);

        Vector3 lossy = transform.lossyScale;
        float safeX = Mathf.Abs(lossy.x) > 0.0001f ? lossy.x : 1f;
        float safeY = Mathf.Abs(lossy.y) > 0.0001f ? lossy.y : 1f;
        hpBarRoot.transform.localScale = new Vector3(1f / safeX, 1f / safeY, 1f);

        Bounds bounds;
        if (visualTransform != null)
        {
            Vector3 savedPos = visualTransform.localPosition;
            Quaternion savedRot = visualTransform.localRotation;
            Vector3 savedScale = visualTransform.localScale;
            visualTransform.localPosition = Vector3.zero;
            visualTransform.localRotation = Quaternion.identity;
            visualTransform.localScale = Vector3.one;

            bounds = spriteRenderer.bounds;

            visualTransform.localPosition = savedPos;
            visualTransform.localRotation = savedRot;
            visualTransform.localScale = savedScale;
        }
        else
        {
            bounds = spriteRenderer.bounds;
        }

        hpBarRoot.transform.position = new Vector3(bounds.center.x, bounds.max.y + hpBarExtraOffsetY, 0f);

        GameObject bgObj = new GameObject("BG", typeof(SpriteRenderer));
        bgObj.transform.SetParent(hpBarRoot.transform, false);
        bgObj.transform.localScale = new Vector3(hpBarWidth, hpBarHeight, 1f);
        SpriteRenderer bgRenderer = bgObj.GetComponent<SpriteRenderer>();
        bgRenderer.sprite = pixel;
        bgRenderer.color = new Color(0.08f, 0.09f, 0.12f, 0.9f);
        bgRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        bgRenderer.sortingOrder = 5000;

        hpBarInnerWidth = Mathf.Max(0.05f, hpBarWidth - 0.04f);
        float innerHeight = Mathf.Max(0.03f, hpBarHeight - 0.04f);

        GameObject fillObj = new GameObject("Fill", typeof(SpriteRenderer));
        fillObj.transform.SetParent(hpBarRoot.transform, false);
        fillObj.transform.localScale = new Vector3(hpBarInnerWidth, innerHeight, 1f);
        hpBarFill = fillObj.GetComponent<SpriteRenderer>();
        hpBarFill.sprite = pixel;
        hpBarFill.color = team == Team.Player
            ? new Color(0.24f, 0.82f, 0.35f, 1f)
            : new Color(0.91f, 0.27f, 0.27f, 1f);
        hpBarFill.sortingLayerID = spriteRenderer.sortingLayerID;
        hpBarFill.sortingOrder = 5001;
    }

    protected void UpdateHealthBar()
    {
        if (hpBarRoot == null || hpBarFill == null) return;

        float ratio = maxHealth > 0f ? Mathf.Clamp01(CurrentHealth / maxHealth) : 0f;
        bool shouldShow = IsAlive && (!hideHealthBarWhenFull || ratio < 0.999f);
        hpBarRoot.SetActive(shouldShow);

        if (!shouldShow) return;

        float innerHeight = hpBarFill.transform.localScale.y;
        hpBarFill.transform.localScale = new Vector3(hpBarInnerWidth * ratio, innerHeight, 1f);
        hpBarFill.transform.localPosition = new Vector3(-hpBarInnerWidth * 0.5f * (1f - ratio), 0f, 0f);
    }

    private static Sprite GetWhiteSprite()
    {
        if (whitePixelSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            whitePixelSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }
        return whitePixelSprite;
    }
}