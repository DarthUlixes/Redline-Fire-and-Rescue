using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Play Mode proof: correct A extinguish, wrong agent on B, nozzle switch, hydrant refill, heat/O2.
/// </summary>
public class GreyboxFireCombatProofDriver : MonoBehaviour
{
    public const string FlagPath = "Library/RedlineFireCombatCapture.flag";
    public const string DonePath = "Library/RedlineFireCombatCaptureDone.txt";

    public const string MediaDir =
        @"C:\Users\jesus\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-b2b4bd44-d22e-44df-b0ae-8be660c85771\files\media\greybox-fire-combat";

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
        yield return new WaitForSecondsRealtime(0.5f);

        var playerGo = GameObject.Find("Firefighter");
        if (playerGo == null)
        {
            WriteStatus("fail: no firefighter");
            yield break;
        }

        var move = playerGo.GetComponent<FirefighterController>();
        var combat = playerGo.GetComponent<FirefighterCombatController>();
        var eq = playerGo.GetComponent<EquipmentSystem>();
        var nozzle = playerGo.GetComponent<NozzleSystem>();
        var heat = playerGo.GetComponent<HeatSystem>();
        var o2 = playerGo.GetComponent<OxygenSystem>();
        var rb = move.Body;
        var cam = Camera.main;
        if (cam != null) cam.orthographicSize = 6f;

        var fireA = GameObject.Find("Fire_ClassA")?.GetComponent<FireSource>();
        var fireB = GameObject.Find("Fire_ClassB")?.GetComponent<FireSource>();
        var truck = combat.Truck;

        Debug.Log("[Redline] Fire combat proof driver running.");

        // --- 01: Approach Class A, hose straight, extinguish ---
        Place(rb, new Vector2(6.6f, 1.0f));
        yield return Settle(move);
        eq.Select(ToolKind.Hose);
        nozzle.SetMode(NozzleMode.Straight);
        eq.SetDemoInput(0, true);
        nozzle.SetDemoMode(NozzleMode.Straight);
        float tEnd = Time.realtimeSinceStartup + 4.5f;
        while (Time.realtimeSinceStartup < tEnd && fireA != null && !fireA.IsExtinguished)
        {
            move.SetDemoInput(0.15f, 0f, false, false);
            eq.SetDemoInput(0, true);
            SnapCamera(playerGo.transform);
            yield return null;
        }
        SnapCamera(playerGo.transform);
        yield return SaveShot("01_correct_A_hose.png");
        eq.SetDemoInput(0, false);

        // --- 02: Wrong agent — hose water on Class B (start below max so growth shows) ---
        if (truck != null) truck.SetLiters(300f);
        Place(rb, new Vector2(12.2f, 1.0f));
        yield return Settle(move);
        float bBefore = fireB != null ? fireB.Intensity : 70f;
        eq.Select(ToolKind.Hose);
        nozzle.SetDemoMode(NozzleMode.Straight);
        eq.SetDemoInput(0, true);
        tEnd = Time.realtimeSinceStartup + 2.2f;
        while (Time.realtimeSinceStartup < tEnd)
        {
            move.SetDemoInput(0.2f, 0f, false, false);
            eq.SetDemoInput(0, true);
            SnapCamera(playerGo.transform);
            yield return null;
        }
        SnapCamera(playerGo.transform);
        yield return SaveShot("02_wrong_agent_B_water.png");
        eq.SetDemoInput(0, false);
        Debug.Log($"[Redline] Class B intensity before={bBefore:0} after={(fireB != null ? fireB.Intensity : -1):0} feedback={combat.LastFeedback}");

        // --- 03: Nozzle switch fog near fire (heat protection cue) ---
        Place(rb, new Vector2(12.4f, 1.0f));
        yield return Settle(move);
        nozzle.SetDemoMode(NozzleMode.Fog);
        eq.SetDemoInput(0, true);
        tEnd = Time.realtimeSinceStartup + 1.5f;
        while (Time.realtimeSinceStartup < tEnd)
        {
            move.SetDemoInput(0.05f, 0f, false, false);
            eq.SetDemoInput(0, true);
            nozzle.SetDemoMode(NozzleMode.Fog);
            SnapCamera(playerGo.transform);
            yield return null;
        }
        SnapCamera(playerGo.transform);
        yield return SaveShot("03_nozzle_fog.png");
        eq.SetDemoInput(0, false);

        // --- 04: Drain tank a bit then hydrant refill SUPPLYING ---
        if (truck != null)
            truck.SetLiters(80f);
        Place(rb, new Vector2(3.5f, 1.0f));
        yield return Settle(move);
        combat.SetDemoInteract(true);
        move.SetDemoInput(0f, 0f, false, false);
        tEnd = Time.realtimeSinceStartup + 2.2f;
        while (Time.realtimeSinceStartup < tEnd)
        {
            combat.SetDemoInteract(true);
            SnapCamera(playerGo.transform);
            yield return null;
        }
        SnapCamera(playerGo.transform);
        yield return SaveShot("04_hydrant_supplying.png");
        combat.SetDemoInteract(false);

        // --- 05: Heat / O2 near intense fire (stand in Class C heat without fog) ---
        heat.ResetHeat();
        o2.ResetOxygen(55f);
        Place(rb, new Vector2(18.2f, 1.0f)); // inside Class C heat radius
        yield return Settle(move);
        eq.SetDemoInput(null, false);
        nozzle.SetDemoMode(NozzleMode.Straight);
        tEnd = Time.realtimeSinceStartup + 3.2f;
        while (Time.realtimeSinceStartup < tEnd)
        {
            move.SetDemoInput(0f, 0f, false, false);
            SnapCamera(playerGo.transform);
            yield return null;
        }
        SnapCamera(playerGo.transform);
        yield return SaveShot("05_heat_o2_stress.png");
        Debug.Log($"[Redline] Heat={heat.Heat:0} O2={o2.Oxygen:0} feedback={combat.LastFeedback}");

        move.ClearDemoInput();
        eq.ClearDemoInput();
        nozzle.ClearDemoInput();
        combat.ClearDemoInteract();

        WriteStatus("ok");
        File.WriteAllText(DonePath, System.DateTime.Now.ToString("o"));
        Debug.Log("[Redline] Fire combat proof finished.");

#if UNITY_EDITOR
        yield return new WaitForSecondsRealtime(0.35f);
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
        cam.transform.position = new Vector3(
            Mathf.Clamp(target.position.x, 4f, 20f),
            2.6f,
            -10f);
    }

    static IEnumerator Settle(FirefighterController player)
    {
        float end = Time.realtimeSinceStartup + 0.4f;
        while (Time.realtimeSinceStartup < end)
        {
            player.SetDemoInput(0f, 0f, false, false);
            yield return null;
        }
    }

    /// <summary>
    /// Full Game-view grab (includes OnGUI HUD). Camera.Render alone skips IMGUI.
    /// </summary>
    static IEnumerator SaveShot(string fileName)
    {
        string path = Path.Combine(MediaDir, fileName);
        yield return new WaitForEndOfFrame();
        try
        {
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex == null)
            {
                // Fallback: camera RT only (no HUD)
                var cam = Camera.main;
                if (cam == null) throw new System.Exception("no main camera");
                int w = 1280;
                int h = 720;
                var rt = new RenderTexture(w, h, 24);
                var prev = cam.targetTexture;
                var prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                cam.targetTexture = prev;
                RenderTexture.active = prevActive;
                Object.Destroy(rt);
            }

            byte[] bytes = tex.EncodeToPNG();
            if (bytes == null || bytes.Length == 0)
                bytes = EncodeBmp(tex);
            File.WriteAllBytes(path, bytes);
            Object.Destroy(tex);
            Debug.Log("[Redline] Screenshot → " + path);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Redline] Capture failed: " + ex.Message);
            WriteStatus("fail: " + ex.Message);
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
        data[26] = 1; data[28] = 24;
        WriteInt(data, 34, imageSize);
        for (int y = 0; y < h; y++)
        {
            int row = 54 + y * rowStride;
            for (int x = 0; x < w; x++)
            {
                var c = pixels[y * w + x];
                int i = row + x * 3;
                data[i] = c.b; data[i + 1] = c.g; data[i + 2] = c.r;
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
