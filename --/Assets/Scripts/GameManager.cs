using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Главный менеджер: монеты, расстановка автоматчиков, поиск целей, интерфейс, конец игры.
/// </summary>
public partial class GameManager : MonoBehaviour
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

    const float UiHeight = 120f;
    public bool HasStarted { get; private set; }
    public bool ResearchOpen { get; private set; }
    public bool IsPlaying => HasStarted && !IsOver && !ResearchOpen;
    public int DamageLevel { get; private set; }
    public int DefenseLevel { get; private set; }
    public float DamageMultiplier => 1f + DamageLevel * 0.1f;
    public float DefenseMultiplier => 1f + DefenseLevel * 0.1f;
    public UnitType SelectedUnit { get; private set; }
    float previousTimeScale = 1f;

    void Awake()
    {
        Instance = this;
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        cam = Camera.main;
        if (hatch == null) hatch = FindAnyObjectByType<Hatch>();
        if (spawner == null) spawner = FindAnyObjectByType<ZombieSpawner>();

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
        if (!IsPlaying) return;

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
        float s = UiScale;
        float top = (Screen.height - 720f * s) / 2f;
        if (Time.unscaledTime < ignorePlacementUntil || Screen.height - sp.y < top + UiHeight * s) return;

        Vector3 wp = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
        wp.z = 0f;
        TryPlaceSurvivor(wp);
    }

    public bool TryPlaceSurvivor(Vector3 pos)
    {
        if (!IsPlaying) return false;
        int cost = UnitCost(SelectedUnit);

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

        if (coins < cost)
        {
            ShowMessage("Не хватает монет", 1.5f);
            return false;
        }

        coins -= cost;
        int side = pos.x < (hatch != null ? hatch.transform.position.x : 0f) ? -1 : 1;

        var go = new GameObject("Survivor");
        go.transform.position = pos;
        var survivor = go.AddComponent<Survivor>();
        survivor.Init(side, SelectedUnit);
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
        SaveRecord();
        Time.timeScale = 0f;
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

    float UiScale => Mathf.Min(Screen.height / 720f, Screen.width / 1100f);

    void OnGUI()
    {
        InitStyles();
        float s = UiScale;
        var oldMatrix = GUI.matrix;
        float W = Screen.width / s;
        GUI.matrix = Matrix4x4.TRS(new Vector3(0, (Screen.height - 720f * s) / 2f, 0), Quaternion.identity, new Vector3(s, s, 1));
        if (!HasStarted) DrawMenu(W);
        else
        {
            GUI.enabled = !ResearchOpen && !IsOver;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0, 0, W, UiHeight), solid);
            GUI.color = Color.white;
            string waveInfo = spawner == null ? "" : spawner.WaveActive
                ? "Волна " + spawner.CurrentWave + " • Зомби: " + (spawner.MaxZombiesThisWave - spawner.SpawnedThisWave + ZombieCount)
                : "До волны: " + Mathf.CeilToInt(Mathf.Max(0f, spawner.TimeToNextWave)) + " с";
            GUI.Label(new Rect(15, 5, 190, 30), "Монеты: " + coins, labelStyle);
            GUI.Label(new Rect(210, 5, 340, 30), waveInfo, labelStyle);
            GUI.Label(new Rect(560, 5, 200, 30), "База: " + (hatch != null ? Mathf.CeilToInt(hatch.hp) : 0) + "/200", labelStyle);
            if (GUI.Button(new Rect(W - 255, 5, 240, 38), "Улучшения", buttonStyle)) SetResearchOpen(true);
            float cell = (W - 30f) / 5f;
            for (int i = 0; i < UnitNames.Length; i++)
            {
                var type = (UnitType)i;
                GUI.backgroundColor = SelectedUnit == type ? new Color(0.45f, 0.75f, 0.45f) : Color.white;
                if (GUI.Button(new Rect(15 + cell * i, 50, cell - 6, 38), UnitNames[i] + " • " + UnitCost(type), buttonStyle)) SelectedUnit = type;
            }
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(15, 89, W - 30, 28), "ЛКМ — поставить: " + UnitNames[(int)SelectedUnit] + "   |   Убито: " + Kills + "   |   Время: " + Mathf.FloorToInt(ElapsedSeconds) + " с", labelStyle);
            if (IsPlaying && !string.IsNullOrEmpty(message) && Time.time < messageUntil)
                GUI.Label(new Rect(0, 125, W, 60), message, bigStyle);
            GUI.enabled = true;
            if (ResearchOpen) DrawResearch(W);
            if (IsOver)
            {
                DrawOverlay(W);
                GUI.Label(new Rect(0, 230, W, 60), "Зомби прорвались в люк!", bigStyle);
                GUI.Label(new Rect(0, 300, W, 40), "Волн пережито: " + (spawner != null ? spawner.WavesCompleted : 0) + " • Рекорд: " + BestWave(0), CenterStyle());
                if (GUI.Button(new Rect(W / 2 - 150, 380, 300, 60), "В главное меню", buttonStyle)) ReloadToMenu();
            }
        }
        GUI.matrix = oldMatrix;
    }
}
