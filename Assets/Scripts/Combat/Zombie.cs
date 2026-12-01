// 职责：僵尸——走向目标地区，接触后侵蚀其拯救进度；被水弹击中死亡
// 依赖：Region、GameManager / GameBalance、ResourceManager、FeedbackManager
// 调用者：ZombieSpawner 创建；WaterBullet 造成伤害
using System.Collections.Generic;
using UnityEngine;

public class Zombie : MonoBehaviour
{
    public static readonly List<Zombie> All = new List<Zombie>();

    float speed;
    float health;
    bool dead;
    Region target;
    float retargetTimer;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    /// <summary>当前速度向量（供炮台预判提前量，停下侵蚀时为 0）。</summary>
    public Vector3 Velocity { get; private set; }

    /// <summary>已在飞向该僵尸的水弹预计伤害（炮台据此避免多发打同一只）。</summary>
    public float incomingDamage;
    public float Health => health;

    public void Init(float moveSpeed, float hp)
    {
        speed = moveSpeed;
        health = hp;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        Velocity = Vector3.zero;
        if (gm.Phase != GamePhase.Night || dead) return;

        retargetTimer -= Time.deltaTime;
        if (target == null || target.fallen || retargetTimer <= 0f)
        {
            target = Region.FindTargetFor(transform.position);
            retargetTimer = 0.5f;
        }
        if (target == null) return;

        Vector3 to = target.transform.position - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        var b = gm.Balance;
        if (dist > b.zombieStopDistance)
        {
            Vector3 dir = to / dist;
            Velocity = dir * speed;
            transform.position += dir * speed * Time.deltaTime;
            transform.rotation = Quaternion.LookRotation(dir);
        }
        else
        {
            target.Erode(b.zombieErosionPerSecond * Time.deltaTime, Time.deltaTime);
        }
    }

    public void TakeDamage(float damage)
    {
        if (dead) return;
        health -= damage;
        if (health > 0f) return;
        dead = true;
        ResourceManager.Instance.zombiesKilledToday++;
        FeedbackManager.PlayKill(transform.position);
        Destroy(gameObject);
    }

    public bool IsDead => dead;
}
