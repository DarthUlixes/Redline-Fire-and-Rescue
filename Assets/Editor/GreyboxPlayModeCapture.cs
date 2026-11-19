using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Enters Play Mode, drives walk/jump/crouch/climb, writes proof screenshots.
/// Menu: Redline → Capture Greybox Movement Proof
/// CLI: -executeMethod GreyboxPlayModeCapture.CaptureFromCommandLine
/// </summary>
public static class GreyboxPlayModeCapture
{
    public const string MediaDir =
        @"C:\Users\jesus\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-b2b4bd44-d22e-44df-b0ae-8be660c85771\files\media\greybox-movement";

    const string ScenePath = "Assets/Scenes/GreyboxMovement.unity";
    static bool s_Running;
    static bool s_QuitWhenDone;

    [MenuItem("Redline/Capture Greybox Movement Proof")]
    public static void Capture()
    {
        StartCapture(quitWhenDone: false);
    }

    public static void CaptureFromCommandLine()
    {
        StartCapture(quitWhenDone: true);
    }

    static void StartCapture(bool quitWhenDone)
    {
        if (s_Running)
        {
            Debug.LogWarning("[Redline] Capture already running.");
            return;
        }

        Directory.CreateDirectory(MediaDir);
        s_QuitWhenDone = quitWhenDone;
        s_Running = true;

        if (!File.Exists(ScenePath))
        {
            Debug.LogError("[Redline] Missing " + ScenePath);
            Finish(false);
            return;
        }

        EditorSceneManager.OpenScene(ScenePath);
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (sceneAsset != null)
            EditorSceneManager.playModeStartScene = sceneAsset;

        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.isPlaying = true;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            var runner = new GameObject("~GreyboxCaptureRunner").AddComponent<CaptureRunner>();
            Object.DontDestroyOnLoad(runner.gameObject);
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            s_Running = false;
            Debug.Log("[Redline] Capture session ended. Media → " + MediaDir);
            if (s_QuitWhenDone)
                EditorApplication.Exit(0);
        }
    }

    static void Finish(bool ok)
    {
        s_Running = false;
        File.WriteAllText(
            Path.Combine(MediaDir, "capture-status.txt"),
            (ok ? "ok" : "fail") + " " + System.DateTime.Now.ToString("o"));
        if (s_QuitWhenDone)
            EditorApplication.Exit(ok ? 0 : 1);
    }

    class CaptureRunner : MonoBehaviour
    {
        FirefighterController player;

        IEnumerator Start()
        {
            yield return null;
            yield return new WaitForSecondsRealtime(0.6f);

            var playerGo = GameObject.Find("Firefighter");
            if (playerGo == null)
            {
                Debug.LogError("[Redline] Firefighter not found.");
                WriteStatus("fail: no firefighter");
                EditorApplication.isPlaying = false;
                yield break;
            }

            player = playerGo.GetComponent<FirefighterController>();

            yield return Hold(1.15f, moveX: 1f);
            SaveShot("01_walk.png");

            player.SetDemoInput(0.35f, 0f, jumpPressed: true, crouchHeld: false);
            yield return null;
            yield return Hold(0.4f, moveX: 0.35f);
            SaveShot("02_jump.png");

            float groundWait = Time.realtimeSinceStartup + 2.5f;
            while (!player.IsGrounded && Time.realtimeSinceStartup < groundWait)
            {
                player.SetDemoInput(0f, 0f, false, false);
                yield return null;
            }
            yield return Hold(0.25f, 0f);

            yield return MoveToX(15.0f, 5.5f);
            yield return Hold(1.5f, moveX: 0.7f, crouch: true);
            SaveShot("03_crouch_crawl.png");
            yield return Hold(0.2f, 0f);

            yield return MoveToX(9.0f, 6f);
            yield return Hold(0.1f, 0f);
            yield return Hold(2.1f, moveY: 1f);
            SaveShot("04_climb.png");
            yield return Hold(1.0f, moveY: 1f);
            yield return Hold(0.25f, 0f);
            SaveShot("05_upper_floor.png");

            player.ClearDemoInput();
            WriteStatus("ok");
            yield return new WaitForSecondsRealtime(0.35f);
            EditorApplication.isPlaying = false;
        }

        IEnumerator Hold(float seconds, float moveX = 0f, float moveY = 0f, bool crouch = false)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                player.SetDemoInput(moveX, moveY, false, crouch);
                yield return null;
            }
            player.SetDemoInput(0f, 0f, false, crouch);
        }

        IEnumerator MoveToX(float targetX, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < end &&
                   Mathf.Abs(player.Body.position.x - targetX) > 0.3f)
            {
                float dir = Mathf.Sign(targetX - player.Body.position.x);
                player.SetDemoInput(dir, 0f, false, false);
                yield return null;
            }
            player.SetDemoInput(0f, 0f, false, false);
        }

        void SaveShot(string fileName)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[Redline] No camera for screenshot.");
                return;
            }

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

            string path = Path.Combine(MediaDir, fileName);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            Debug.Log("[Redline] Screenshot → " + path);
        }

        void WriteStatus(string status)
        {
            File.WriteAllText(
                Path.Combine(MediaDir, "capture-status.txt"),
                status + " " + System.DateTime.Now.ToString("o"));
        }
    }
}
