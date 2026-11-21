using UnityEngine;

/// <summary>
/// Люк в центре карты. Если зомби его сломают — игра окончена.
/// </summary>
public class Hatch : MonoBehaviour
{
    public float maxHp = 200f;
    public float hp;
    public float size = 2f;

    public float HalfSize { get { return size * 0.5f; } }

    SpriteRenderer sr;
    float flash;

    void Awake()
    {
        hp = maxHp;
        sr = ShapeSprite.Apply(gameObject, Color.yellow, new Vector2(size, size), 1);
    }

    void Update()
    {
        if (flash > 0f) flash -= Time.deltaTime;
        sr.color = flash > 0f ? new Color(1f, 0.6f, 0f) : Color.yellow;
    }

    public void Damage(float amount)
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;
        hp -= amount;
        flash = 0.05f;
        if (hp <= 0f)
        {
            hp = 0f;
            gm.GameOver();
        }
    }
}
