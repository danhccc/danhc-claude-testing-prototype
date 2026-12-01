// 职责：基地标记（净水处理站 + 升级台 + 炮台所在位置）
// 依赖：WorldLabel
// 调用者：PlayerInteractor、DefenseTurret（同物体）
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(WorldLabel))]
public class BaseStation : MonoBehaviour
{
    public static readonly List<BaseStation> All = new List<BaseStation>();

    [Tooltip("玩家与基地中心多近时可交互")] public float interactRadius = 9f;

    void Awake() { GetComponent<WorldLabel>().staticText = "基地 · 净水站"; }
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
