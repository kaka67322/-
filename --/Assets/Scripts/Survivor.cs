using UnityEngine;

/// <summary>
/// Выживший-автоматчик (башня). Стреляет в зомби своей стороны, ближайшего к люку.
/// </summary>
public class Survivor : MonoBehaviour
{
    public float maxHp = 100f;
    public float hp;
    public float damage = 10f;
    [Tooltip("Выстрелов в секунду")]
    public float fireRate = 4f;
    [Tooltip("Дальность стрельбы")]
    public float range = 35f;

    /// <summary>-1 — левая сторона, +1 — правая.</summary>
    public int side;

    public bool Dead { get; private set; }

    SpriteRenderer sr;
    float cooldown;
    float flash;

    public void Init(int placedSide)
    {
        side = placedSide;
        hp = maxHp;
        sr = ShapeSprite.Apply(gameObject, Color.black, new Vector2(1f, 1f), 5);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.IsOver || Dead) return;

        float dt = Time.deltaTime;
        if (flash > 0f) flash -= dt;
        sr.color = flash > 0f ? new Color(0.5f, 0.2f, 0.2f) : Color.black;

        cooldown -= dt;
        if (cooldown > 0f) return;

        Zombie target = gm.ZombieClosestToHatch(side, transform.position, range);
        if (target == null) return;

        gm.ShowTracer(transform.position, target.transform.position);
        target.Damage(damage);
        cooldown = 1f / Mathf.Max(0.01f, fireRate);
    }

    public void Damage(float amount)
    {
        if (Dead) return;
        hp -= amount;
        flash = 0.05f;
        if (hp <= 0f)
        {
            Dead = true;
            GameManager.Instance.RemoveSurvivor(this);
            Destroy(gameObject);
        }
    }
}
