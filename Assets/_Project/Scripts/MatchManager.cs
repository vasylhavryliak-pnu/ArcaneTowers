using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }
    public int PlayerScore => playerScore;
    public int EnemyScore => enemyScore;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    [Header("Match Settings")]
    [SerializeField] private float matchDuration = 240f;
    [SerializeField] private float doubleManaThreshold = 60f;

    [Header("Mana Settings")]
    [SerializeField] private float maxMana = 10f;
    [SerializeField] private float startingMana = 5f;
    [SerializeField] private float manaPerSecond = 0.5f;

    [Header("UI References")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private ManaBarUI manaBarUI;
    [SerializeField] private CardSlotUI[] handSlots;
    [SerializeField] private CardSlotUI nextCardSlot;

    [Header("Deck (6 Cards)")]
    [SerializeField] private List<CardData> deck = new List<CardData>();

    [Header("Stage 4 Test Mode")]
    [SerializeField] private bool testPlayOnSecondClick = true;

    public float CurrentMana { get; private set; }
    public float RemainingTime { get; private set; }
    public bool IsDoubleMana => RemainingTime <= doubleManaThreshold;
    public int ManaMultiplier => IsDoubleMana ? 2 : 1;
    public bool IsMatchOver { get; private set; }

    private int playerScore;
    private int enemyScore;
    private int selectedSlotIndex = -1;
    private int lastShownSecond = -1;
    private int lastShownMultiplier = -1;

    private CardData[] handCards;
    private CardData nextCard;
    private readonly Queue<CardData> drawQueue = new Queue<CardData>();

    private void Start()
    {
        RemainingTime = matchDuration;
        CurrentMana = Mathf.Clamp(startingMana, 0f, maxMana);
        playerScore = 0;
        enemyScore = 0;
        IsMatchOver = false;

        InitializeDeck();
        UpdateTimerUI();
        UpdateStatusUI();
        UpdateManaAndCardsUI();
    }

    private void Update()
    {
        if (IsMatchOver) return;

        RemainingTime = Mathf.Max(0f, RemainingTime - Time.deltaTime);
        UpdateTimerUI();

        if (ManaMultiplier != lastShownMultiplier)
        {
            UpdateStatusUI();
        }

        float regen = manaPerSecond * ManaMultiplier * Time.deltaTime;
        CurrentMana = Mathf.Min(maxMana, CurrentMana + regen);
        UpdateManaAndCardsUI();

        if (RemainingTime <= 0f)
        {
            EndMatchByTime();
        }
    }

    private void InitializeDeck()
    {
        if (handSlots == null || handSlots.Length != 4)
        {
            Debug.LogError("MatchManager: Need 4 slots in Hand Slots (CardSlot_0..3).");
            return;
        }

        if (deck == null || deck.Count < 5)
        {
            Debug.LogError("MatchManager: Add in Deck at least 5 cards.");
            return;
        }

        List<CardData> shuffled = new List<CardData>(deck);
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        handCards = new CardData[handSlots.Length];
        drawQueue.Clear();

        for (int i = 0; i < handSlots.Length; i++)
        {
            handCards[i] = shuffled[i];
            handSlots[i].Initialize(i, OnCardSlotClicked);
            handSlots[i].SetCard(handCards[i]);
        }

        nextCard = shuffled[handSlots.Length];
        if (nextCardSlot != null)
        {
            nextCardSlot.SetCard(nextCard);
        }

        for (int i = handSlots.Length + 1; i < shuffled.Count; i++)
        {
            drawQueue.Enqueue(shuffled[i]);
        }
    }

    private void OnCardSlotClicked(int slotIndex)
    {
        if (IsMatchOver || handCards == null || slotIndex < 0 || slotIndex >= handCards.Length) return;

        if (selectedSlotIndex == slotIndex && testPlayOnSecondClick)
        {
            TryPlayCardFromSlot(slotIndex);
            return;
        }

        selectedSlotIndex = (selectedSlotIndex == slotIndex) ? -1 : slotIndex;
        UpdateManaAndCardsUI();
    }

    public bool TryPlayCardFromSlot(int slotIndex)
    {
        if (IsMatchOver || handCards == null || slotIndex < 0 || slotIndex >= handCards.Length)
            return false;

        CardData playedCard = handCards[slotIndex];
        if (playedCard == null || CurrentMana < playedCard.cost)
            return false;

        CurrentMana -= playedCard.cost;
        Debug.Log($"Played card: {playedCard.displayName} (-{playedCard.cost} mana)");

        drawQueue.Enqueue(playedCard);
        handCards[slotIndex] = nextCard;
        nextCard = drawQueue.Dequeue();

        handSlots[slotIndex].SetCard(handCards[slotIndex]);
        if (nextCardSlot != null)
        {
            nextCardSlot.SetCard(nextCard);
        }

        selectedSlotIndex = -1;
        UpdateManaAndCardsUI();
        return true;
    }

    public CardData GetSelectedCard()
    {
        if (handCards == null || selectedSlotIndex < 0 || selectedSlotIndex >= handCards.Length)
            return null;
        return handCards[selectedSlotIndex];
    }

    public bool TryPlaySelectedCard()
    {
        return TryPlayCardFromSlot(selectedSlotIndex);
    }

    public void AddScore(bool forPlayer, int points)
    {
        if (IsMatchOver) return;

        if (forPlayer)
            playerScore = Mathf.Clamp(playerScore + points, 0, 3);
        else
            enemyScore = Mathf.Clamp(enemyScore + points, 0, 3);

        UpdateStatusUI();

        if (playerScore >= 3 || enemyScore >= 3)
        {
            IsMatchOver = true;
            UpdateStatusUI();
        }
    }

    private void EndMatchByTime()
    {
        IsMatchOver = true;
        UpdateStatusUI();
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;

        int totalSeconds = Mathf.CeilToInt(RemainingTime);
        if (totalSeconds == lastShownSecond) return;

        lastShownSecond = totalSeconds;
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    private void UpdateStatusUI()
    {
        if (statusText == null) return;

        lastShownMultiplier = ManaMultiplier;

        if (!IsMatchOver)
        {
            statusText.text = $"{playerScore} - {enemyScore} | x{ManaMultiplier}";
            return;
        }

        int outcome = MatchEndPanel.ResolveMatchOutcome(playerScore, enemyScore, out _, out _, out _);
        string resultLabel = outcome > 0
            ? "VICTORY"
            : (outcome < 0 ? "DEFEAT" : "DRAW");

        statusText.text = $"{resultLabel} {playerScore} - {enemyScore}";
    }

    private void UpdateManaAndCardsUI()
    {
        if (manaBarUI != null)
        {
            manaBarUI.UpdateDisplay(CurrentMana, maxMana, IsDoubleMana);
        }

        if (handCards == null || handSlots == null) return;

        for (int i = 0; i < handSlots.Length; i++)
        {
            if (handSlots[i] == null || handCards[i] == null) continue;
            bool canAfford = CurrentMana >= handCards[i].cost;
            bool isSelected = i == selectedSlotIndex;
            handSlots[i].SetState(canAfford, isSelected);
        }
    }
}