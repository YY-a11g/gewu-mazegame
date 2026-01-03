using UnityEngine;
using UnityEngine.SceneManagement; // 需要引入场景管理命名空间

public class PositionCheckRestart : MonoBehaviour
{
    public float resetHeight = 0.5f;
    
    public MazeGenerator mazegenerator;

    public float checkInterval = 0.5f;
    
    private float timer = 0f;
    private Vector3 initialPosition; // 记录初始位置
    private Quaternion initialRotation; // 记录初始旋转

    void Start()
    {
        // 记录初始位置和旋转
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    void Update()
    {
        // 定时检测，避免每帧都检测
        timer += Time.deltaTime;
        
        if (timer >= checkInterval)
        {
            timer = 0f;
            
            // 检查位置是否低于重置高度
            if (transform.position.x > mazegenerator.width-1 && transform.position.z >mazegenerator.height-1)
            {
                RestartGame();
            }
        }
    }
    
    // 重新开始游戏（重置到初始位置）
    public void RestartGame()
    {
        //mazegenerator.ClearExistingMaze();


        mazegenerator.width = mazegenerator.width+1;
        mazegenerator.height = mazegenerator.height+1;


        mazegenerator.GenerateCompleteMaze();
        transform.position = initialPosition;
        transform.rotation = initialRotation;
        
        // 如果有刚体组件，重置速度
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}