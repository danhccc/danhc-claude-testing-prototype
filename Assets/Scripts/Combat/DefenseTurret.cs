// 职责：基地炮台——夜晚自动向最近僵尸发射水弹，每发消耗武器化水；受防线升级与防御区加成影响
// 依赖：ResourceManager、UpgradeManager、Region、Zombie、WaterBullet、GameBalance
// 调用者：挂在基地物体上，自动运行
using UnityEngine;

public class DefenseTurret : MonoBehaviour
{
    [Tooltip("水弹颜色（蓝色）")] public Color bulletColor = new Color(0.2f, 0.6f, 1f);
    [Tooltip("水弹飞行高度")] public float bulletHeight = 0.8f;

    float cooldown;
    Transform bulletRoot;

    void Start() { bulletRoot = new GameObject("Bullets").transform; }

    GameBalance B => GameManager.Instance.Balance;

    public float CurrentRange => B.turretRange + UpgradeManager.Instance.DefenseLevel * B.defenseRangePerLevel;

    public float CurrentFireInterval
    {
        get
        {
            float interval = B.turretFireInterval * UpgradeManager.Instance.FireIntervalMultiplier;
            foreach (var r in Region.All)
                if (r.regionType == RegionType.Defense && r.state == RegionState.Saved)
                    interval /= (1f + B.savedDefenseFireBonus);
            return Mathf.Max(0.1f, interval);
        }
    }

    void Update()
    {
        if (GameManager.Instance.Phase != GamePhase.Night) return;
        cooldown -= Time.deltaTime;
        if (cooldown > 0f) return;

        Zombie target = Nearest(CurrentRange);
        if (target == null) return;
        if (!ResourceManager.Instance.TryConsumeWeaponWater(B.waterPerShot)) return; // 水耗尽，防线失效

        Fire(target);
        cooldown = CurrentFireInterval;
    }

    Zombie Nearest(float range)
    {
        Zombie best = null; float bestSqr = range * range;
        Vector3 me = transform.position;
        foreach (var z in Zombie.All)
        {
            if (z == null || z.IsDead) continue;
            if (z.incomingDamage >= z.Health) continue; // 已有足够水弹在飞向它
            Vector3 d = z.transform.position - me; d.y = 0f;
            float s = d.sqrMagnitude;
            if (s < bestSqr) { bestSqr = s; best = z; }
        }
        return best;
    }

    void Fire(Zombie target)
    {
        Vector3 start = new Vector3(transform.position.x, bulletHeight, transform.position.z);
        // 预判提前量：水弹直线飞行，按僵尸当前速度估算拦截点（迭代两次足够）
        Vector3 aim = target.transform.position;
        for (int i = 0; i < 2; i++)
        {
            float t = Vector3.Distance(new Vector3(start.x, 0, start.z), new Vector3(aim.x, 0, aim.z)) / B.bulletSpeed;
            aim = target.transform.position + target.Velocity * t;
        }
        Vector3 dir = aim - start; dir.y = 0f;
        dir.Normalize();

        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "WaterBullet";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(bulletRoot);
        go.transform.position = start + dir * 3f; // 从基地边缘出膛
        go.transform.localScale = Vector3.one * 0.6f;
        go.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Opaque(bulletColor);
        var bullet = go.AddComponent<WaterBullet>();
        float eta = Vector3.Distance(start, aim) / B.bulletSpeed;
        bullet.Init(dir, B.bulletSpeed, B.bulletDamage, B.bulletHitRadius, CurrentRange / B.bulletSpeed + 1f, target, eta);
    }
}
