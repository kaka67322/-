using UnityEngine;
using UnityEngine.SceneManagement;

public partial class GameManager
{
    static readonly string[] Difficulties = { "Лёгкий", "Средний", "Сложный", "Мега ультра брутал гипер супер экс" };
    static readonly string[] UnitNames = { "Автоматчик", "Пулемётчик", "Снайпер", "Медик", "Баррикада" };
    int selectedDifficulty;
    bool difficultyMenuOpen;
    float ignorePlacementUntil;

    public int UnitCost(UnitType type)
    {
        switch (type)
        {
            case UnitType.MachineGunner: return 20;
            case UnitType.Sniper: return 30;
            case UnitType.Medic: return 20;
            case UnitType.Barricade: return 25;
            default: return survivorCost;
        }
    }

    public Survivor FindHealingTarget(Survivor healer, float range)
    {
        Survivor best = null;
        float lowest = 1f;
        foreach (var unit in survivors)
        {
            if (unit == null || unit == healer || unit.Dead || unit.Type == UnitType.Barricade) continue;
            if ((unit.transform.position - healer.transform.position).sqrMagnitude > range * range) continue;
            float ratio = unit.hp / unit.maxHp;
            if (ratio < lowest) { lowest = ratio; best = unit; }
        }
        return best;
    }

    public static int BestWave(int difficulty) => PlayerPrefs.GetInt("Defense.BestWave." + difficulty, 0);

    public void SaveRecord()
    {
        if (!HasStarted || spawner == null || spawner.WavesCompleted <= BestWave(selectedDifficulty)) return;
        PlayerPrefs.SetInt("Defense.BestWave." + selectedDifficulty, spawner.WavesCompleted);
        PlayerPrefs.Save();
    }

    public void StartEasyGame()
    {
        if (HasStarted || selectedDifficulty != 0) return;
        HasStarted = true;
        if (hatch != null) { hatch.maxHp = 200f; hatch.hp = 200f; }
        ignorePlacementUntil = Time.unscaledTime + 0.15f;
        Time.timeScale = previousTimeScale;
    }

    public void SetResearchOpen(bool open)
    {
        if (!HasStarted || IsOver) return;
        ResearchOpen = open;
        Time.timeScale = open ? 0f : previousTimeScale;
        ignorePlacementUntil = Time.unscaledTime + 0.15f;
    }

    public int ResearchCost(bool defense) => 20 + (defense ? DefenseLevel : DamageLevel) * 10;

    public bool BuyResearch(bool defense)
    {
        int level = defense ? DefenseLevel : DamageLevel;
        int cost = ResearchCost(defense);
        if (!ResearchOpen || IsOver || level >= 10 || coins < cost) return false;
        coins -= cost;
        if (defense) DefenseLevel++; else DamageLevel++;
        return true;
    }

    void OnApplicationPause(bool paused) { if (paused) SaveRecord(); }
    void OnApplicationQuit() { SaveRecord(); }
    void OnDestroy()
    {
        if (Instance != this) return;
        SaveRecord();
        Time.timeScale = previousTimeScale;
        Instance = null;
        if (solid != null) Destroy(solid);
    }

    void ReloadToMenu()
    {
        SaveRecord();
        Time.timeScale = previousTimeScale;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void DrawOverlay(float width)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.DrawTexture(new Rect(0, 0, width, 720), solid);
        GUI.color = Color.white;
    }

    void DrawMenu(float width)
    {
        DrawOverlay(width);
        DrawRecords();
        if (!difficultyMenuOpen)
        {
            GUI.Label(new Rect(0, 290, width, 65), "ОБОРОНА ЛЮКА", bigStyle);
            if (GUI.Button(new Rect(width / 2 - 160, 400, 320, 58), "Играть", buttonStyle)) difficultyMenuOpen = true;
            return;
        }
        GUI.Label(new Rect(0, 255, width, 60), "Выберите сложность", bigStyle);
        float panelWidth = Mathf.Min(820f, width - 40f);
        float x = (width - panelWidth) / 2f;
        for (int i = 0; i < Difficulties.Length; i++)
        {
            float y = 325f + i * 55f;
            string title = Difficulties[i] + (i == 0 ? "" : " — В разработке");
            GUI.backgroundColor = selectedDifficulty == i ? new Color(0.45f, 0.75f, 0.45f) : Color.white;
            if (GUI.Button(new Rect(x, y, panelWidth, 48), title, buttonStyle)) selectedDifficulty = i;
            GUI.backgroundColor = Color.white;

        }
        GUI.enabled = selectedDifficulty == 0;
        if (GUI.Button(new Rect(width / 2 - 160, 565, 320, 58), "Начать игру", buttonStyle)) StartEasyGame();
        GUI.enabled = true;
        if (GUI.Button(new Rect(width / 2 - 160, 635, 320, 48), "Назад", buttonStyle)) difficultyMenuOpen = false;
    }

    void DrawRecords()
    {
        GUI.Label(new Rect(20, 15, 900, 32), "РЕКОРДЫ • ЗАВЕРШЁННЫЕ ВОЛНЫ", labelStyle);
        for (int i = 0; i < Difficulties.Length; i++)
            GUI.Label(new Rect(20, 50 + i * 36, 1000, 32), Difficulties[i] + ": " + BestWave(i), labelStyle);
    }

    GUIStyle CenterStyle() => new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };

    void DrawResearch(float width)
    {
        DrawOverlay(width);
        GUI.Label(new Rect(0, 35, width, 60), "УЛУЧШЕНИЯ", bigStyle);
        GUI.Label(new Rect(0, 100, width, 40), "Игра на паузе • Монеты: " + coins, CenterStyle());
        GUI.Label(new Rect(0, 145, width, 35), "Улучшения действуют на всех бойцов до конца забега", CenterStyle());
        float branchWidth = Mathf.Min(390, (width - 60) / 2);
        DrawResearchBranch(width / 2 - branchWidth - 10, branchWidth, false);
        DrawResearchBranch(width / 2 + 10, branchWidth, true);
        GUI.Label(new Rect(0, 550, width, 35), "Защита +100%: входящий урон вдвое меньше. Баррикады не улучшаются.", CenterStyle());
        if (GUI.Button(new Rect(width / 2 - 150, 610, 300, 55), "Продолжить", buttonStyle)) SetResearchOpen(false);
    }

    void DrawResearchBranch(float x, float width, bool defense)
    {
        int level = defense ? DefenseLevel : DamageLevel;
        GUI.Label(new Rect(x, 200, width, 35), defense ? "ЗАЩИТА" : "УРОН", CenterStyle());
        float cell = width / 5;
        for (int i = 0; i < 10; i++)
        {
            float cx = x + i % 5 * cell;
            float cy = 255 + i / 5 * 65;
            GUI.color = i < level ? new Color(0.35f, 0.8f, 0.4f) : new Color(0.25f, 0.25f, 0.25f);
            GUI.DrawTexture(new Rect(cx + 3, cy, cell - 6, 48), solid);
            GUI.color = Color.white;
            GUI.Label(new Rect(cx, cy, cell, 48), "+" + ((i + 1) * 10) + "%", CenterStyle());
        }
        GUI.Label(new Rect(x, 400, width, 35), "Сейчас: +" + level * 10 + "%", CenterStyle());
        GUI.enabled = level < 10 && coins >= ResearchCost(defense);
        if (GUI.Button(new Rect(x, 450, width, 60), level >= 10 ? "Максимум" : "+10% • " + ResearchCost(defense) + " монет", buttonStyle)) BuyResearch(defense);
        GUI.enabled = true;
    }
}
