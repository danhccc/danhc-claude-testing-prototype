// 职责：夜晚从地图边缘持续生成僵尸（荧光绿圆锥），数量随天数递增；离开夜晚时清场
// 依赖：GameManager / GameBalance、Zombie、MeshFactory、MaterialFactory
// 调用者：场景管理物体挂载（自行订阅 GameManager 事件）
using UnityEngine;

public class ZombieSpawner : MonoBehaviour
{
    [Tooltip("僵尸颜色（荧光绿）")] public Color zombieColor = new Color(0.35f, 1f, 0.1f);

    int toSpawn;
    float interval;
    float timer;
    Transform root;

    void Start()
    {
        root = new GameObject("Zombies").transform;
        GameManager.Instance.OnNightStarted += BeginNight;
        GameManager.Instance.OnPhaseChanged += OnPhaseChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.OnNightStarted -= BeginNight;
        GameManager.Instance.OnPhaseChanged -= OnPhaseChanged;
    }

    void BeginNight()
    {
        var b = GameManager.Instance.Balance;
        int day = GameManager.Instance.CurrentDay;
        toSpawn = Mathf.Max(0, Mathf.RoundToInt(b.zombieBaseCount + b.zombieGrowthPerDay * (day - 1)));
        interval = b.nightDuration * b.spawnWindowFraction / Mathf.Max(1, toSpawn);
        timer = 0.5f;
        HudView.Toast($"夜晚来袭！本夜预计 {toSpawn} 只僵尸");
    }

    void OnPhaseChanged(GamePhase p)
    {
        if (p == GamePhase.Night) return;
        toSpawn = 0;
        foreach (var z in new System.Collections.Generic.List<Zombie>(Zombie.All))
            if (z != null) Destroy(z.gameObject);
    }

    void Update()
    {
        if (GameManager.Instance.Phase != GamePhase.Night || toSpawn <= 0) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            Spawn();
            toSpawn--;
            timer += interval;
        }
    }

    void Spawn()
    {
        var b = GameManager.Instance.Balance;
        float h = b.mapHalfSize + 2f;
        float along = Random.Range(-h, h);
        Vector3 pos;
        switch (Random.Range(0, 4))
        {
            case 0: pos = new Vector3(along, 0.6f, h); break;
            case 1: pos = new Vector3(along, 0.6f, -h); break;
            case 2: pos = new Vector3(h, 0.6f, along); break;
            default: pos = new Vector3(-h, 0.6f, along); break;
        }

        var go = new GameObject("Zombie");
        go.transform.SetParent(root);
        go.transform.position = pos;
        go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Cone();
        go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Opaque(zombieColor);
        var z = go.AddComponent<Zombie>();
        int day = GameManager.Instance.CurrentDay;
        z.Init(b.zombieSpeed + b.zombieSpeedGrowthPerDay * (day - 1), b.zombieHealth);
    }
}
