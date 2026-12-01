// 职责：水源点标记（铺管起点）
// 依赖：WorldLabel
// 调用者：PlayerInteractor、PipeManager
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(WorldLabel))]
public class WaterSource : MonoBehaviour
{
    public static readonly List<WaterSource> All = new List<WaterSource>();

    [Tooltip("玩家与水源中心多近时可交互")] public float interactRadius = 6f;

    void Awake() { GetComponent<WorldLabel>().staticText = "水源"; }
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
