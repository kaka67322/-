using UnityEngine;

/// <summary>
/// Зомби выходят компактными группами по 3–4 слева или справа.
/// Размер волны: номер волны * 5, минимум 6 для полных групп.
/// Валюта в начале волны: (прошедшие волны * секунды с начала игры) + 10.
/// </summary>
public class ZombieSpawner : MonoBehaviour
{
    [Header("Точки появления")]
    public float rightX = 32.81f;
    public float leftX = -32.96f;
    public float minY = -3.67f;
    public float maxY = 3.69f;

    [Header("Волны")]
    public int zombiesPerWave = 5;
    [Tooltip("Базовый интервал: пауза между группами равна 3.5 интервала")]
    public float spawnInterval = 0.8f;
    public float firstWaveDelay = 5f;
    public float timeBetweenWaves = 8f;

    [Header("Шансы классов (веса)")]
    public float normalWeight = 60f;
    public float fastWeight = 25f;
    public float armoredWeight = 15f;

    [Header("Скорость")]
    [Tooltip("Множитель: условные единицы скорости → единицы мира в секунду")]
    public float speedScale = 0.3f;

    public int CurrentWave { get; private set; }
    public int WavesCompleted { get; private set; }
    public int MaxZombiesThisWave { get; private set; }
    public int SpawnedThisWave { get; private set; }
    public bool WaveActive { get; private set; }
    public float TimeToNextWave { get; private set; }

    float spawnTimer;

    void Start()
    {
        TimeToNextWave = firstWaveDelay;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        float dt = Time.deltaTime;
        if (!WaveActive)
        {
            TimeToNextWave -= dt;
            if (TimeToNextWave <= 0f) StartWave();
            return;
        }

        if (SpawnedThisWave < MaxZombiesThisWave)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                SpawnGroup();
                spawnTimer = spawnInterval * 3.5f;
            }
        }
        else if (gm.ZombieCount == 0)
        {
            WaveActive = false;
            WavesCompleted++;
            gm.SaveRecord();
            TimeToNextWave = timeBetweenWaves;
        }
    }

    void StartWave()
    {
        var gm = GameManager.Instance;
        CurrentWave++;
        // Пять врагов нельзя разбить на полные группы по 3–4.
        MaxZombiesThisWave = Mathf.Max(6, CurrentWave * zombiesPerWave);
        SpawnedThisWave = 0;
        spawnTimer = 0f;
        WaveActive = true;

        int reward = Mathf.RoundToInt(WavesCompleted * gm.ElapsedSeconds) + 10;
        gm.AddCoins(reward);
        gm.ShowMessage("Волна " + CurrentWave + "!  +" + reward + " монет", 3f);
    }

    static int ChooseGroupSize(int remaining)
    {
        if (remaining <= 4) return remaining;
        int size = Random.Range(3, 5);
        int tail = remaining - size;
        // Не оставляем одиночек, пары или остаток из пяти врагов.
        if (tail == 1 || tail == 2 || tail == 5) size = 7 - size;
        return size;
    }

    void SpawnGroup()
    {
        int count = ChooseGroupSize(MaxZombiesThisWave - SpawnedThisWave);
        int side = Random.value < 0.5f ? -1 : 1;
        float halfSpread = (count - 1) * 0.3f;
        float centerY = maxY - minY >= halfSpread * 2f
            ? Random.Range(minY + halfSpread, maxY - halfSpread)
            : (minY + maxY) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float y = Mathf.Clamp(centerY + (i - (count - 1) * 0.5f) * 0.6f, minY, maxY);
            SpawnZombie(side, y);
        }
    }

    void SpawnZombie(int side, float y)
    {
        float x = side < 0 ? leftX : rightX;
        ZombieType type = RandomType();
        var go = new GameObject("Zombie_" + type);
        go.transform.position = new Vector3(x, y, 0f);
        var z = go.AddComponent<Zombie>();
        z.Init(type, side, speedScale);
        GameManager.Instance.RegisterZombie(z);
        SpawnedThisWave++;
    }

    ZombieType RandomType()
    {
        float total = normalWeight + fastWeight + armoredWeight;
        float r = Random.value * total;
        if (r < normalWeight) return ZombieType.Normal;
        if (r < normalWeight + fastWeight) return ZombieType.Fast;
        return ZombieType.Armored;
    }
}
