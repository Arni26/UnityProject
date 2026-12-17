using UnityEngine;

public enum ZombieType
{
    Walker,
    Runner,
    Spitter,
    Thrower,
    Brute
}

public class ZombieStats
{
    public string name;
    public float health;
    public float speed;
    public float damage;
    public float attackCooldown;
    public float attackRange;
    public bool ranged;
    public float scale = 1f;
    public float bodyRadius = 0.28f;
    public Color tint = Color.white;
    public int spriteSet;

    public static ZombieStats Get(ZombieType type)
    {
        ZombieStats s = new ZombieStats();
        switch (type)
        {
            case ZombieType.Runner:
                s.name = "Бегун";
                s.health = 2.5f;
                s.speed = 3.1f;
                s.damage = 7f;
                s.attackCooldown = 0.7f;
                s.attackRange = 0.85f;
                s.tint = new Color(1f, 0.92f, 0.85f);
                s.spriteSet = 2;
                s.scale = 0.92f;
                break;

            case ZombieType.Spitter:
                s.name = "Плевальщик";
                s.health = 3.5f;
                s.speed = 1.4f;
                s.damage = 9f;
                s.attackCooldown = 2.2f;
                s.attackRange = 6.5f;
                s.ranged = true;
                s.tint = new Color(0.7f, 1f, 0.6f);
                s.spriteSet = 3;
                break;

            case ZombieType.Thrower:
                s.name = "Метатель";
                s.health = 5f;
                s.speed = 1.5f;
                s.damage = 14f;
                s.attackCooldown = 2.8f;
                s.attackRange = 7f;
                s.ranged = true;
                s.tint = new Color(1f, 0.85f, 0.65f);
                s.spriteSet = 4;
                break;

            case ZombieType.Brute:
                s.name = "Громила";
                s.health = 14f;
                s.speed = 1.2f;
                s.damage = 22f;
                s.attackCooldown = 1.5f;
                s.attackRange = 1.05f;
                s.tint = new Color(1f, 0.7f, 0.7f);
                s.spriteSet = 0;
                s.scale = 1.35f;
                s.bodyRadius = 0.4f;
                break;

            default:
                s.name = "Ходок";
                s.health = 4f;
                s.speed = Random.Range(1.55f, 2.2f);
                s.damage = 10f;
                s.attackCooldown = 0.9f;
                s.attackRange = 0.85f;
                s.spriteSet = Random.Range(0, 2);
                break;
        }
        return s;
    }

    public static ZombieType Choose(string id, int stage)
    {
        int hash = 0;
        foreach (char c in id) hash = hash * 31 + c;
        int roll = Mathf.Abs(hash) % 100;

        if (stage >= 3 && roll < 8) return ZombieType.Brute;
        if (stage >= 2 && roll < 22) return ZombieType.Thrower;
        if (stage >= 1 && roll < 38) return ZombieType.Spitter;
        if (roll < 60) return ZombieType.Runner;
        return ZombieType.Walker;
    }
}
