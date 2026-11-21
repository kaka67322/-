using UnityEngine;

public enum ZombieType { Normal, Fast, Armored }

/// <summary>
/// Зомби. Приоритет цели: ближайший выживший со своей стороны, потом люк.
/// </summary>
public class Zombie : MonoBehaviour
{
    public ZombieType type;
    public float maxHp;
    public float hp;
    [Tooltip("Скорость в условных единицах (из ТЗ)")]
    public float speed;
    [Tooltip("Ценность: сколько монет даёт за убийство")]
    public int value;
    [Tooltip("Множитель скорости: условные единицы → единицы мира в секунду")]
    public float speedScale = 0.3f;
    public float damagePerSecond = 20f;
    public float attackRange = 0.6f;

    /// <summary>-1 — пришёл слева, +1 — справа.</summary>
    public int side;

    public bool Dead { get; private set; }

    SpriteRenderer sr;
    Color baseColor;
    float flash;

    public void Init(ZombieType t, int fromSide, float scale)
    {
        type = t;
        side = fromSide;
        speedScale = scale;

        Vector2 size;
        switch (t)
        {
            case ZombieType.Fast:
                maxHp = 100f; speed = 15f; value = 20;
                baseColor = new Color(1f, 0.35f, 0.35f);
                size = new Vector2(0.6f, 1.2f);
                break;
            case ZombieType.Armored:
                maxHp = 200f; speed = 2f; value = 35;
                baseColor = new Color(0.55f, 0f, 0f);
                size = new Vector2(1.1f, 1.6f);
                break;
            default:
                maxHp = 100f; speed = 5f; value = 10;
                baseColor = new Color(0.9f, 0.1f, 0.1f);
                size = new Vector2(0.8f, 1.4f);
                break;
        }

        int wave = GameManager.Instance != null && GameManager.Instance.spawner != null
            ? GameManager.Instance.spawner.CurrentWave : 1;
        float strength = Mathf.Pow(1.25f, Mathf.Max(0, wave) / 3);
        maxHp *= strength;
        damagePerSecond *= strength;
        hp = maxHp;
        sr = ShapeSprite.Apply(gameObject, baseColor, size, 10);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || Dead) return;

        float dt = Time.deltaTime;

        if (flash > 0f) flash -= dt;
        sr.color = flash > 0f ? Color.white : baseColor;

        // 1) выжившие со своей стороны, 2) люк
        Survivor target = gm.NearestSurvivor(side, transform.position);
        Vector3 targetPos;
        float reach;
        if (target != null)
        {
            targetPos = target.transform.position;
            reach = attackRange + 0.5f;
        }
        else
        {
            if (gm.hatch == null) return;
            targetPos = gm.hatch.transform.position;
            reach = attackRange + gm.hatch.HalfSize;
        }

        Vector3 delta = targetPos - transform.position;
        delta.z = 0f;
        float dist = delta.magnitude;

        if (dist > reach)
        {
            float step = Mathf.Min(speed * speedScale * dt, dist - reach);
            transform.position += delta / dist * step;
        }
        else if (target != null)
        {
            target.Damage(damagePerSecond * dt);
        }
        else
        {
            gm.hatch.Damage(damagePerSecond * dt);
        }
    }

    public void Damage(float amount)
    {
        if (Dead) return;
        hp -= amount;
        flash = 0.05f;
        if (hp <= 0f)
        {
            Dead = true;
            GameManager.Instance.OnZombieKilled(this);
            Destroy(gameObject);
        }
    }
}
