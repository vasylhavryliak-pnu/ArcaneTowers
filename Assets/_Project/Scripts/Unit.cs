using UnityEngine;

public class Unit : DamageableEntity
{
    [Header("Unit Combat")]
    [SerializeField] private float moveSpeed = 1.0f;
    [SerializeField] private float attackDamage = 35f;
    [SerializeField] private float attackRange = 0.4f;
    [SerializeField] private float attackCooldown = 1.0f;
    [SerializeField] private float aggroRange = 1.8f;
    [SerializeField] private bool isFlying;
    [SerializeField] private bool canHitFlying = true;
    [SerializeField] private bool targetBuildingsOnly;

    [Header("Team Sprites")]
    [SerializeField] private Sprite playerSprite;
    [SerializeField] private Sprite enemySprite;
    [SerializeField] private Color missingEnemyTint = new Color(1f, 0.65f, 0.65f, 1f);

    [Header("Spacing")]
    [SerializeField] private float separationRadius = 0.4f;
    [SerializeField] private float separationStrength = 1.2f;

    [Header("Projectile (Optional)")]
    [SerializeField] private GameObject playerProjectilePrefab;
    [SerializeField] private GameObject enemyProjectilePrefab;
    [SerializeField] private Vector3 projectileSpawnOffset = new Vector3(0f, 0.2f, 0f);

    [Header("Unit Animation")]
    [SerializeField] private float walkHopHeight = 0.085f;
    [SerializeField] private float walkTiltDegrees = 6f;
    [SerializeField] private float walkSquashAmount = 0.055f;
    [SerializeField] private float walkBobBaseSpeed = 3.8f;
    [SerializeField] private float hoverHeight = 0.09f;
    [SerializeField] private float hoverSpeed = 3.6f;
    [SerializeField] private float hoverBankDegrees = 10f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField, Range(0f, 1f)] private float attackVolume = 0.75f;
    [SerializeField] private float attackMaxDuration = 0f;
    [SerializeField] private AudioClip deathSound;
    [SerializeField, Range(0f, 1f)] private float deathVolume = 0.8f;

    public override bool IsFlying => isFlying;
    protected override bool PlaySpawnAnimationOnStart => true;

    private Transform leftBridge;
    private Transform rightBridge;
    private float cooldownTimer;

    private Vector3 lastPosition;
    private float moveWeight;
    private float walkCycle;
    private float currentVelX;
    private float currentTilt;

    protected override void Awake()
    {
        base.Awake();
        lastPosition = transform.position;
    }

    public void Initialize(Team unitTeam, Transform bridgeLeft, Transform bridgeRight)
    {
        team = unitTeam;
        leftBridge = bridgeLeft;
        rightBridge = bridgeRight;

        if (spriteRenderer != null)
        {
            if (team == Team.Player && playerSprite != null)
            {
                spriteRenderer.sprite = playerSprite;
                spriteRenderer.color = Color.white;
            }
            else if (team == Team.Enemy && enemySprite != null)
            {
                spriteRenderer.sprite = enemySprite;
                spriteRenderer.color = Color.white;
            }
            else if (playerSprite != null)
            {
                spriteRenderer.sprite = playerSprite;
                spriteRenderer.color = team == Team.Enemy ? missingEnemyTint : Color.white;
            }
        }

        lastPosition = transform.position;
        SyncBaseColor();
        UpdateHealthBar();
    }

    protected override void Update()
    {
        base.Update();

        if (!IsAlive || (matchManager != null && matchManager.IsMatchOver))
            return;

        cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);

        DamageableEntity target = FindTarget();
        if (target == null) return;

        float edgeDist = Mathf.Max(0f, Vector2.Distance(transform.position, target.transform.position) - target.BodyRadius);
        if (edgeDist <= attackRange)
        {
            if (cooldownTimer <= 0f)
            {
                PerformAttack(target);
                cooldownTimer = attackCooldown;
            }
        }
        else
        {
            Vector3 movePoint = GetMovePointWithBridges(target.transform.position);
            Vector3 nextPos = Vector3.MoveTowards(transform.position, movePoint, moveSpeed * Time.deltaTime);
            nextPos += CalculateSeparation() * Time.deltaTime;
            nextPos.z = 0f;
            transform.position = nextPos;
        }
    }

    protected override void LateUpdate()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }

        UpdateLocomotionState();
        base.LateUpdate();
    }

    private void UpdateLocomotionState()
    {
        float dt = Time.deltaTime;
        if (dt <= 0.0001f) return;

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;

        float speed = new Vector2(delta.x, delta.y).magnitude / dt;
        currentVelX = delta.x / dt;

        bool moving = IsAlive && speed > 0.05f;
        moveWeight = Mathf.MoveTowards(moveWeight, moving ? 1f : 0f, dt * 8f);

        if (!isFlying && moveWeight > 0.01f)
        {
            float bobSpeed = Mathf.Max(walkBobBaseSpeed, moveSpeed * 9.5f);
            walkCycle += dt * bobSpeed * moveWeight;
        }

        float targetTilt = isFlying && IsAlive
            ? Mathf.Clamp(-currentVelX * 7f, -hoverBankDegrees, hoverBankDegrees)
            : 0f;
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, dt * 8f);
    }

    protected override void GetLocomotionPose(out Vector3 worldOffset, out float rotZ, out float scaleMultX, out float scaleMultY)
    {
        worldOffset = Vector3.zero;
        rotZ = 0f;
        scaleMultX = 1f;
        scaleMultY = 1f;

        if (isFlying)
        {
            float hover = Mathf.Sin(Time.time * hoverSpeed + animPhase) * hoverHeight;
            float pulse = Mathf.Sin(Time.time * hoverSpeed + animPhase) * 0.025f;
            worldOffset.y += hover;
            rotZ = currentTilt;
            scaleMultX = 1f - pulse * 0.5f;
            scaleMultY = 1f + pulse;
            return;
        }

        float absSin = Mathf.Abs(Mathf.Sin(walkCycle));
        worldOffset.y += absSin * walkHopHeight * moveWeight;
        rotZ = Mathf.Sin(walkCycle) * walkTiltDegrees * moveWeight;

        float stepBounce = (absSin - 0.5f) * 2f * walkSquashAmount * moveWeight;
        scaleMultX = 1f - stepBounce;
        scaleMultY = 1f + stepBounce;

        float breathe = Mathf.Sin(Time.time * 2.6f + animPhase) * 0.02f * (1f - moveWeight);
        scaleMultX *= 1f - breathe * 0.5f;
        scaleMultY *= 1f + breathe;
    }

    private void PerformAttack(DamageableEntity target)
    {
        GameObject chosenPrefab = team == Team.Player
            ? playerProjectilePrefab
            : (enemyProjectilePrefab != null ? enemyProjectilePrefab : playerProjectilePrefab);

        if (chosenPrefab != null)
        {
            Vector3 spawnPos = transform.position + projectileSpawnOffset;
            spawnPos.z = 0f;
            GameObject obj = Instantiate(chosenPrefab, spawnPos, Quaternion.identity);
            Projectile proj = obj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Launch(target, attackDamage);
                PlayAttackAnim(target.transform.position, false);
                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySfx(attackSound, attackVolume, attackMaxDuration);
                return;
            }
            Destroy(obj);
        }

        PlayAttackAnim(target.transform.position, true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(attackSound, attackVolume, attackMaxDuration);
        target.TakeDamage(attackDamage);
    }

    private DamageableEntity FindTarget()
    {
        DamageableEntity closestUnit = null;
        float bestUnitDist = float.MaxValue;

        DamageableEntity closestTower = null;
        float bestTowerDist = float.MaxValue;

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            DamageableEntity candidate = ActiveEntities[i];
            if (candidate == null || !candidate.IsAlive || candidate.EntityTeam == team) continue;
            if (!canHitFlying && candidate.IsFlying) continue;

            float edgeDist = Mathf.Max(0f, Vector2.Distance(transform.position, candidate.transform.position) - candidate.BodyRadius);

            if (candidate is Tower)
            {
                if (edgeDist < bestTowerDist)
                {
                    bestTowerDist = edgeDist;
                    closestTower = candidate;
                }
            }
            else if (!targetBuildingsOnly && edgeDist <= aggroRange && edgeDist < bestUnitDist)
            {
                bestUnitDist = edgeDist;
                closestUnit = candidate;
            }
        }

        return closestUnit != null ? closestUnit : closestTower;
    }

    private Vector3 GetMovePointWithBridges(Vector3 targetPos)
    {
        if (isFlying || leftBridge == null || rightBridge == null)
            return targetPos;

        float riverY = (leftBridge.position.y + rightBridge.position.y) * 0.5f;
        Vector3 pos = transform.position;

        bool needCrossUp = pos.y < riverY + 0.2f && targetPos.y > riverY + 0.2f;
        bool needCrossDown = pos.y > riverY - 0.2f && targetPos.y < riverY - 0.2f;

        if (!needCrossUp && !needCrossDown)
            return targetPos;

        float scoreLeft = Mathf.Abs(pos.x - leftBridge.position.x) + 0.25f * Mathf.Abs(targetPos.x - leftBridge.position.x);
        float scoreRight = Mathf.Abs(pos.x - rightBridge.position.x) + 0.25f * Mathf.Abs(targetPos.x - rightBridge.position.x);
        Transform bridge = scoreLeft <= scoreRight ? leftBridge : rightBridge;

        float bx = bridge.position.x;
        if (Mathf.Abs(pos.x - bx) > 0.2f)
        {
            float bankY = needCrossUp ? riverY - 0.45f : riverY + 0.45f;
            return new Vector3(bx, bankY, 0f);
        }

        float exitY = needCrossUp ? riverY + 0.35f : riverY - 0.35f;
        return new Vector3(bx, exitY, 0f);
    }

    private Vector3 CalculateSeparation()
    {
        Vector3 push = Vector3.zero;

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            DamageableEntity other = ActiveEntities[i];
            if (other == null || other == this || !(other is Unit)) continue;
            if (other.IsFlying != isFlying) continue;

            Vector3 diff = transform.position - other.transform.position;
            float dist = diff.magnitude;
            if (dist > 0.001f && dist < separationRadius)
            {
                push += diff.normalized * ((separationRadius - dist) / separationRadius);
            }
        }

        return push * separationStrength;
    }

    protected override void OnDied()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(deathSound, deathVolume);
        StartDeathFade();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (!targetBuildingsOnly)
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, aggroRange);
        }
    }
}