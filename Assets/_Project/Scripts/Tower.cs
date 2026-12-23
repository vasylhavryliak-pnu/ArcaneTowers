using UnityEngine;

public class Tower : DamageableEntity
{
    [Header("Tower Settings")]
    [SerializeField] private bool isMainFortress;
    [SerializeField] private float attackRange = 2.6f;
    [SerializeField] private float attackDamage = 45f;
    [SerializeField] private float attackCooldown = 0.9f;

    [Header("Destroyed Visual")]
    [SerializeField] private Sprite rubbleSprite;
    [SerializeField] private bool overrideRubbleScale;
    [SerializeField] private Vector3 rubbleScale = Vector3.one;

    [Header("Projectile (Optional)")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Vector3 projectileSpawnOffset = new Vector3(0f, 0.35f, 0f);

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip attackSound;
    [SerializeField, Range(0f, 1f)] private float attackVolume = 0.65f;
    [SerializeField] private float attackMaxDuration = 0f;
    [SerializeField] private AudioClip destroySound;
    [SerializeField, Range(0f, 1f)] private float destroyVolume = 0.9f;

    public bool IsActivated => !isMainFortress || isActivated;

    private bool isActivated;
    private float cooldownTimer;

    protected override void Start()
    {
        base.Start();
        isActivated = !isMainFortress;
    }

    public override void TakeDamage(float amount)
    {
        base.TakeDamage(amount);

        if (isMainFortress && IsAlive && !isActivated && CurrentHealth < maxHealth)
        {
            ActivateFortress();
        }
    }

    protected override void Update()
    {
        base.Update();

        if (!IsAlive || (matchManager != null && matchManager.IsMatchOver))
            return;

        if (isMainFortress && !isActivated)
        {
            bool guardTowerLost = matchManager != null &&
                (team == Team.Player ? matchManager.EnemyScore > 0 : matchManager.PlayerScore > 0);

            if (guardTowerLost)
                ActivateFortress();
            else
                return;
        }

        cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);

        DamageableEntity target = FindTargetInRange();
        if (target != null && cooldownTimer <= 0f)
        {
            FireAt(target);
            cooldownTimer = attackCooldown;
        }
    }

    private void ActivateFortress()
    {
        isActivated = true;
        PlayPulseAnim(0.38f, 0.16f, 0.16f, 0.12f, false);
    }

    private void FireAt(DamageableEntity target)
    {
        PlayAttackAnim(target.transform.position, false);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(attackSound, attackVolume, attackMaxDuration);

        if (projectilePrefab != null)
        {
            Vector3 spawnPos = transform.position + projectileSpawnOffset;
            spawnPos.z = 0f;
            GameObject obj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            Projectile proj = obj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Launch(target, attackDamage);
                return;
            }
            Destroy(obj);
        }

        target.TakeDamage(attackDamage);
    }

    private DamageableEntity FindTargetInRange()
    {
        DamageableEntity closest = null;
        float bestDist = float.MaxValue;

        for (int i = 0; i < ActiveEntities.Count; i++)
        {
            DamageableEntity candidate = ActiveEntities[i];
            if (candidate == null || !candidate.IsAlive || candidate.EntityTeam == team) continue;
            if (!(candidate is Unit)) continue;

            float edgeDist = Mathf.Max(0f, Vector2.Distance(transform.position, candidate.transform.position) - candidate.BodyRadius);
            if (edgeDist <= attackRange && edgeDist < bestDist)
            {
                bestDist = edgeDist;
                closest = candidate;
            }
        }

        return closest;
    }

    protected override void OnDied()
    {
        if (spriteRenderer != null && rubbleSprite != null)
        {
            spriteRenderer.sprite = rubbleSprite;
            if (overrideRubbleScale)
            {
                transform.localScale = rubbleScale;
            }
        }

        PlayPulseAnim(0.28f, 0.18f, -0.22f, 0f, true);
        SimpleVfx.PlayTowerDestroy(transform.position, team, isMainFortress ? 1.35f : 1f, spriteRenderer);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(destroySound, destroyVolume);

        if (matchManager != null)
        {
            bool scoredByPlayer = (team == Team.Enemy);
            int points = isMainFortress ? 3 : 1;
            matchManager.AddScore(scoredByPlayer, points);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}