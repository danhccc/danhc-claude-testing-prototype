// 职责：蓝色水弹——直线飞行（扫掠检测），命中僵尸造成伤害后消失
// 依赖：Zombie
// 调用者：DefenseTurret 创建
using UnityEngine;

public class WaterBullet : MonoBehaviour
{
    Vector3 dir;
    float speed, damage, hitRadius, life;
    Zombie intended;
    float reserveTime;
    bool reserved;

    /// <param name="intendedTarget">炮台瞄准的僵尸，用于"预约"伤害，避免多发打同一只</param>
    /// <param name="eta">预计到达目标所需时间，超时后释放预约</param>
    public void Init(Vector3 direction, float bulletSpeed, float bulletDamage, float radius, float lifetime, Zombie intendedTarget, float eta)
    {
        dir = direction;
        speed = bulletSpeed;
        damage = bulletDamage;
        hitRadius = radius;
        life = lifetime;
        intended = intendedTarget;
        reserveTime = eta + 0.4f;
        if (intended != null) { intended.incomingDamage += damage; reserved = true; }
    }

    void Release()
    {
        if (reserved && intended != null) intended.incomingDamage = Mathf.Max(0f, intended.incomingDamage - damage);
        reserved = false;
    }

    void OnDestroy() { Release(); }

    void Update()
    {
        Vector3 prev = transform.position;
        transform.position += dir * speed * Time.deltaTime;
        life -= Time.deltaTime;
        reserveTime -= Time.deltaTime;
        if (reserveTime <= 0f) Release(); // 没打中就让炮台可以重新瞄准它
        if (life <= 0f) { Destroy(gameObject); return; }

        Vector3 p = transform.position;
        Vector3 seg = p - prev; seg.y = 0f;
        float segLen2 = seg.sqrMagnitude;
        foreach (var z in Zombie.All)
        {
            if (z == null || z.IsDead) continue;
            // 扫掠检测：点到"本帧飞行线段"的最短距离，低帧率下也不会穿透
            Vector3 toZ = z.transform.position - prev; toZ.y = 0f;
            float t = segLen2 > 0.0001f ? Mathf.Clamp01(Vector3.Dot(toZ, seg) / segLen2) : 0f;
            Vector3 d = toZ - seg * t;
            if (d.sqrMagnitude <= hitRadius * hitRadius)
            {
                z.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
        }
    }
}
