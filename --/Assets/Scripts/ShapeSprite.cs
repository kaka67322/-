using UnityEngine;

/// <summary>
/// Простые цветные прямоугольники вместо спрайтов.
/// </summary>
public static class ShapeSprite
{
    static Sprite square;

    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                var tex = new Texture2D(4, 4);
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                tex.SetPixels(px);
                tex.filterMode = FilterMode.Point;
                tex.Apply();
                square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                square.name = "Square";
            }
            return square;
        }
    }

    /// <summary>Добавляет на объект прямоугольник нужного цвета и размера (в мировых единицах).</summary>
    public static SpriteRenderer Apply(GameObject go, Color color, Vector2 size, int sortingOrder)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Square;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        return sr;
    }
}
