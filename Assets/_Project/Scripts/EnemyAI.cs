using System.Collections.Generic;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    private enum EnemyCard
    {
        Warrior,
        Archer,
        Golem,
        Drone,
        Fireball,
        Heal
    }

    private struct AIAction
    {
        public EnemyCard Card;
        public GameObject Prefab;
        public Transform SpawnPoint;
        public Vector3 TargetPosition;
        public int Cost;
        public float Score;
        public bool IsSpell;
        public bool LaunchFromFortress;
        public bool IsAttack;
    }

    [Header("References")]
    [SerializeField] private Transform unitsParent;
    [SerializeField] private Transform leftBridge;
    [SerializeField] private Transform rightBridge;
    [SerializeField] private Transform leftSpawn;
    [SerializeField] private Transform rightSpawn;
    [SerializeField] private Transform enemyFortress;

    [Header("Unit Prefabs")]
    [SerializeField] private GameObject warriorPrefab;
    [SerializeField] private GameObject archerPrefab;
    [SerializeField] private GameObject golemPrefab;
    [SerializeField] private GameObject dronePrefab;

    [Header("Spell Prefabs")]
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private GameObject healPrefab;
    [SerializeField] private Vector3 enemySpellLaunchOffset = new Vector3(0f, 0.7f, 0f);

    [Header("Card Costs (match CardData)")]
    [SerializeField] private int warriorCost = 3;
    [SerializeField] private int archerCost = 3;
    [SerializeField] private int golemCost = 5;
    [SerializeField] private int droneCost = 4;
    [SerializeField] private int fireballCost = 4;
    [SerializeField] private int healCost = 3;

    [Header("Card Cycle")]
    [SerializeField, Range(0, 3)] private int cardsBeforeReuse = 2;

    [Header("Mana & Tempo")]
    [SerializeField] private float startingMana = 5f;
    [SerializeField] private float maxMana = 10f;
    [SerializeField] private float manaRegenPerSecond = 0.5f;
    [SerializeField] private float doubleManaStartTime = 180f;
    [SerializeField] private float firstActionDelay = 2.5f;
    [SerializeField] private float decisionInterval = 1.2f;
    [SerializeField] private float spellCooldown = 8f;

    [Header("Spell Rules")]
    [SerializeField] private float fireballClusterRadius = 1.3f;
    [SerializeField] private int fireballMinTargets = 2;
    [SerializeField] private float healClusterRadius = 1.4f;
    [SerializeField] private int healMinTargets = 2;
    [SerializeField] private float healHpThreshold = 0.7f;

    [Header("Weakest Lane Targeting")]
    [SerializeField] private float laneHpAdvantageThreshold = 50f;

    [Header("Placement")]
    [SerializeField] private float spawnJitterX = 0.25f;

    [Header("Score AI Debug")]
    [SerializeField] private bool logDecisions = false;

    private readonly Queue<EnemyCard> recentCards = new Queue<EnemyCard>();

    private float currentMana;
    private float elapsedMatchTime;
    private float decisionTimer;
    private float spellCooldownTimer;
    private float nextPushManaThreshold = 6f;

    private void Start()
    {
        recentCards.Clear();
        currentMana = Mathf.Clamp(startingMana, 0f, maxMana);
        decisionTimer = firstActionDelay;
        nextPushManaThreshold = Random.Range(5f, 8f);
    }

    private void Update()
    {
        MatchManager mm = MatchManager.Instance;
        if (mm == null || mm.IsMatchOver) return;

        float dt = Time.deltaTime;
        elapsedMatchTime += dt;

        float regen = manaRegenPerSecond * (elapsedMatchTime >= doubleManaStartTime ? 2f : 1f);
        currentMana = Mathf.Min(maxMana, currentMana + regen * dt);

        spellCooldownTimer = Mathf.Max(0f, spellCooldownTimer - dt);
        decisionTimer -= dt;

        if (decisionTimer <= 0f)
        {
            decisionTimer = decisionInterval;
            MakeDecision();
        }
    }

    private void MakeDecision()
    {
        var actions = new List<AIAction>();

        if (spellCooldownTimer <= 0f)
        {
            EvaluateFireball(actions);
            EvaluateHeal(actions);
        }

        float riverY = GetRiverY();
        DamageableEntity threat = FindClosestThreat(riverY);
        if (threat != null)
        {
            EvaluateDefense(actions, threat, riverY);
        }

        if (currentMana >= nextPushManaThreshold || currentMana >= maxMana - 0.5f)
        {
            EvaluateAttack(actions);
        }

        if (actions.Count == 0) return;

        AIAction best = actions[0];
        for (int i = 1; i < actions.Count; i++)
        {
            if (actions[i].Score > best.Score)
                best = actions[i];
        }

        if (logDecisions)
        {
            string kind = best.IsSpell ? "Spell" : (best.IsAttack ? "Attack" : "Defense");
            Debug.Log($"[EnemyAI] Select {best.Card} ({kind}), score={best.Score:F1} from {actions.Count} variants");
        }

        ExecuteAction(best);
    }

    private void EvaluateFireball(List<AIAction> actions)
    {
        if (fireballPrefab == null || currentMana < fireballCost || !CanUseCard(EnemyCard.Fireball)) return;

        if (FindBestCluster(Team.Player, fireballClusterRadius, fireballMinTargets, false, out Vector3 center, out int hitCount))
        {
            actions.Add(new AIAction
            {
                Card = EnemyCard.Fireball,
                Prefab = fireballPrefab,
                TargetPosition = center,
                Cost = fireballCost,
                Score = 60f + hitCount * 15f + Random.Range(0f, 3f),
                IsSpell = true,
                LaunchFromFortress = true,
                IsAttack = false
            });
        }
    }

    private void EvaluateHeal(List<AIAction> actions)
    {
        if (healPrefab == null || currentMana < healCost || !CanUseCard(EnemyCard.Heal)) return;

        if (FindBestCluster(Team.Enemy, healClusterRadius, healMinTargets, true, out Vector3 center, out int woundedCount))
        {
            actions.Add(new AIAction
            {
                Card = EnemyCard.Heal,
                Prefab = healPrefab,
                TargetPosition = center,
                Cost = healCost,
                Score = 50f + woundedCount * 14f + Random.Range(0f, 3f),
                IsSpell = true,
                LaunchFromFortress = false,
                IsAttack = false
            });
        }
    }

    private void EvaluateDefense(List<AIAction> actions, DamageableEntity threat, float riverY)
    {
        Transform defendSpawn = ChooseLaneSpawn(threat.transform.position.x);
        if (defendSpawn == null) return;

        float fortressY = enemyFortress != null ? enemyFortress.position.y : riverY + 5f;
        float progress = Mathf.InverseLerp(riverY - 0.3f, fortressY, threat.transform.position.y);
        float baseScore = 65f + progress * 35f;

        int countBefore = actions.Count;

        if (threat.IsFlying)
        {
            TryAddUnitAction(actions, EnemyCard.Archer, archerPrefab, archerCost, defendSpawn, baseScore + 18f, false);
            TryAddUnitAction(actions, EnemyCard.Drone, dronePrefab, droneCost, defendSpawn, baseScore + 12f, false);

            if (actions.Count == countBefore && currentMana >= maxMana - 0.5f)
            {
                TryAddUnitAction(actions, EnemyCard.Warrior, warriorPrefab, warriorCost, defendSpawn, 25f, false);
                TryAddUnitAction(actions, EnemyCard.Golem, golemPrefab, golemCost, defendSpawn, 25f, false);
            }
        }
        else
        {
            TryAddUnitAction(actions, EnemyCard.Warrior, warriorPrefab, warriorCost, defendSpawn, baseScore + 15f, false);
            TryAddUnitAction(actions, EnemyCard.Archer, archerPrefab, archerCost, defendSpawn, baseScore + 12f, false);
            TryAddUnitAction(actions, EnemyCard.Drone, dronePrefab, droneCost, defendSpawn, baseScore + 10f, false);

            if (actions.Count == countBefore && currentMana >= maxMana - 0.5f)
            {
                TryAddUnitAction(actions, EnemyCard.Golem, golemPrefab, golemCost, defendSpawn, 25f, false);
            }
        }
    }

    private void EvaluateAttack(List<AIAction> actions)
    {
        Transform attackSpawn = ChooseWeakestAttackLane(out float laneBonus);
        if (attackSpawn == null) return;

        float manaPressureBonus = currentMana >= maxMana - 0.5f ? 25f : 0f;
        float baseScore = 35f + laneBonus + manaPressureBonus;

        TryAddUnitAction(actions, EnemyCard.Golem, golemPrefab, golemCost, attackSpawn, baseScore + 16f, true);
        TryAddUnitAction(actions, EnemyCard.Drone, dronePrefab, droneCost, attackSpawn, baseScore + 10f, true);
        TryAddUnitAction(actions, EnemyCard.Archer, archerPrefab, archerCost, attackSpawn, baseScore + 8f, true);
        TryAddUnitAction(actions, EnemyCard.Warrior, warriorPrefab, warriorCost, attackSpawn, baseScore + 8f, true);
    }

    private void TryAddUnitAction(
        List<AIAction> actions,
        EnemyCard card,
        GameObject prefab,
        int cost,
        Transform spawnPoint,
        float baseScore,
        bool isAttack)
    {
        if (prefab == null || currentMana < cost || !CanUseCard(card)) return;

        float jitter = isAttack ? Random.Range(0f, 8f) : Random.Range(0f, 6f);
        actions.Add(new AIAction
        {
            Card = card,
            Prefab = prefab,
            SpawnPoint = spawnPoint,
            TargetPosition = Vector3.zero,
            Cost = cost,
            Score = baseScore + jitter,
            IsSpell = false,
            LaunchFromFortress = false,
            IsAttack = isAttack
        });
    }

    private void ExecuteAction(AIAction action)
    {
        if (action.IsSpell)
        {
            currentMana = Mathf.Max(0f, currentMana - action.Cost);
            spellCooldownTimer = spellCooldown;
            RegisterCardUsed(action.Card);
            CastEnemySpell(action.Prefab, action.TargetPosition, action.LaunchFromFortress);
            return;
        }

        SpawnUnit(action.Card, action.Prefab, action.Cost, action.SpawnPoint);
        if (action.IsAttack)
            nextPushManaThreshold = Random.Range(5f, 9f);
    }

    private void CastEnemySpell(GameObject spellPrefab, Vector3 targetPos, bool launchFromFortress)
    {
        if (launchFromFortress && enemyFortress != null)
        {
            SpellEffect spellComp = spellPrefab.GetComponent<SpellEffect>();
            GameObject flyingPrefab = spellComp != null ? spellComp.IncomingProjectilePrefab : null;

            if (flyingPrefab != null)
            {
                Vector3 startPos = enemyFortress.position + enemySpellLaunchOffset;
                startPos.z = 0f;

                GameObject projObj = Instantiate(flyingPrefab, startPos, Quaternion.identity);
                Projectile proj = projObj.GetComponent<Projectile>();
                if (proj != null)
                {
                    proj.LaunchToPoint(targetPos, () => SpawnEnemySpellEffect(spellPrefab, targetPos));
                    return;
                }
                Destroy(projObj);
            }
        }

        SpawnEnemySpellEffect(spellPrefab, targetPos);
    }

    private void SpawnEnemySpellEffect(GameObject spellPrefab, Vector3 pos)
    {
        if (MatchManager.Instance != null && MatchManager.Instance.IsMatchOver) return;

        GameObject spawned = Instantiate(spellPrefab, pos, Quaternion.identity, unitsParent);
        SpellEffect spell = spawned.GetComponent<SpellEffect>();
        if (spell != null)
            spell.Initialize(Team.Enemy);
    }

    private bool CanUseCard(EnemyCard card)
    {
        return cardsBeforeReuse <= 0 || !recentCards.Contains(card);
    }

    private void RegisterCardUsed(EnemyCard card)
    {
        if (cardsBeforeReuse <= 0) return;

        recentCards.Enqueue(card);
        while (recentCards.Count > cardsBeforeReuse)
            recentCards.Dequeue();
    }

    private void SpawnUnit(EnemyCard card, GameObject prefab, int cost, Transform spawnPoint)
    {
        currentMana = Mathf.Max(0f, currentMana - cost);
        RegisterCardUsed(card);

        Vector3 pos = spawnPoint.position;
        pos.x += Random.Range(-spawnJitterX, spawnJitterX);
        pos.z = 0f;

        GameObject obj = Instantiate(prefab, pos, Quaternion.identity, unitsParent);
        Unit unit = obj.GetComponent<Unit>();
        if (unit != null)
            unit.Initialize(Team.Enemy, leftBridge, rightBridge);
    }

    private float GetRiverY()
    {
        if (leftBridge != null && rightBridge != null)
            return (leftBridge.position.y + rightBridge.position.y) * 0.5f;
        return 0f;
    }

    private float GetMidX()
    {
        if (leftBridge != null && rightBridge != null)
            return (leftBridge.position.x + rightBridge.position.x) * 0.5f;
        if (leftSpawn != null && rightSpawn != null)
            return (leftSpawn.position.x + rightSpawn.position.x) * 0.5f;
        return 0f;
    }

    private Transform ChooseLaneSpawn(float threatX)
    {
        if (leftSpawn == null) return rightSpawn;
        if (rightSpawn == null) return leftSpawn;

        return threatX <= GetMidX() ? leftSpawn : rightSpawn;
    }

    private Transform ChooseWeakestAttackLane(out float laneBonus)
    {
        laneBonus = 0f;
        if (leftSpawn == null) return rightSpawn;
        if (rightSpawn == null) return leftSpawn;

        FindPlayerSideTowers(out DamageableEntity leftTower, out DamageableEntity rightTower);

        if (leftTower == null && rightTower == null)
            return Random.value < 0.5f ? leftSpawn : rightSpawn;

        float leftHp = leftTower != null ? leftTower.CurrentHealth : 0f;
        float rightHp = rightTower != null ? rightTower.CurrentHealth : 0f;
        if (Mathf.Abs(leftHp - rightHp) <= laneHpAdvantageThreshold)
            return Random.value < 0.5f ? leftSpawn : rightSpawn;

        bool attackLeft = leftHp < rightHp;
        float weakerHp = Mathf.Min(leftHp, rightHp);
        laneBonus = weakerHp <= 0f ? 15f : 10f;

        return attackLeft ? leftSpawn : rightSpawn;
    }

    private void FindPlayerSideTowers(out DamageableEntity leftTower, out DamageableEntity rightTower)
    {
        leftTower = null;
        rightTower = null;

        float midX = GetMidX();
        var entities = DamageableEntity.ActiveEntities;

        for (int i = 0; i < entities.Count; i++)
        {
            DamageableEntity e = entities[i];
            if (e == null || !e.IsAlive || !(e is Tower)) continue;
            if (e.EntityTeam != Team.Player) continue;

            float x = e.transform.position.x;
            if (x < midX - 0.3f)
            {
                if (leftTower == null || x < leftTower.transform.position.x)
                    leftTower = e;
            }
            else if (x > midX + 0.3f)
            {
                if (rightTower == null || x > rightTower.transform.position.x)
                    rightTower = e;
            }
        }
    }

    private DamageableEntity FindClosestThreat(float riverY)
    {
        DamageableEntity best = null;
        float bestY = float.MinValue;

        var entities = DamageableEntity.ActiveEntities;
        for (int i = 0; i < entities.Count; i++)
        {
            DamageableEntity entity = entities[i];
            if (entity == null || !entity.IsAlive || entity.EntityTeam != Team.Player) continue;
            if (!(entity is Unit)) continue;

            float y = entity.transform.position.y;
            if (y >= riverY - 0.3f && y > bestY)
            {
                bestY = y;
                best = entity;
            }
        }

        return best;
    }

    private bool FindBestCluster(
        Team targetTeam,
        float radius,
        int minCount,
        bool woundedOnly,
        out Vector3 center,
        out int bestCount)
    {
        center = Vector3.zero;
        bestCount = 0;
        Vector3 bestCenter = Vector3.zero;
        var entities = DamageableEntity.ActiveEntities;

        for (int i = 0; i < entities.Count; i++)
        {
            DamageableEntity anchor = entities[i];
            if (!IsClusterCandidate(anchor, targetTeam, woundedOnly)) continue;

            int count = 0;
            Vector3 sum = Vector3.zero;

            for (int j = 0; j < entities.Count; j++)
            {
                DamageableEntity other = entities[j];
                if (!IsClusterCandidate(other, targetTeam, woundedOnly)) continue;

                if (Vector2.Distance(anchor.transform.position, other.transform.position) <= radius)
                {
                    count++;
                    sum += other.transform.position;
                }
            }

            if (count >= minCount && count > bestCount)
            {
                bestCount = count;
                bestCenter = sum / count;
            }
        }

        if (bestCount >= minCount)
        {
            bestCenter.z = 0f;
            center = bestCenter;
            return true;
        }

        return false;
    }

    private bool IsClusterCandidate(DamageableEntity entity, Team targetTeam, bool woundedOnly)
    {
        if (entity == null || !entity.IsAlive || !(entity is Unit)) return false;
        if (entity.EntityTeam != targetTeam) return false;
        if (woundedOnly && entity.MaxHealth > 0f && entity.CurrentHealth >= entity.MaxHealth * healHpThreshold)
            return false;

        return true;
    }
}