using UnityEngine;

public enum UnitType { Rifleman, MachineGunner, Sniper, Medic, Barricade }

public class Survivor : MonoBehaviour
{
    public float maxHp = 100f;
    public float hp;
    public float damage = 10f;
    public float fireRate = 4f;
    public float range = 35f;
    public int side;
    public bool Dead { get; private set; }
    public UnitType Type { get; private set; }
    SpriteRenderer sr;
    Color baseColor;
    float cooldown, flash;
    Transform healthFill;

    public void Init(int placedSide, UnitType type = UnitType.Rifleman)
    {
        side = placedSide;
        Type = type;
        baseColor = Color.black;
        Vector2 size = Vector2.one;
        switch (type)
        {
            case UnitType.MachineGunner:
                maxHp = 120f; damage = 1f; fireRate = 200f / 60f;
                baseColor = new Color(0.12f, 0.22f, 0.12f); break;
            case UnitType.Sniper:
                maxHp = 60f; damage = 30f; fireRate = 0.5f;
                baseColor = new Color(0.12f, 0.16f, 0.3f); break;
            case UnitType.Medic:
                maxHp = 100f; damage = 0f; fireRate = 1f; range = 6f;
                baseColor = new Color(0.85f, 0.95f, 0.85f); break;
            case UnitType.Barricade:
                maxHp = 50f; damage = 0f;
                baseColor = new Color(0.4f, 0.25f, 0.12f); size = new Vector2(0.7f, 1.5f); break;
        }
        hp = maxHp;
        sr = ShapeSprite.Apply(gameObject, baseColor, size, 5);
        MakeBar("HealthBackground", Color.black, 0.9f, 0.14f, 0f, 6);
        healthFill = MakeBar("Health", Color.green, 0.86f, 0.1f, 0.01f, 7);
    }

    Transform MakeBar(string title, Color color, float width, float height, float y, int order)
    {
        var go = new GameObject(title);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.68f + y, 0f);
        ShapeSprite.Apply(go, color, new Vector2(width, height), order);
        return go.transform;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || Dead) return;
        flash = Mathf.Max(0f, flash - Time.deltaTime);
        sr.color = flash > 0f ? new Color(0.7f, 0.3f, 0.3f) : baseColor;
        if (Type == UnitType.Barricade) return;
        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;
        if (Type == UnitType.Medic)
        {
            Survivor patient = gm.FindHealingTarget(this, range);
            if (patient == null) return;
            patient.Heal(10f);
            gm.ShowTracer(transform.position, patient.transform.position);
        }
        else
        {
            Zombie target = gm.ZombieClosestToHatch(side, transform.position, range);
            if (target == null) return;
            gm.ShowTracer(transform.position, target.transform.position);
            float critical = Type == UnitType.Sniper && Random.value < 0.15f ? 2f : 1f;
            target.Damage(damage * gm.DamageMultiplier * critical);
        }
        cooldown = 1f / Mathf.Max(0.01f, fireRate);
    }

    void UpdateBar()
    {
        float ratio = Mathf.Clamp01(hp / maxHp);
        healthFill.localScale = new Vector3(0.86f * ratio, 0.1f, 1f);
        healthFill.localPosition = new Vector3(-0.43f * (1f - ratio), -0.67f, 0f);
    }

    public void Heal(float amount)
    {
        if (Dead || amount <= 0f) return;
        hp = Mathf.Min(maxHp, hp + amount);
        UpdateBar();
    }

    public void Damage(float amount)
    {
        var gm = GameManager.Instance;
        if (Dead || gm == null || !gm.IsPlaying || amount <= 0f) return;
        hp = Mathf.Max(0f, hp - amount / (Type == UnitType.Barricade ? 1f : gm.DefenseMultiplier));
        flash = 0.05f;
        UpdateBar();
        if (hp <= 0f)
        {
            Dead = true;
            gm.RemoveSurvivor(this);
            Destroy(gameObject);
        }
    }
}
