
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

// Direct-IP LAN prototype. Host relays player transforms to connected clients.
public class BhopLanNetwork : MonoBehaviour
{
    public BhopGameManager Manager;
    UdpClient socket;
    Thread receiveThread;
    volatile bool running;
    bool hosting;
    IPEndPoint hostEndpoint;
    readonly Dictionary<string, Transform> remotes = new Dictionary<string, Transform>();
    readonly Dictionary<string, IPEndPoint> clients = new Dictionary<string, IPEndPoint>();
    readonly ConcurrentQueue<Packet> incoming = new ConcurrentQueue<Packet>();
    float sendTimer, helloTimer;
    string localId = Guid.NewGuid().ToString("N").Substring(0,8);
    public string NetworkStatus = "OFFLINE";
    const float SendInterval = .05f;
    struct Packet { public string message; public IPEndPoint endpoint; }

    public void Host()
    {
        CloseSocket();
        try
        {
            socket = new UdpClient(BhopGameManager.Port);
            socket.Client.ReceiveTimeout = 500;
            hosting = true;
            StartReceiver();
            NetworkStatus = "HOSTING · UDP " + BhopGameManager.Port;
        }
        catch (Exception e) { NetworkStatus = "HOST ERROR: " + e.Message; }
    }

    public void Join(string ip)
    {
        CloseSocket();
        try
        {
            IPAddress address;
            if (!IPAddress.TryParse(ip.Trim(), out address))
            { NetworkStatus = "ENTER A VALID IPv4 ADDRESS"; return; }
            socket = new UdpClient(0);
            socket.Client.ReceiveTimeout = 500;
            hostEndpoint = new IPEndPoint(address, BhopGameManager.Port);
            hosting = false;
            StartReceiver();
            NetworkStatus = "SEARCHING " + ip;
            SendHello();
        }
        catch (Exception e) { NetworkStatus = "JOIN ERROR: " + e.Message; }
    }

    void StartReceiver()
    {
        running = true;
        receiveThread = new Thread(ReceiveLoop) { IsBackground = true, Name = "Bhop UDP" };
        receiveThread.Start();
    }

    void ReceiveLoop()
    {
        while (running)
        {
            try
            {
                IPEndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = socket.Receive(ref sender);
                incoming.Enqueue(new Packet { message = Encoding.UTF8.GetString(data), endpoint = sender });
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { break; }
        }
    }

    void Update()
    {
        Packet packet;
        while (incoming.TryDequeue(out packet)) HandlePacket(packet.message, packet.endpoint);
        if (!running || socket == null || Manager == null || Manager.Player == null) return;

        if (!hosting)
        {
            helloTimer += Time.deltaTime;
            if (helloTimer >= 1.0f) { helloTimer = 0; SendHello(); }
            if (hostEndpoint == null) return;
        }
        sendTimer += Time.deltaTime;
        if (sendTimer < SendInterval) return;
        sendTimer = 0;
        Vector3 pos = Manager.Player.transform.position;
        string message = string.Join("|", "POS", localId,
            pos.x.ToString("F3", CultureInfo.InvariantCulture),
            pos.y.ToString("F3", CultureInfo.InvariantCulture),
            pos.z.ToString("F3", CultureInfo.InvariantCulture));
        Send(message, hosting ? null : hostEndpoint);
    }

    void HandlePacket(string message, IPEndPoint sender)
    {
        string[] parts = message.Split('|');
        if (parts.Length < 2) return;
        if (hosting)
        {
            if (parts[0] == "HELLO")
            {
                clients[parts[1]] = sender;
                Send("WELCOME|" + localId, sender);
                return;
            }
            if (parts[0] == "POS" && parts.Length == 5)
            {
                clients[parts[1]] = sender;
                UpdateRemote(parts[1], parts[2], parts[3], parts[4]);
                foreach (var peer in clients)
                    if (peer.Key != parts[1]) Send(message, peer.Value);
                return;
            }
        }
        else
        {
            if (parts[0] == "WELCOME") { NetworkStatus = "CONNECTED TO " + hostEndpoint.Address; return; }
            if (parts[0] == "POS" && parts.Length == 5 && parts[1] != localId)
            {
                float x,y,z;
                if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                    !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                    !float.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) return;
                UpdateRemote(parts[1], parts[2], parts[3], parts[4]);
            }
        }
    }


    void UpdateRemote(string id, string sx, string sy, string sz)
    {
        float x,y,z;
        if (!float.TryParse(sx, NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
            !float.TryParse(sy, NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
            !float.TryParse(sz, NumberStyles.Float, CultureInfo.InvariantCulture, out z)) return;
        Vector3 position = new Vector3(Mathf.Clamp(x,-100,100), Mathf.Clamp(y,-10,50), Mathf.Clamp(z,-100,100));
        Transform remote;
        if (!remotes.TryGetValue(id, out remote))
        {
            var avatar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            avatar.name = "Remote Player " + id;
            avatar.transform.localScale = new Vector3(.65f, .9f, .65f);
            remote = avatar.transform;
            remotes.Add(id, remote);
        }
        remote.position = Vector3.Lerp(remote.position, position, .65f);
    }

    void SendHello()
    {
        if (hostEndpoint != null) Send("HELLO|" + localId, hostEndpoint);
    }
    void Send(string message, IPEndPoint endpoint)
    {
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(message);
            if (hosting && endpoint == null)
            {
                foreach (var peer in clients.Values) socket.Send(bytes, bytes.Length, peer);
            }
            else if (endpoint != null) socket.Send(bytes, bytes.Length, endpoint);
        }
        catch (Exception) { }
    }

    public void Leave()
    {
        CloseSocket();
        foreach (var remote in remotes.Values) if (remote != null) Destroy(remote.gameObject);
        remotes.Clear(); clients.Clear();
        NetworkStatus = "OFFLINE";
    }

    void CloseSocket()
    {
        running = false;
        try { socket?.Close(); } catch { }
        socket = null;
        try { if (receiveThread != null && receiveThread.IsAlive) receiveThread.Join(150); } catch { }
        receiveThread = null;
        while (incoming.TryDequeue(out _)) { }
        hostEndpoint = null;
    }
    void OnDestroy() { CloseSocket(); }
}
