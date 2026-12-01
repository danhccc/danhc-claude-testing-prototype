// 职责：程序化生成圆锥网格（Unity 没有内置圆锥），尖端朝向 +Z，便于"朝向移动方向"
// 依赖：无
// 调用者：ZombieSpawner
using UnityEngine;

public static class MeshFactory
{
    static Mesh cone;

    /// <summary>圆锥：底面半径 0.5，长度 1.6，尖端指向 +Z，中心在原点。</summary>
    public static Mesh Cone()
    {
        if (cone != null) return cone;
        const int n = 16;
        const float r = 0.5f, h = 1.6f;
        var verts = new Vector3[n + 2];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            verts[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -h / 2f);
        }
        verts[n] = new Vector3(0, 0, h / 2f);      // 尖端
        verts[n + 1] = new Vector3(0, 0, -h / 2f); // 底面中心
        var tris = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            tris[i * 6 + 0] = i; tris[i * 6 + 1] = j; tris[i * 6 + 2] = n;         // 侧面
            tris[i * 6 + 3] = n + 1; tris[i * 6 + 4] = j; tris[i * 6 + 5] = i;     // 底面
        }
        cone = new Mesh { name = "Cone" };
        cone.vertices = verts;
        cone.triangles = tris;
        cone.RecalculateNormals();
        cone.RecalculateBounds();
        return cone;
    }
}
