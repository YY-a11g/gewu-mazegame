using UnityEngine;

public class ThirdPersonalLook : MonoBehaviour
{
    [Header("跟随目标")]
    public Transform target; // 角色目标
    
    [Header("摄像机参数")]
    public float height = 5f; // 摄像机高度
    public float angle = 90f; // 俯视角度（X轴旋转）
    public Vector3 offset = Vector3.zero; // 额外偏移量
    
    [Header("跟随平滑度")]
    [Range(0.1f, 2f)]
    public float smoothSpeed = 0.5f; // 平滑跟随速度
    
    private Vector3 desiredPosition;
    
    void Start()
    {
        // 设置初始俯视角度
        transform.rotation = Quaternion.Euler(angle, 0f, 0f);
        
        // 如果没有指定目标，尝试寻找玩家标签
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
    }
    
    void LateUpdate()
    {
        if (target == null) return;
        
        // 计算摄像机应该出现的位置
        desiredPosition = target.position + offset + Vector3.up * height;
        
        // 平滑移动到目标位置
        transform.position = Vector3.Lerp(
            transform.position, 
            desiredPosition, 
            smoothSpeed * Time.deltaTime
        );
    }
}