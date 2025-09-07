using UnityEngine;
using Random = UnityEngine.Random;

public class SoulEnemy : MonoBehaviour, IEnemy
{
    [SerializeField] private GameObject InteractionPanelObject;
    [SerializeField] private GameObject ActionsPanelObject;
    [SerializeField] private SpriteRenderer EnemySpriteRenderer;

    [Header("Vulnerability")] private AttackType? vulnerability;

    [Tooltip("Color for enemy with bow vulnerability")] [SerializeField]
    private Color bowVulnColor = Color.yellow;

    [Tooltip("Color for enemy with sword vulnerability")] [SerializeField]
    private Color swordVulnColor = Color.blue;


    private SpawnPoint _enemyPosition;

    private void Start()
    {
        ShowVulnerabilityVisual();
    }

    #region Setup

    public void SetupEnemy(Sprite sprite, SpawnPoint spawnPoint)
    {
        EnemySpriteRenderer.sprite = sprite;
        _enemyPosition = spawnPoint;

        AssignRandomVulnerability();

        gameObject.SetActive(true);
    }

    public void SetupEnemy(Sprite sprite, SpawnPoint spawnPoint, AttackType? enemyVulnerability)
    {
        EnemySpriteRenderer.sprite = sprite;
        _enemyPosition = spawnPoint;

        vulnerability = enemyVulnerability;

        gameObject.SetActive(true);
    }

    private void AssignRandomVulnerability()
    {
        var chanceOfAddingVulnerability = 0.7f;
        if (Random.Range(0f, 1f) <= chanceOfAddingVulnerability)
            vulnerability = Random.Range(0, 2) == 0 ? AttackType.Bow : AttackType.Sword;
        else
            vulnerability = null;
    }

    #endregion

    #region Public Methods

    public AttackType? GetVulnerability()
    {
        return vulnerability;
    }

    public SpawnPoint GetEnemyPosition()
    {
        return _enemyPosition;
    }

    public GameObject GetEnemyObject()
    {
        return gameObject;
    }

    #endregion

    private void ShowVulnerabilityVisual()
    {
        if (vulnerability.HasValue)
        {
            var vulnerabilityColor = vulnerability == AttackType.Bow ? Color.yellow : Color.blue;
            if (EnemySpriteRenderer != null)
                EnemySpriteRenderer.color = Color.Lerp(Color.white, vulnerabilityColor, 0.4f);
        }
    }

    private void ActiveCombatWithEnemy()
    {
        ActiveInteractionPanel(false);
        ActiveActionPanel(true);
    }

    private void ActiveInteractionPanel(bool active)
    {
        InteractionPanelObject.SetActive(active);
    }

    private void ActiveActionPanel(bool active)
    {
        ActionsPanelObject.SetActive(active);
    }

    private void UseBow()
    {
        GameEvents.EnemyKilled?.Invoke(this, AttackType.Bow);
    }

    private void UseSword()
    {
        GameEvents.EnemyKilled?.Invoke(this, AttackType.Sword);
    }

    #region OnClicks

    public void Combat_OnClick()
    {
        ActiveCombatWithEnemy();
    }

    public void Bow_OnClick()
    {
        UseBow();
    }

    public void Sword_OnClick()
    {
        UseSword();
    }

    #endregion
}


public interface IEnemy
{
    SpawnPoint GetEnemyPosition();
    GameObject GetEnemyObject();
    AttackType? GetVulnerability();
}