using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Runtime proof driver. When Library/RedlineRunCapture.flag exists,
/// drives FirefighterController and writes screenshots for each move type.
/// </summary>
public class GreyboxProofDriver : MonoBehaviour
{
    public const string FlagPath = "Library/RedlineRunCapture.flag";
    public const string DonePath = "Library/RedlineCaptureDone.txt";

    public const string MediaDir =
        @"C:\Users\jesus\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-b2b4bd44-d22e-44df-b0ae-8be660c85771\files\media\greybox-movement";

    [SerializeField] bool forceRunInEditor;

    void Start()
    {
        bool shouldRun = forceRunInEditor || File.Exists(FlagPath);
        if (!shouldRun)
            return;

        if (File.Exists(FlagPath))
            File.Delete(FlagPath);

        Directory.CreateDirectory(MediaDir);
        StartCoroutine(RunProof());
    }

    IEnumerator RunProof()
    {
        yield return null;
        yield return new WaitForSecondsRealtime(0.4f);

        var playerGo = GameObject.Find("Firefighter");
        if (playerGo == null)
        {
            WriteStatus("fail: no firefighter");
            yield break;
        }

        var player = playerGo.GetComponent<FirefighterController>();
        var rb = player.Body;
        var cam = Camera.main;
        if (cam != null)
            cam.orthographicSize = 7f;

        Debug.Log("[Redline] Proof driver running.");

        // --- Walk ---
        Place(rb, new Vector2(1.5f, 1.0f));
        yield return Settle(player);
        yield return Hold(player, 1.0f, moveX: 1f);
        SnapCamera(playerGo.transform);
        SaveShot("01_walk.png");

        // --- Jump: disable controller briefly so Update cannot clobber velocity ---
        Place(rb, new Vector2(7.2f, 0.95f));
        yield return Settle(player);
        var follow = cam != null ? cam.GetComponent<CameraFollow2D>() : null;
        if (follow != null) follow.enabled = false;
        if (cam != null)
            cam.transform.position = new Vector3(7.2f, 3.2f, -10f);

        player.enabled = false;
        rb.gravityScale = 3.2f;
        rb.velocity = new Vector2(0f, 7.0f);

        for (int i = 0; i < 12; i++)
            yield return new WaitForFixedUpdate();

        if (cam != null)
            cam.transform.position = new Vector3(7.2f, 3.2f, -10f);
        SaveShot("02_jump.png");
        player.enabled = true;
        if (follow != null) follow.enabled = true;
        yield return Settle(player);

        // --- Crouch in crawl space ---
        Place(rb, new Vector2(14.5f, 0.9f));
        yield return Settle(player);
        yield return Hold(player, 0.9f, moveX: 0.5f, crouch: true);
        SnapCamera(playerGo.transform);
        SaveShot("03_crouch_crawl.png");
        player.SetDemoInput(0f, 0f, false, false);
        yield return null;

        // --- Climb on ground ladder ---
        var ladder = GameObject.Find("Ladder_Ground");
        float ladderX = ladder != null ? ladder.transform.position.x : 9f;
        Place(rb, new Vector2(ladderX, 1.2f));
        rb.gravityScale = 0f;
        yield return null;
        yield return Hold(player, 1.3f, moveY: 1f);
        SnapCamera(playerGo.transform);
        SaveShot("04_climb.png");

        // --- Upper floor ---
        yield return Hold(player, 1.2f, moveY: 1f);
        Place(rb, new Vector2(11.5f, 5.4f));
        rb.gravityScale = 3.2f;
        yield return Settle(player);
        yield return Hold(player, 0.5f, moveX: 0.4f);
        SnapCamera(playerGo.transform);
        SaveShot("05_upper_floor.png");

        player.ClearDemoInput();
        WriteStatus("ok");
        File.WriteAllText(DonePath, System.DateTime.Now.ToString("o"));
        Debug.Log("[Redline] Proof driver finished.");

#if UNITY_EDITOR
        yield return new WaitForSecondsRealtime(0.3f);
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    static void Place(Rigidbody2D rb, Vector2 pos)
    {
        rb.velocity = Vector2.zero;
        rb.position = pos;
        rb.transform.position = new Vector3(pos.x, pos.y, 0f);
    }

    static void SnapCamera(Transform target)
    {
        var cam = Camera.main;
        if (cam == null || target == null) return;
        var p = cam.transform.position;
        p.x = Mathf.Clamp(target.position.x, 2f, 20f);
        p.y = Mathf.Clamp(target.position.y + 1.2f, 2f, 11f);
        p.z = -10f;
        cam.transform.position = p;
    }

    static IEnumerator Settle(FirefighterController player)
    {
        float end = Time.realtimeSinceStartup + 0.45f;
        while (Time.realtimeSinceStartup < end)
        {
            player.SetDemoInput(0f, 0f, false, false);
            yield return null;
        }
    }

    static IEnumerator Hold(FirefighterController player, float seconds, float moveX = 0f, float moveY = 0f, bool crouch = false)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
        {
            player.SetDemoInput(moveX, moveY, false, crouch);
            yield return null;
        }
        player.SetDemoInput(0f, 0f, false, crouch);
    }

    static void SaveShot(string fileName)
    {
        string path = Path.Combine(MediaDir, fileName);
        try
        {
            var cam = Camera.main;
            if (cam == null)
                throw new System.Exception("no main camera");

            int w = 1280;
            int h = 720;
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = prevActive;
            Object.Destroy(rt);

            byte[] bmp = EncodeBmp(tex);
            File.WriteAllBytes(path, bmp);
            Object.Destroy(tex);
            Debug.Log("[Redline] Screenshot → " + path);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Redline] Camera capture failed (" + ex.Message + ")");
            WriteStatus("fail: capture " + ex.Message);
        }
    }

    static byte[] EncodeBmp(Texture2D tex)
    {
        int w = tex.width;
        int h = tex.height;
        var pixels = tex.GetPixels32();
        int rowStride = ((w * 3 + 3) / 4) * 4;
        int imageSize = rowStride * h;
        int fileSize = 54 + imageSize;
        var data = new byte[fileSize];

        data[0] = (byte)'B'; data[1] = (byte)'M';
        WriteInt(data, 2, fileSize);
        WriteInt(data, 10, 54);
        WriteInt(data, 14, 40);
        WriteInt(data, 18, w);
        WriteInt(data, 22, h);
        data[26] = 1; data[27] = 0;
        data[28] = 24; data[29] = 0;
        WriteInt(data, 34, imageSize);

        for (int y = 0; y < h; y++)
        {
            int row = 54 + y * rowStride;
            for (int x = 0; x < w; x++)
            {
                var c = pixels[y * w + x];
                int i = row + x * 3;
                data[i] = c.b;
                data[i + 1] = c.g;
                data[i + 2] = c.r;
            }
        }
        return data;
    }

    static void WriteInt(byte[] data, int offset, int value)
    {
        data[offset] = (byte)(value & 0xff);
        data[offset + 1] = (byte)((value >> 8) & 0xff);
        data[offset + 2] = (byte)((value >> 16) & 0xff);
        data[offset + 3] = (byte)((value >> 24) & 0xff);
    }

    static void WriteStatus(string status)
    {
        Directory.CreateDirectory(MediaDir);
        File.WriteAllText(
            Path.Combine(MediaDir, "capture-status.txt"),
            status + " " + System.DateTime.Now.ToString("o"));
    }
}
