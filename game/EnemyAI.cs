using UnityEngine;
using System.Collections;

public class EnemyAI : MonoBehaviour
{
    [Header("移动设置")]
    [SerializeField] private float moveSpeed = 0.1f;          // 移动速度
    [SerializeField] private float rotationSpeed = 10f;       // 旋转速度
    [SerializeField] private float detectionRange = 10000f;   // 检测范围
    
    [Header("碰撞等待设置")]
    [SerializeField] private float baseWaitTime = 3f;         // 基础等待时间
    [SerializeField] private float minWaitTime = 1f;          // 最小等待时间
    [SerializeField] private float maxWaitTime = 5f;          // 最大等待时间
    [SerializeField] private float distanceThreshold = 50f;   // 距离阈值，在此范围内等待时间会变化
    [SerializeField] private string playerTag = "Player";     // 玩家标签
    
    [Header("调试")]
    [SerializeField] private bool showGizmos = true;          // 显示调试信息
    [SerializeField] private Color detectionColor = Color.red; // 检测范围颜色
    [SerializeField] private Color distanceColor = Color.yellow; // 距离影响范围颜色
    
    private Transform playerTransform;  // 玩家位置
    private Rigidbody rb;               // 刚体组件
    private bool isPlayerInRange;       // 玩家是否在范围内
    private bool isWaiting = false;     // 是否正在等待
    private bool canMove = true;        // 是否可以移动
    
    void Start()
    {
        // 获取刚体组件
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;      // 关闭重力（根据需求调整）
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
        
        // 寻找玩家
        FindPlayer();
    }
    
    void Update()
    {
        // 如果没有找到玩家，尝试重新寻找
        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }
        
        // 计算与玩家的距离
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        
        // 检查玩家是否在检测范围内
        isPlayerInRange = distanceToPlayer <= detectionRange;
        
        if (isPlayerInRange)
        {
            // 如果正在等待，不执行移动逻辑
            if (isWaiting) return;
            
            // 如果可以被移动，朝向玩家
            if (canMove)
            {
                // 朝向玩家
                Vector3 direction = (playerTransform.position - transform.position).normalized;
                Quaternion lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);
                
                // 向玩家移动
                Vector3 moveDirection = transform.forward;
                if(GetDistanceToPlayer()>=1)
                    rb.velocity = moveDirection * moveSpeed;
                else
                    rb.velocity = moveDirection * moveSpeed * 10;
            }
        }
        else
        {
            // 玩家不在范围内时停止移动
            rb.velocity = Vector3.zero;
        }
    }
    
    // 计算当前等待时间（根据与原点距离）
    private float CalculateCurrentWaitTime()
    {
        // 计算与原点(0,0,0)的距离
        float distanceToOrigin = Vector3.Distance(transform.position, Vector3.zero);
        
        // 如果距离大于阈值，使用基础等待时间
        if (distanceToOrigin > distanceThreshold)
        {
            return baseWaitTime;
        }
        
        // 在阈值范围内，根据距离计算等待时间
        // 距离越近，等待时间越长（使用线性插值）
        float normalizedDistance = distanceToOrigin / distanceThreshold; // 0到1之间
        float inverseDistance = 1f - normalizedDistance; // 越接近原点，这个值越接近1
        
        // 使用二次方曲线使效果更平滑（可选）
        float smoothFactor = Mathf.Pow(inverseDistance, 2);
        
        // 计算最终等待时间
        float waitTime = Mathf.Lerp(minWaitTime, maxWaitTime, smoothFactor);
        
        return waitTime;
    }
    
    // 碰撞检测
    void OnCollisionEnter(Collision collision)
    {
        // 检查是否碰撞到玩家
        if (collision.gameObject.CompareTag(playerTag))
        {
            // 获取当前等待时间
            float currentWaitTime = CalculateCurrentWaitTime();
            
            // 开始等待协程
            StartCoroutine(WaitOnCollision(currentWaitTime));
            
            // 可选：添加碰撞效果
            Debug.Log($"与玩家碰撞，当前位置距原点: {Vector3.Distance(transform.position, Vector3.zero):F1}，等待时间: {currentWaitTime:F1} 秒");
            
            // 可选：添加碰撞物理反馈
            Vector3 pushDirection = (transform.position - collision.transform.position).normalized;
            rb.AddForce(pushDirection * 5f, ForceMode.Impulse);
        }
    }
    
    // 碰撞后等待的协程
    IEnumerator WaitOnCollision(float waitTime)
    {
        // 如果已经在等待，不重复触发
        if (isWaiting) yield break;
        
        isWaiting = true;
        canMove = false;
        
        // 停止移动
        rb.velocity = Vector3.zero;
        
        Debug.Log($"碰撞等待开始，持续 {waitTime:F1} 秒");
        
        // 等待指定时间
        yield return new WaitForSeconds(waitTime);
        
        Debug.Log("碰撞等待结束，恢复移动");
        isWaiting = false;
        canMove = true;
    }
    
    // 在目标点等待的协程
    IEnumerator WaitAtTarget()
    {
        isWaiting = true;
        canMove = false;
        rb.velocity = Vector3.zero; // 停止移动
        
        // 获取当前等待时间
        float currentWaitTime = CalculateCurrentWaitTime();
        
        Debug.Log($"到达目标点，等待 {currentWaitTime:F1} 秒");
        
        // 等待指定时间
        yield return new WaitForSeconds(currentWaitTime);
        
        Debug.Log("等待结束，恢复移动");
        isWaiting = false;
        canMove = true;
    }
    
    void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player != null)
        {
            playerTransform = player.transform;
        }
        else
        {
            Debug.LogWarning($"未找到标签为'{playerTag}'的物体！");
        }
    }
    
    // 调试绘图
    void OnDrawGizmos()
    {
        if (!showGizmos) return;
        
        // 绘制检测范围
        Gizmos.color = detectionColor;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        
        // 绘制距离影响范围
        Gizmos.color = distanceColor;
        Gizmos.DrawWireSphere(Vector3.zero, distanceThreshold);
        
        // 绘制到原点的连线
        float distanceToOrigin = Vector3.Distance(transform.position, Vector3.zero);
        Gizmos.color = distanceToOrigin <= distanceThreshold ? Color.red : Color.green;
        Gizmos.DrawLine(transform.position, Vector3.zero);
        
        // 显示当前等待时间
        GUIStyle style = new GUIStyle();
        style.normal.textColor = Color.white;
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(transform.position + Vector3.up * 3, 
                                 $"距离原点: {distanceToOrigin:F1}\n等待时间: {CalculateCurrentWaitTime():F1}");
        #endif
        
        // 如果玩家在范围内，绘制连线
        if (isPlayerInRange && playerTransform != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            Gizmos.DrawLine(transform.position, playerTransform.position);
        }
        
        // 绘制等待状态
        if (isWaiting)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawCube(transform.position + Vector3.up * 2, new Vector3(0.5f, 0.5f, 0.5f));
        }
    }
    
    // 设置玩家引用（可以从外部设置，比如玩家生成时）
    public void SetPlayer(Transform player)
    {
        playerTransform = player;
    }
    
    // 获取当前是否在追击状态
    public bool IsChasing()
    {
        return isPlayerInRange && playerTransform != null && !isWaiting;
    }
    
    // 获取与玩家的距离
    public float GetDistanceToPlayer()
    {
        if (playerTransform == null) return Mathf.Infinity;
        return Vector3.Distance(transform.position, playerTransform.position);
    }
    
    // 获取与原点距离
    public float GetDistanceToOrigin()
    {
        return Vector3.Distance(transform.position, Vector3.zero);
    }
    
    // 强制恢复追逐（可以在外部调用）
    public void ResumeChasing()
    {
        if (isWaiting)
        {
            StopAllCoroutines();
            isWaiting = false;
            canMove = true;
            Debug.Log("强制恢复追逐");
        }
    }
    
    // 强制开始等待（可以在外部调用）
    public void ForceWait(float customWaitTime = -1)
    {
        if (!isWaiting)
        {
            StartCoroutine(WaitWithCustomTime(customWaitTime));
        }
    }
    
    // 可自定义等待时间的等待协程
    IEnumerator WaitWithCustomTime(float customWaitTime = -1)
    {
        isWaiting = true;
        canMove = false;
        rb.velocity = Vector3.zero;
        
        float waitTime = customWaitTime >= 0 ? customWaitTime : CalculateCurrentWaitTime();
        Debug.Log($"强制等待 {waitTime:F1} 秒");
        
        yield return new WaitForSeconds(waitTime);
        
        Debug.Log("等待结束，恢复移动");
        isWaiting = false;
        canMove = true;
    }
    
    // 扩展功能：碰撞后反弹
    public void AddCollisionBounce(float force = 5f)
    {
        if (playerTransform != null)
        {
            Vector3 direction = (transform.position - playerTransform.position).normalized;
            rb.AddForce(direction * force, ForceMode.Impulse);
        }
    }
}