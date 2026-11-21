using UnityEngine;

/// <summary>
/// Появление зомби слева и справа волнами.
/// Зомби на волне: номер волны * 5.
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
        if (gm == null || gm.IsOver) return;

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
                SpawnZombie();
                spawnTimer = spawnInterval;
            }
        }
        else if (gm.ZombieCount == 0)
        {
            WaveActive = false;
            WavesCompleted++;
            TimeToNextWave = timeBetweenWaves;
        }
    }

    void StartWave()
    {
        var gm = GameManager.Instance;
        CurrentWave++;
        MaxZombiesThisWave = CurrentWave * zombiesPerWave;
        SpawnedThisWave = 0;
        spawnTimer = 0f;
        WaveActive = true;

        int reward = Mathf.RoundToInt(WavesCompleted * gm.ElapsedSeconds) + 10;
        gm.AddCoins(reward);
        gm.ShowMessage("Волна " + CurrentWave + "!  +" + reward + " монет", 3f);
    }

    void SpawnZombie()
    {
        int side = Random.value < 0.5f ? -1 : 1;
        float x = side < 0 ? leftX : rightX;
        float y = Random.Range(minY, maxY);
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
