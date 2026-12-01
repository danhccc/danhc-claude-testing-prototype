// 职责：最小反馈——占位音效（程序生成的短促音）、僵尸死亡粒子、屏幕微震
// 依赖：CameraFollow、GameBalance、MaterialFactory
// 调用者：PipeManager / ResourceManager（铺管净水音）、Zombie（击杀反馈）
using UnityEngine;

public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Tooltip("铺管/净水音效频率(Hz)")] public float pipeToneHz = 520f;
    [Tooltip("击杀音效频率(Hz)")] public float killToneHz = 220f;
    [Tooltip("音量")] [Range(0f, 1f)] public float volume = 0.4f;
    [Tooltip("击杀粒子颜色")] public Color killParticleColor = new Color(0.35f, 1f, 0.1f);

    AudioSource source;
    AudioClip pipeClip, killClip;
    float lastKillSound;

    void Awake()
    {
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        pipeClip = MakeTone(pipeToneHz, 0.09f);
        killClip = MakeTone(killToneHz, 0.12f);
    }

    static AudioClip MakeTone(float hz, float seconds)
    {
        int rate = 22050;
        int n = Mathf.CeilToInt(rate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float env = 1f - i / (float)n;
            data[i] = Mathf.Sin(2f * Mathf.PI * hz * t) * env;
        }
        var clip = AudioClip.Create("tone", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void PlayPipe()
    {
        if (Instance != null) Instance.source.PlayOneShot(Instance.pipeClip, Instance.volume);
    }

    public static void PlayKill(Vector3 pos)
    {
        if (Instance == null) return;
        if (Time.time - Instance.lastKillSound > 0.05f)
        {
            Instance.source.PlayOneShot(Instance.killClip, Instance.volume * 0.7f);
            Instance.lastKillSound = Time.time;
        }
        var b = GameManager.Instance.Balance;
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(b.screenShakeAmplitude, b.screenShakeDuration);
        Instance.SpawnBurst(pos);
    }

    void SpawnBurst(Vector3 pos)
    {
        var go = new GameObject("KillBurst");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = 0.5f;
        main.startSpeed = 5f;
        main.startSize = 0.35f;
        main.startColor = killParticleColor;
        main.gravityModifier = 0.5f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        var pr = go.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        pr.sharedMaterial = shader != null ? new Material(shader) : MaterialFactory.Opaque(killParticleColor);
        if (shader != null) MaterialFactory.SetColor(pr.sharedMaterial, killParticleColor);

        ps.Play();
        Destroy(go, 1.5f);
    }
}
