using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

// Receives the black/white shadow grid from TouchDesigner over UDP.
// Packet: [w lo, w hi, h lo, h hi] + w*h bytes (1 = shadow/solid), row 0 = top.
public class ShadowGridReceiver : MonoBehaviour
{
    public int port = 7000;

    UdpClient client;
    Thread thread;
    volatile bool running;
    readonly object lockObj = new object();
    byte[] latest;
    int latestW, latestH;
    bool hasNew;

    /// <summary>Time.realtimeSinceStartup of the last packet (main-thread view). -1 = never.</summary>
    public float LastPacketTime { get; private set; } = -1f;
    volatile bool gotPacket;

    void OnEnable()
    {
        try
        {
            client = new UdpClient(port);
        }
        catch (SocketException e)
        {
            Debug.LogError($"ShadowGridReceiver: could not open UDP port {port} ({e.Message}). " +
                           "Is test_receiver.py (or another copy of the game) still running?");
            enabled = false;
            return;
        }

        running = true;
        thread = new Thread(Loop) { IsBackground = true, Name = "ShadowGridReceiver" };
        thread.Start();
        Debug.Log($"ShadowGridReceiver: listening on UDP port {port}");
    }

    void Loop()
    {
        var ep = new IPEndPoint(IPAddress.Any, 0);
        while (running)
        {
            try
            {
                byte[] data = client.Receive(ref ep);
                if (data.Length < 4) continue;
                int w = data[0] | data[1] << 8;
                int h = data[2] | data[3] << 8;
                if (w <= 0 || h <= 0 || data.Length < 4 + w * h) continue;
                var grid = new byte[w * h];
                Buffer.BlockCopy(data, 4, grid, 0, w * h);
                lock (lockObj) { latest = grid; latestW = w; latestH = h; hasNew = true; }
                gotPacket = true;
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { break; }
        }
    }

    void Update()
    {
        if (gotPacket) { gotPacket = false; LastPacketTime = Time.realtimeSinceStartup; }
    }

    // Returns true only when a new frame arrived since the last call.
    public bool TryGetLatest(out byte[] grid, out int w, out int h)
    {
        lock (lockObj)
        {
            grid = latest; w = latestW; h = latestH;
            bool isNew = hasNew && grid != null;
            hasNew = false;
            return isNew;
        }
    }

    void OnDisable()
    {
        running = false;
        client?.Close();
        client = null;
        thread?.Join(200);
        thread = null;
    }
}
