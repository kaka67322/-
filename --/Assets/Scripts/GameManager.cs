using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Главный менеджер: монеты, расстановка автоматчиков, поиск целей, интерфейс, конец игры.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Ссылки (найдутся сами, если пусто)")]
    public Hatch hatch;
    public ZombieSpawner spawner;

    [Header("Экономика")]
    public int coins;
    public int survivorCost = 5;

    [Header("Поле")]
    public float fieldMinX = -32.96f;
    public float fieldMaxX = 32.81f;
    public float fieldMinY = -3.67f;
    public float fieldMaxY = 3.69f;
    public float minDistanceBetweenSurvivors = 1.1f;

    [Header("Камера")]
    [Tooltip("Подгонять камеру так, чтобы было видно всё поле")]
    public bool fitCameraToField = true;

    public bool IsOver { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public int ZombieCount { get { return zombies.Count; } }
    public int Kills { get; private set; }

    readonly List<Zombie> zombies = new List<Zombie>();
    readonly List<Survivor> survivors = new List<Survivor>();

    Camera cam;
    string message;
    float messageUntil;
    GUIStyle labelStyle, bigStyle, buttonStyle;
    Texture2D solid;

    const float UiHeight = 70f;

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
        if (hatch == null) hatch = FindFirstObjectByType<Hatch>();
        if (spawner == null) spawner = FindFirstObjectByType<ZombieSpawner>();

        // Серая полоса — игровое поле
        var ground = new GameObject("Ground");
        ground.transform.SetParent(transform, false);
        ground.transform.position = new Vector3((fieldMinX + fieldMaxX) * 0.5f, (fieldMinY + fieldMaxY) * 0.5f, 0f);
        ShapeSprite.Apply(ground, new Color(0.55f, 0.55f, 0.55f),
            new Vector2(fieldMaxX - fieldMinX + 1.5f, fieldMaxY - fieldMinY + 1.6f), -10);
    }

    void Update()
    {
        FitCamera();
        if (IsOver) return;

        ElapsedSeconds += Time.deltaTime;
        HandleClick();
    }

    void FitCamera()
    {
        if (!fitCameraToField || cam == null || !cam.orthographic) return;
        float halfWidth = Mathf.Max(Mathf.Abs(fieldMinX), Mathf.Abs(fieldMaxX)) + 2f;
        float halfHeight = Mathf.Max(Mathf.Abs(fieldMinY), Mathf.Abs(fieldMaxY)) + 3f;
        cam.orthographicSize = Mathf.Max(halfWidth / cam.aspect, halfHeight);
        var p = cam.transform.position;
        cam.transform.position = new Vector3(0f, 0f, p.z);
    }

    // ───────────── Расстановка автоматчиков ─────────────

    void HandleClick()
    {
        var mouse = Mouse.current;
        if (mouse == null || cam == null || !mouse.leftButton.wasPressedThisFrame) return;

        Vector2 sp = mouse.position.ReadValue();
        float s = Screen.height / 720f;
        if (Screen.height - sp.y < UiHeight * s) return;

        Vector3 wp = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
        wp.z = 0f;
        TryPlaceSurvivor(wp);
    }

    public bool TryPlaceSurvivor(Vector3 pos)
    {
        if (IsOver) return false;

        if (pos.x < fieldMinX || pos.x > fieldMaxX || pos.y < fieldMinY || pos.y > fieldMaxY)
            return false;

        if (hatch != null)
        {
            Vector3 h = hatch.transform.position;
            if (Mathf.Abs(pos.x - h.x) < hatch.HalfSize + 0.6f && Mathf.Abs(pos.y - h.y) < hatch.HalfSize + 0.6f)
            {
                ShowMessage("Нельзя ставить на люк", 1.5f);
                return false;
            }
        }

        foreach (var sv in survivors)
            if (sv != null && Vector2.Distance(sv.transform.position, pos) < minDistanceBetweenSurvivors)
                return false;

        if (coins < survivorCost)
        {
            ShowMessage("Не хватает монет", 1.5f);
            return false;
        }

        coins -= survivorCost;
        int side = pos.x < (hatch != null ? hatch.transform.position.x : 0f) ? -1 : 1;

        var go = new GameObject("Survivor");
        go.transform.position = pos;
        var survivor = go.AddComponent<Survivor>();
        survivor.Init(side);
        survivors.Add(survivor);
        return true;
    }

    // ───────────── Поиск целей ─────────────

    /// <summary>Ближайший к позиции живой выживший на указанной стороне.</summary>
    public Survivor NearestSurvivor(int side, Vector3 from)
    {
        Survivor best = null;
        float bestDist = float.MaxValue;
        foreach (var sv in survivors)
        {
            if (sv == null || sv.Dead || sv.side != side) continue;
            float d = (sv.transform.position - from).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = sv; }
        }
        return best;
    }

    /// <summary>Зомби своей стороны, ближайший к люку, в пределах дальности стрелка.</summary>
    public Zombie ZombieClosestToHatch(int side, Vector3 shooterPos, float range)
    {
        Vector3 h = hatch != null ? hatch.transform.position : Vector3.zero;
        float rangeSqr = range * range;
        Zombie best = null;
        float bestDist = float.MaxValue;
        foreach (var z in zombies)
        {
            if (z == null || z.Dead || z.side != side) continue;
            if ((z.transform.position - shooterPos).sqrMagnitude > rangeSqr) continue;
            float d = (z.transform.position - h).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = z; }
        }
        return best;
    }

    // ───────────── События ─────────────

    public void RegisterZombie(Zombie z)
    {
        zombies.Add(z);
    }

    public void OnZombieKilled(Zombie z)
    {
        zombies.Remove(z);
        coins += z.value;
        Kills++;
    }

    public void RemoveSurvivor(Survivor s)
    {
        survivors.Remove(s);
    }

    public void AddCoins(int amount)
    {
        coins += amount;
    }

    public void GameOver()
    {
        if (IsOver) return;
        IsOver = true;
    }

    public void ShowMessage(string text, float duration)
    {
        message = text;
        messageUntil = Time.time + duration;
    }

    public void ShowTracer(Vector3 from, Vector3 to)
    {
        var go = new GameObject("Tracer");
        go.transform.SetParent(transform, true);
        Vector3 d = to - from;
        go.transform.position = (from + to) * 0.5f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        ShapeSprite.Apply(go, new Color(1f, 0.95f, 0.4f, 0.9f), new Vector2(d.magnitude, 0.08f), 20);
        Destroy(go, 0.05f);
    }

    // ───────────── Интерфейс ─────────────

    void InitStyles()
    {
        if (labelStyle != null) return;
        solid = new Texture2D(1, 1);
        solid.SetPixel(0, 0, Color.white);
        solid.Apply();

        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        labelStyle.normal.textColor = Color.white;
        bigStyle = new GUIStyle(labelStyle) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        InitStyles();
        float s = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float W = Screen.width / s;

        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(0, 0, W, UiHeight), solid);
        GUI.color = old;

        int wave = spawner != null ? spawner.CurrentWave : 0;
        string waveInfo;
        if (spawner == null) waveInfo = "";
        else if (spawner.WaveActive) waveInfo = "Волна " + wave + "   зомби: " + (spawner.MaxZombiesThisWave - spawner.SpawnedThisWave + ZombieCount);
        else waveInfo = "Следующая волна через " + Mathf.CeilToInt(Mathf.Max(0f, spawner.TimeToNextWave)) + " с";

        GUI.Label(new Rect(20, 5, 220, 30), "Монеты: " + coins, labelStyle);
        GUI.Label(new Rect(20, 35, 400, 30), "ЛКМ — автоматчик (" + survivorCost + " монет)", labelStyle);
        GUI.Label(new Rect(260, 5, 500, 30), waveInfo, labelStyle);
        GUI.Label(new Rect(W - 520, 5, 260, 30), "Люк: " + (hatch != null ? Mathf.CeilToInt(hatch.hp) : 0), labelStyle);
        GUI.Label(new Rect(W - 250, 5, 240, 30), "Убито: " + Kills, labelStyle);
        GUI.Label(new Rect(W - 520, 35, 500, 30), "Время: " + Mathf.FloorToInt(ElapsedSeconds) + " с", labelStyle);

        if (!IsOver && !string.IsNullOrEmpty(message) && Time.time < messageUntil)
            GUI.Label(new Rect(0, 110, W, 60), message, bigStyle);

        if (IsOver)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(0, 0, W, 720), solid);
            GUI.color = Color.white;
            GUI.Label(new Rect(0, 260, W, 60), "Зомби прорвались в люк!", bigStyle);
            GUI.Label(new Rect(0, 315, W, 40), "Волн пережито: " + (spawner != null ? spawner.WavesCompleted : 0), new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter });
            if (GUI.Button(new Rect(W / 2 - 120, 380, 240, 60), "Заново", buttonStyle))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
