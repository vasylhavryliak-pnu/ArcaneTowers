using System.Collections.Generic;
using UnityEngine;

public enum SpellKind
{
    DamageBurst,
    HealOverTime
}

public class SpellEffect : MonoBehaviour
{
    [Header("Spell Settings")]
    [SerializeField] private SpellKind spellKind = SpellKind.DamageBurst;
    [SerializeField] private float radius = 1.4f;
    [SerializeField] private float value = 220f;
    [SerializeField] private float towerDamageMultiplier = 0.5f;
    [SerializeField] private bool affectTowers = true;

    [Header("Timing")]
    [SerializeField] private float impactDelay = 0.15f;
    [SerializeField] private float duration = 0.65f;
    [SerializeField] private float tickInterval = 0.5f;

    [Header("Visual")]
    [SerializeField] private bool autoFitSpriteToRadius = true;
    [SerializeField] private bool fadeOut = true;
    [SerializeField] private bool pulseOnTick = true;

    [Header("Team Tint")]
    [SerializeField] private bool applyTeamColor = true;
    [SerializeField] private Color playerTint = new Color(0.25f, 0.65f, 1f, 0.65f);
    [SerializeField] private Color enemyTint = new Color(1f, 0.28f, 0.28f, 0.65f);

    [Header("Launch Projectile (Optional)")]
    [SerializeField] private GameObject incomingProjectilePrefab;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip castOrImpactSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.9f;
    [SerializeField] private float soundMaxDuration = 0f;
    [SerializeField] private bool playSoundOnEveryTick = false;

    public GameObject IncomingProjectilePrefab => incomingProjectilePrefab;

    private Team casterTeam = Team.Player;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private Vector3 targetScale = Vector3.one;

    private float elapsed;
    private float nextTickTime;
    private bool burstApplied;
    private bool initialized;
    private bool startSoundPlayed;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            baseColor = spriteRenderer.color;
    }

    public void Initialize(Team team)
    {
        casterTeam = team;
        initialized = true;
        elapsed = 0f;
        nextTickTime = 0f;
        burstApplied = false;
        startSoundPlayed = false;
        if (spriteRenderer != null && applyTeamColor)
        {
            baseColor = team == Team.Player ? playerTint : enemyTint;
            spriteRenderer.color = baseColor;
        }

        ApplyVisualScale();
        if (spellKind == SpellKind.HealOverTime)
        {
            Color healColor = team == Team.Player
                ? new Color(0.35f, 1f, 0.45f, 1f)
                : new Color(1f, 0.72f, 0.25f, 1f);
            SimpleVfx.PlayHealAura(transform.position, radius, duration, healColor, spriteRenderer);
        }
    }

    private void Start()
    {
        if (!initialized)
            Initialize(casterTeam);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        if (spellKind == SpellKind.DamageBurst)
        {
            if (!burstApplied && elapsed >= impactDelay)
            {
                burstApplied = true;
                ApplyDamageBurst();
            }
        }
        else if (elapsed <= duration && elapsed >= nextTickTime)
        {
            ApplyHealTick();
            nextTickTime += Mathf.Max(0.1f, tickInterval);
        }

        UpdateVisual();

        if (elapsed >= duration)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyDamageBurst()
    {
        if (MatchManager.Instance != null && MatchManager.Instance.IsMatchOver) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(castOrImpactSound, soundVolume, soundMaxDuration);

        SimpleVfx.PlayFireballExplosion(transform.position, radius, spriteRenderer);

        var snapshot = new List<DamageableEntity>(DamageableEntity.ActiveEntities);
        for (int i = 0; i < snapshot.Count; i++)
        {
            DamageableEntity entity = snapshot[i];
            if (entity == null || !entity.IsAlive || entity.EntityTeam == casterTeam) continue;
            if (!affectTowers && entity is Tower) continue;

            float dist = Vector2.Distance(transform.position, entity.transform.position) - entity.BodyRadius;
            if (dist <= radius)
            {
                float dmg = entity is Tower ? value * towerDamageMultiplier : value;
                entity.TakeDamage(dmg);
            }
        }
    }

    private void ApplyHealTick()
    {
        if (MatchManager.Instance != null && MatchManager.Instance.IsMatchOver) return;
        if (playSoundOnEveryTick || !startSoundPlayed)
        {
            startSoundPlayed = true;
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySfx(castOrImpactSound, soundVolume, soundMaxDuration);
        }

        var snapshot = new List<DamageableEntity>(DamageableEntity.ActiveEntities);
        for (int i = 0; i < snapshot.Count; i++)
        {
            DamageableEntity entity = snapshot[i];
            if (entity == null || !entity.IsAlive || entity.EntityTeam != casterTeam) continue;
            if (!affectTowers && entity is Tower) continue;

            float dist = Vector2.Distance(transform.position, entity.transform.position) - entity.BodyRadius;
            if (dist <= radius)
            {
                entity.Heal(value);
            }
        }
    }

    private void ApplyVisualScale()
    {
        if (autoFitSpriteToRadius && spriteRenderer != null && spriteRenderer.sprite != null)
        {
            float spriteWidth = spriteRenderer.sprite.bounds.size.x;
            float parentScaleX = transform.parent != null ? Mathf.Abs(transform.parent.lossyScale.x) : 1f;
            float parentScaleY = transform.parent != null ? Mathf.Abs(transform.parent.lossyScale.y) : 1f;

            if (spriteWidth > 0.0001f && parentScaleX > 0.0001f && parentScaleY > 0.0001f)
            {
                float localX = (radius * 2f) / (spriteWidth * parentScaleX);
                float localY = (radius * 2f) / (spriteWidth * parentScaleY);
                targetScale = new Vector3(localX, localY, 1f);
                transform.localScale = targetScale;
                return;
            }
        }

        targetScale = transform.localScale;
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null || duration <= 0f) return;

        float progress = Mathf.Clamp01(elapsed / duration);

        if (spellKind == SpellKind.DamageBurst)
        {
            float scaleMult = progress < 0.25f
                ? Mathf.Lerp(0.45f, 1.05f, progress / 0.25f)
                : Mathf.Lerp(1.05f, 1.0f, (progress - 0.25f) / 0.75f);
            transform.localScale = targetScale * scaleMult;

            if (fadeOut)
            {
                float alpha = progress > 0.45f
                    ? Mathf.Lerp(baseColor.a, 0f, (progress - 0.45f) / 0.55f)
                    : baseColor.a;
                spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }
        }
        else
        {
            if (pulseOnTick)
            {
                float wave = 0.96f + 0.06f * Mathf.Sin(elapsed * 8f);
                transform.localScale = targetScale * wave;
            }

            if (fadeOut)
            {
                float alpha = progress > 0.75f
                    ? Mathf.Lerp(baseColor.a, 0f, (progress - 0.75f) / 0.25f)
                    : baseColor.a;
                spriteRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = spellKind == SpellKind.DamageBurst
            ? new Color(1f, 0.4f, 0.1f, 0.85f)
            : new Color(0.25f, 1f, 0.45f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}