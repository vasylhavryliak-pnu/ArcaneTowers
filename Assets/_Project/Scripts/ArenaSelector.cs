using System;
using UnityEngine;

[Serializable]
public struct ArenaOption
{
    public string displayName;
    public Sprite arenaSprite;
    public Sprite outerBackdropSprite;
}

public class ArenaSelector : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private SpriteRenderer arenaBgRenderer;
    [SerializeField] private SpriteRenderer outerBackdropRenderer;
    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private EnemyAI enemyAI;

    [Header("Arenas (4)")]
    [SerializeField] private ArenaOption[] arenas = new ArenaOption[4];
    [SerializeField] private bool autoFitSprites = true;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip selectSound;
    [SerializeField, Range(0f, 1f)] private float selectVolume = 0.8f;

    private Vector3 baseArenaScale = Vector3.one;
    private Vector2 baseArenaLocalSize;
    private bool arenaBaselineSaved;

    private Vector3 baseOuterScale = Vector3.one;
    private Vector2 baseOuterLocalSize;
    private bool outerBaselineSaved;

    private bool arenaChosen;

    private void Awake()
    {
        SaveBaseline(arenaBgRenderer, ref baseArenaScale, ref baseArenaLocalSize, ref arenaBaselineSaved);
        SaveBaseline(outerBackdropRenderer, ref baseOuterScale, ref baseOuterLocalSize, ref outerBaselineSaved);

        if (selectionPanel != null)
            selectionPanel.SetActive(true);

        if (enemyAI != null)
            enemyAI.enabled = false;

        arenaChosen = false;
        Time.timeScale = 0f;
    }

    private void OnDestroy()
    {
        if (!arenaChosen)
            Time.timeScale = 1f;
    }

    public void SelectArena(int index)
    {
        if (arenas == null || index < 0 || index >= arenas.Length)
        {
            Debug.LogWarning($"ArenaSelector: Wrong index {index}.");
            return;
        }

        ArenaOption chosen = arenas[index];

        if (chosen.arenaSprite != null)
            ApplySprite(arenaBgRenderer, chosen.arenaSprite, baseArenaScale, baseArenaLocalSize, arenaBaselineSaved);

        if (outerBackdropRenderer != null && chosen.outerBackdropSprite != null)
            ApplySprite(outerBackdropRenderer, chosen.outerBackdropSprite, baseOuterScale, baseOuterLocalSize, outerBaselineSaved);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfx(selectSound, selectVolume);
            AudioManager.Instance.StartBattleMusic();
        }

        if (selectionPanel != null)
            selectionPanel.SetActive(false);

        arenaChosen = true;
        Time.timeScale = 1f;

        if (enemyAI != null)
            enemyAI.enabled = true;
    }

    private void SaveBaseline(SpriteRenderer renderer, ref Vector3 baseScale, ref Vector2 baseLocalSize, ref bool saved)
    {
        if (renderer == null || renderer.sprite == null) return;

        baseScale = renderer.transform.localScale;
        Vector2 spriteSize = renderer.sprite.bounds.size;
        baseLocalSize = new Vector2(
            spriteSize.x * Mathf.Abs(baseScale.x),
            spriteSize.y * Mathf.Abs(baseScale.y));
        saved = true;
    }

    private void ApplySprite(SpriteRenderer renderer, Sprite newSprite, Vector3 baseScale, Vector2 baseLocalSize, bool saved)
    {
        if (renderer == null || newSprite == null) return;

        renderer.sprite = newSprite;

        if (!autoFitSprites || !saved) return;

        Vector2 newSize = newSprite.bounds.size;
        float scaleX = newSize.x > 0.0001f
            ? (baseLocalSize.x / newSize.x) * (baseScale.x < 0f ? -1f : 1f)
            : baseScale.x;
        float scaleY = newSize.y > 0.0001f
            ? (baseLocalSize.y / newSize.y) * (baseScale.y < 0f ? -1f : 1f)
            : baseScale.y;

        renderer.transform.localScale = new Vector3(scaleX, scaleY, baseScale.z);
    }
}