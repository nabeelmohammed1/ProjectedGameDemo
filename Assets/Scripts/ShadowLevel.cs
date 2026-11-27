using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem;

// Turns the shadow grid into solid Tilemap cells (1 cell = 1 world unit).
public class ShadowLevel : MonoBehaviour
{
    public ShadowGridReceiver receiver;
    public Tilemap tilemap;
    public TileBase solidTile;
    [Tooltip("A cell must change for this many frames in a row before it flips (reduces flicker).")]
    public int framesToChange = 2;
    [Tooltip("Press F (or gamepad Y/Triangle) to freeze/unfreeze the current shadows as a fixed level.")]
    public bool frozen;
    public bool fitCameraToGrid = true;
    [Tooltip("Show a small status line (packets, frozen) in the corner. Uses pale text so the webcam ignores it.")]
    public bool showStatus = true;

    public int Width { get; private set; }
    public int Height { get; private set; }

    bool[] solid;
    int[] counter;

    void Update()
    {
        bool toggle = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
                      (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
        if (toggle) frozen = !frozen;

        if (receiver == null || tilemap == null) return;
        if (!receiver.TryGetLatest(out byte[] g, out int w, out int h) || frozen) return;

        if (w != Width || h != Height)
        {
            Width = w; Height = h;
            solid = new bool[w * h];
            counter = new int[w * h];
            tilemap.ClearAllTiles();
            if (fitCameraToGrid) FitCamera();
        }

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int i = y * w + x;
            bool want = g[i] != 0;
            if (want == solid[i]) { counter[i] = 0; continue; }
            if (++counter[i] >= framesToChange)
            {
                solid[i] = want;
                counter[i] = 0;
                // grid row 0 is the top; tilemap y goes up
                tilemap.SetTile(new Vector3Int(x, h - 1 - y, 0), want ? solidTile : null);
            }
        }
    }

    public bool IsSolidAt(Vector2 worldPos)
    {
        if (solid == null) return false;
        Vector3Int c = tilemap.WorldToCell(worldPos);
        int x = c.x, y = Height - 1 - c.y;
        if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
        return solid[y * Width + x];
    }

    void FitCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.orthographic = true;
        cam.orthographicSize = Height / 2f;
        cam.transform.position = new Vector3(Width / 2f, Height / 2f, -10f);
    }

    GUIStyle style;

    void OnGUI()
    {
        if (!showStatus) return;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, normal = { textColor = new Color(0.7f, 0.8f, 1f) } };
        string link = receiver == null ? "no receiver"
            : receiver.LastPacketTime < 0 ? "waiting for TouchDesigner (UDP " + receiver.port + ")"
            : Time.realtimeSinceStartup - receiver.LastPacketTime > 1f ? "no packets for " +
              (Time.realtimeSinceStartup - receiver.LastPacketTime).ToString("0") + "s"
            : $"live {Width}x{Height}";
        GUI.Label(new Rect(8, 4, 600, 24), link + (frozen ? "  |  FROZEN (F)" : ""), style);
    }
}
