// HandDataStreamer.cs (最终的、支持外部配置文件的、固定60Hz发送频率的版本)

using UnityEngine;
using System.Net.Sockets;
using System.Net;
using System.IO;
using Unity.XR.PXR;

public class HandDataStreamer : MonoBehaviour
{
    [Header("网络设置 (默认值)")]
    [Tooltip("当配置文件不存在时，使用的默认服务器IP")]
    public string defaultServerIP = "192.168.1.105";

    [Tooltip("与服务器约定的端口号")]
    public int port = 8090;

    private string serverIP;
    private UdpClient udpClient;
    private IPEndPoint remoteEndPoint;
    private HandJointLocations leftHandData = new HandJointLocations();
    private HandJointLocations rightHandData = new HandJointLocations();
    private bool isHandTrackingEnabled = false;
    private string configFilePath;

    // ▼▼▼ 新增：用于实现60Hz固定频率发送的变量 ▼▼▼
    private const float sendRate = 60.0f;  // 目标发送频率 (Hz)
    private float sendInterval;             // 根据频率计算出的发送间隔 (秒)
    private float timeSinceLastSend = 0f;   // 自上次发送以来的时间计时器
    // ▲▲▲

    void Start()
    {
        LoadConfig();
        udpClient = new UdpClient();
        remoteEndPoint = new IPEndPoint(IPAddress.Parse(serverIP), port);

        isHandTrackingEnabled = PXR_ProjectSetting.GetProjectConfig().handTracking;

        // ▼▼▼ 新增：在Start中计算一次发送间隔，提高效率 ▼▼▼
        sendInterval = 1.0f / sendRate;
        // ▲▲▲

        if (isHandTrackingEnabled)
        {
            // 更新Log信息以反映新的工作模式
            Debug.Log($"[HandDataStreamer] 手部追踪已开启。准备向服务器 {serverIP}:{port} 发送手势数据... (固定频率: {sendRate} Hz)");
        }
        else
        {
            Debug.LogWarning("[HandDataStreamer] 警告: 项目设置中未开启手部追踪。");
        }
    }
    void LoadConfig()
    {
        configFilePath = Path.Combine(Application.persistentDataPath, "server_config.txt");
        Debug.Log($"[HandDataStreamer] 配置文件路径: {configFilePath}");
        try
        {
            if (File.Exists(configFilePath))
            {
                serverIP = File.ReadAllText(configFilePath).Trim();
                Debug.Log($"[HandDataStreamer] 成功从配置文件加载IP: {serverIP}");
            }
            else
            {
                serverIP = defaultServerIP;
                File.WriteAllText(configFilePath, serverIP);
                Debug.Log($"[HandDataStreamer] 未找到配置文件，已创建默认文件并使用默认IP: {serverIP}");
            }
        }
        catch (System.Exception e)
        {
            serverIP = defaultServerIP;
            Debug.LogError($"[HandDataStreamer] 读写配置文件时发生错误: {e.Message}。将使用默认IP: {serverIP}");
        }
    }

    // ▼▼▼ 关键修改：重写Update函数以实现60Hz固定频率发送 ▼▼▼
    void Update()
    {
        if (!isHandTrackingEnabled) return;

        // 累加自上一帧渲染所花费的时间
        timeSinceLastSend += Time.deltaTime;

        // 检查计时器是否已经超过了我们设定的发送间隔
        if (timeSinceLastSend >= sendInterval)
        {
            // 时间到了，执行数据发送逻辑
            if (PXR_HandTracking.GetJointLocations(HandType.HandLeft, ref leftHandData))
            {
                SendData(leftHandData.jointLocations, 0);
            }
            if (PXR_HandTracking.GetJointLocations(HandType.HandRight, ref rightHandData))
            {
                SendData(rightHandData.jointLocations, 1);
            }

            // 重置计时器。
            // 从当前时间中减去一个间隔，而不是直接归零，
            // 这样可以更精确地处理帧率不稳定的情况，保证长期平均频率接近60Hz。
            timeSinceLastSend -= sendInterval;
        }
    }
    // ▲▲▲

    // SendData 函数保持不变
    void SendData(HandJointLocation[] joints, byte handId)
    {
        if (joints.Length != (int)HandJoint.JointMax) return;
        using (MemoryStream memoryStream = new MemoryStream())
        {
            using (BinaryWriter writer = new BinaryWriter(memoryStream))
            {
                writer.Write(handId);
                foreach (var joint in joints)
                {
                    Vector3 position = joint.pose.Position.ToVector3();
                    Quaternion rotation = joint.pose.Orientation.ToQuat();
                    writer.Write(position.x); writer.Write(position.y); writer.Write(position.z);
                    writer.Write(rotation.x); writer.Write(rotation.y); writer.Write(rotation.z); writer.Write(rotation.w);
                }
            }
            byte[] data = memoryStream.ToArray();
            udpClient.Send(data, data.Length, remoteEndPoint);
        }
    }

    // OnApplicationQuit 函数保持不变
    void OnApplicationQuit()
    {
        if (udpClient != null) udpClient.Close();
    }
}