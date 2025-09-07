using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    #region Singleton

    private static ScoreManager _instance;

    public static ScoreManager Instance
    {
        get
        {
            if (_instance == null) _instance = FindFirstObjectByType<ScoreManager>();
            return _instance;
        }
        set => _instance = value;
    }

    private void Awake()
    {
        Instance = this;
    }

    #endregion

    [Header("Score Settings")] [SerializeField]
    private int baseEnemyScore = 10;

    [SerializeField] private float vulnerabilityScoreMultiplier = 1.5f;

    [Header("Soul scoring")] [SerializeField]
    private int baseSoulScore = 7;

    [Header("References")] [SerializeField]
    private TextMeshProUGUI scoreText;

    private int _currentScore;

    public int CurrentScore
    {
        get => _currentScore;
        set
        {
            _currentScore = value;
            UpdateScoreUI();
        }
    }

    private void Start()
    {
        InitializeScore();
        AttachListeners();
    }

    private void OnDestroy()
    {
        DetachListeners();
    }

    private void AttachListeners()
    {
        GameEvents.EnemyKilled += OnEnemyKilled;
    }

    private void DetachListeners()
    {
        GameEvents.EnemyKilled -= OnEnemyKilled;
    }

    private void OnEnemyKilled(IEnemy enemy, AttackType attackType)
    {
        var enemyVulnerability = enemy.GetVulnerability();

        var scoreToAdd = baseEnemyScore;

        if (enemyVulnerability.HasValue && enemyVulnerability.Value == attackType)
            scoreToAdd = Mathf.RoundToInt(baseEnemyScore * vulnerabilityScoreMultiplier);

        AddScore(scoreToAdd);
    }

    public void OnSoulUsed(SoulItem soulItem)
    {
        //if SoulUsageScore is lower than baseSoulScore - use base
        var scoreToAdd = soulItem.SoulUsageScore > baseSoulScore ? soulItem.SoulUsageScore : baseSoulScore;
        Debug.Log("Soul used");
        AddScore(scoreToAdd);
    }

    public void AddScore(int scoreToAdd)
    {
        CurrentScore += scoreToAdd;
    }

    private void InitializeScore()
    {
        CurrentScore = 0;
    }

    private void UpdateScoreUI()
    {
        if (scoreText == null)
        {
            Debug.LogError("Score Text is not set");
            return;
        }

        scoreText.text = $"Score: {CurrentScore}";
    }

    //Change reference when using score text in ither view
    public void SetScoreTextReference(TextMeshProUGUI textComponent)
    {
        scoreText = textComponent;
        UpdateScoreUI();
    }
}