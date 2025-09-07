public static class GameEvents
{
    public delegate void OnEnemyKilled(IEnemy enemy, AttackType attackType);

    public delegate void OnAnyEnemySpawned();

    public static OnEnemyKilled EnemyKilled;
    public static OnAnyEnemySpawned AnyEnemySpawned;
}