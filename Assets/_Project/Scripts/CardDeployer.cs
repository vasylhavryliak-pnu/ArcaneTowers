using UnityEngine;
using UnityEngine.EventSystems;

public class CardDeployer : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    [SerializeField] private MatchManager matchManager;
    [SerializeField] private Transform unitsParent;
    [SerializeField] private Transform leftBridge;
    [SerializeField] private Transform rightBridge;

    [Header("Player Deploy Area (World Coords)")]
    [SerializeField] private float minX = -2.1f;
    [SerializeField] private float maxX = 2.1f;
    [SerializeField] private float minY = -2.8f;
    [SerializeField] private float maxY = 0.6f;

    [Header("Spell Cast Area (Full Arena)")]
    [SerializeField] private float spellMinX = -2.1f;
    [SerializeField] private float spellMaxX = 2.1f;
    [SerializeField] private float spellMinY = -2.8f;
    [SerializeField] private float spellMaxY = 3.2f;

    [Header("Spell Launch Origins (Optional)")]
    [SerializeField] private Transform playerFortress;
    [SerializeField] private Vector3 spellLaunchOffset = new Vector3(0f, 0.7f, 0f);

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip cardDeploySound;
    [SerializeField, Range(0f, 1f)] private float cardDeployVolume = 0.7f;
    [SerializeField] private float cardDeployMaxDuration = 0.45f;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (matchManager == null || matchManager.IsMatchOver) return;

        CardData selected = matchManager.GetSelectedCard();
        if (selected == null) return;

        bool isSpell = selected.cardType != CardType.Unit;

        if (selected.prefab == null)
        {
            Debug.LogWarning($"CardDeployer: Card '{selected.displayName}' has no prefab assigned.");
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPos = cam.ScreenToWorldPoint(eventData.position);
        worldPos.z = 0f;

        if (isSpell)
        {
            if (worldPos.x < spellMinX || worldPos.x > spellMaxX || worldPos.y < spellMinY || worldPos.y > spellMaxY)
            {
                Debug.Log("You can only cast spells inside the arena.");
                return;
            }
        }
        else
        {
            if (worldPos.x < minX || worldPos.x > maxX || worldPos.y < minY || worldPos.y > maxY)
            {
                Debug.Log("You can only deploy units on your side of the arena.");
                return;
            }
        }

        if (!matchManager.TryPlaySelectedCard()) return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(cardDeploySound, cardDeployVolume, cardDeployMaxDuration);

        GameObject prefabToSpawn = selected.prefab;
        if (isSpell)
        {
            CastSpell(prefabToSpawn, worldPos, Team.Player);
        }
        else
        {
            GameObject spawned = Instantiate(prefabToSpawn, worldPos, Quaternion.identity, unitsParent);
            Unit unit = spawned.GetComponent<Unit>();
            if (unit != null)
                unit.Initialize(Team.Player, leftBridge, rightBridge);
        }
    }

    private void CastSpell(GameObject spellPrefab, Vector3 targetPos, Team team)
    {
        SpellEffect spellComponent = spellPrefab.GetComponent<SpellEffect>();
        GameObject flyingPrefab = spellComponent != null ? spellComponent.IncomingProjectilePrefab : null;

        if (flyingPrefab != null && playerFortress != null)
        {
            Vector3 startPos = playerFortress.position + spellLaunchOffset;
            startPos.z = 0f;

            GameObject projObj = Instantiate(flyingPrefab, startPos, Quaternion.identity);
            Projectile proj = projObj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.LaunchToPoint(targetPos, () => SpawnSpellEffect(spellPrefab, targetPos, team));
                return;
            }
            Destroy(projObj);
        }

        SpawnSpellEffect(spellPrefab, targetPos, team);
    }

    private void SpawnSpellEffect(GameObject spellPrefab, Vector3 pos, Team team)
    {
        GameObject spawned = Instantiate(spellPrefab, pos, Quaternion.identity, unitsParent);
        SpellEffect spell = spawned.GetComponent<SpellEffect>();
        if (spell != null)
            spell.Initialize(team);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 unitCenter = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        Vector3 unitSize = new Vector3(Mathf.Abs(maxX - minX), Mathf.Abs(maxY - minY), 0f);
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.2f);
        Gizmos.DrawCube(unitCenter, unitSize);
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        Gizmos.DrawWireCube(unitCenter, unitSize);

        Vector3 spellCenter = new Vector3((spellMinX + spellMaxX) * 0.5f, (spellMinY + spellMaxY) * 0.5f, 0f);
        Vector3 spellSize = new Vector3(Mathf.Abs(spellMaxX - spellMinX), Mathf.Abs(spellMaxY - spellMinY), 0f);
        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.85f);
        Gizmos.DrawWireCube(spellCenter, spellSize);
    }
}