using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MatchEndPanel : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Button playAgainButton;

    [Header("Styling")]
    [SerializeField] private string victoryTitle = "VICTORY!";
    [SerializeField] private string defeatTitle = "DEFEAT";
    [SerializeField] private string drawTitle = "DRAW";
    [SerializeField] private Color victoryColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private Color defeatColor = new Color(1f, 0.35f, 0.35f, 1f);
    [SerializeField] private Color drawColor = new Color(0.85f, 0.9f, 1f, 1f);

    [Header("Timing")]
    [SerializeField] private float showDelay = 0.7f;

    private bool matchEndDetected;
    private bool panelShown;
    private float delayTimer;

    private int cachedOutcome;
    private int cachedPlayerScore;
    private int cachedEnemyScore;
    private int cachedPlayerHp;
    private int cachedEnemyHp;
    private bool cachedDecidedByHp;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (panelRoot != null)
        {
            if (panelRoot == gameObject)
                Debug.LogError("MatchEndPanel use at GameManager!");
            else
                panelRoot.SetActive(false);
        }

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(RestartMatch);
    }

    private void OnDestroy()
    {
        if (playAgainButton != null)
            playAgainButton.onClick.RemoveListener(RestartMatch);
    }

    private void Update()
    {
        if (panelShown) return;

        MatchManager mm = MatchManager.Instance;
        if (mm == null || !mm.IsMatchOver) return;

        if (!matchEndDetected)
        {
            matchEndDetected = true;
            delayTimer = Mathf.Max(0f, showDelay);

            cachedPlayerScore = mm.PlayerScore;
            cachedEnemyScore = mm.EnemyScore;
            cachedOutcome = ResolveMatchOutcome(
                cachedPlayerScore,
                cachedEnemyScore,
                out cachedPlayerHp,
                out cachedEnemyHp,
                out cachedDecidedByHp);
        }

        delayTimer -= Time.deltaTime;
        if (delayTimer <= 0f)
        {
            ShowPanel();
        }
    }

    private void ShowPanel()
    {
        panelShown = true;

        if (titleText != null)
        {
            if (cachedOutcome > 0)
            {
                titleText.text = victoryTitle;
                titleText.color = victoryColor;
            }
            else if (cachedOutcome < 0)
            {
                titleText.text = defeatTitle;
                titleText.color = defeatColor;
            }
            else
            {
                titleText.text = drawTitle;
                titleText.color = drawColor;
            }
        }

        if (scoreText != null)
        {
            scoreText.text = cachedDecidedByHp
                ? $"{cachedPlayerScore} : {cachedEnemyScore}\nHP: {cachedPlayerHp} : {cachedEnemyHp}"
                : $"{cachedPlayerScore} : {cachedEnemyScore}";
        }

        if (panelRoot != null && panelRoot != gameObject)
            panelRoot.SetActive(true);
    }

    public static int GetTotalStructureHp(Team team)
    {
        float total = 0f;
        var entities = DamageableEntity.ActiveEntities;

        for (int i = 0; i < entities.Count; i++)
        {
            DamageableEntity entity = entities[i];
            if (entity == null || !entity.IsAlive || !(entity is Tower)) continue;
            if (entity.EntityTeam != team) continue;

            total += Mathf.Max(0f, entity.CurrentHealth);
        }

        int rounded = Mathf.RoundToInt(total);
        if (total > 0f && rounded == 0) return 1;
        return rounded;
    }

    public static int ResolveMatchOutcome(
        int playerScore,
        int enemyScore,
        out int playerTotalHp,
        out int enemyTotalHp,
        out bool decidedByHp)
    {
        playerTotalHp = GetTotalStructureHp(Team.Player);
        enemyTotalHp = GetTotalStructureHp(Team.Enemy);
        decidedByHp = false;

        if (playerScore > enemyScore) return 1;
        if (enemyScore > playerScore) return -1;

        decidedByHp = true;
        if (playerTotalHp > enemyTotalHp) return 1;
        if (enemyTotalHp > playerTotalHp) return -1;
        return 0;
    }

    public void RestartMatch()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}