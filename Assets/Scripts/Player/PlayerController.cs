// 职责：玩家 WASD 八方向移动（XZ 平面），限制在地图范围内
// 依赖：CharacterController、GameManager / GameBalance、UIManager（面板打开时锁定移动）
// 调用者：场景中的玩家胶囊挂载；PipeManager / PlayerInteractor 读取其位置
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [Tooltip("玩家站立高度（胶囊中心离地）")] public float standHeight = 1f;

    CharacterController cc;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        bool canMove = (gm.Phase == GamePhase.Day || gm.Phase == GamePhase.Night)
                       && !(UIManager.Instance != null && UIManager.Instance.BlocksInput);
        if (canMove)
        {
            Vector3 dir = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            cc.Move(dir * gm.Balance.playerMoveSpeed * Time.deltaTime);
        }

        // 限制地图范围并锁定高度
        float lim = gm.Balance.mapHalfSize;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -lim, lim);
        p.z = Mathf.Clamp(p.z, -lim, lim);
        p.y = standHeight;
        if (p != transform.position)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
        }
    }
}
