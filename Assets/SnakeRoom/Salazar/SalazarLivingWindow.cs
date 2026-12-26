using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The enchanted window in the treasure room: a gold-framed "living picture" that shows a night view of a castle on a lake. The picture is made by
/// a small separate camera that looks at a tiny miniature world (built 1:50, far above the room, so nothing else is in its view) and draws into a
/// small RenderTexture (512 x 384). An Animator plays a looping Animation Clip that slowly flies the CAMERA over the lake and moves the clouds.
///
/// V7 (root cause of the grey rectangle): the scene's exponential fog (density 0.1) swallowed the miniature, which used to stand 110-170 m away from the
/// picture camera, so the picture was only the fog colour. Fixes: the miniature is 1:50 now; fog is switched off while this camera draws; the RenderTexture and the
/// picture material are made at run time (so no lost asset reference or wrong colour space can leave it empty); and a diagnostic line in the Console reports
/// the real state of the camera, the texture and the centre pixel of the picture.
/// To keep the headset fast the picture camera is on only while the player is within "activeDistance" of the window.
/// </summary>
public class SalazarLivingWindow : MonoBehaviour
{
    public Camera pictureCamera;
    public Transform window;                  // the picture's surface
    public float activeDistance = 16f;
    public float checkEvery = 0.25f;

    RenderTexture m_Texture;
    Material m_Material;
    float m_Next, m_ForceUntil, m_DiagAt = -1f, m_NextDiag;
    bool m_Logged, m_FogWas;
    Vector3 m_LastCamPos;
    float m_Moved;

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBegin;
        RenderPipelineManager.endCameraRendering += OnEnd;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBegin;
        RenderPipelineManager.endCameraRendering -= OnEnd;
    }

    void OnDestroy()
    {
        if (m_Texture != null) { m_Texture.Release(); Destroy(m_Texture); }
        if (m_Material != null) Destroy(m_Material);
    }

    void OnBegin(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam != pictureCamera) return;
        m_FogWas = RenderSettings.fog;
        RenderSettings.fog = false;
    }

    void OnEnd(ScriptableRenderContext ctx, Camera cam)
    {
        if (cam != pictureCamera) return;
        RenderSettings.fog = m_FogWas;
    }

    void Start()
    {
        if (pictureCamera == null || window == null) { Debug.LogError("[Salazar] WINDOW: the picture camera or the window surface is not set."); return; }
        // V14: an enchanted painting (one shader, one texture). The second camera and its miniature world are switched off: a big saving on Quest 2.
        var paint = SnakeRoomV13Art.I != null ? SnakeRoomV13Art.I.T("Painting") : null;
        var pr = window.GetComponent<Renderer>();
        if (paint != null && pr != null)
        {
            pr.sharedMaterial = paint; pictureCamera.enabled = false;
            var an = pictureCamera.GetComponentInParent<Animator>(); if (an != null) an.gameObject.SetActive(false); else pictureCamera.gameObject.SetActive(false);
            enabled = false; return;
        }
        // a fresh RenderTexture and a private copy of the surface material, both made now
        m_Texture = new RenderTexture(512, 384, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Salazar_WindowView_Runtime", antiAliasing = 1, useMipMap = false, autoGenerateMips = false };
        m_Texture.Create();
        pictureCamera.targetTexture = m_Texture;
        var r = window.GetComponent<Renderer>();
        if (r != null && r.sharedMaterial != null)
        {
            m_Material = new Material(r.sharedMaterial) { name = "Salazar_WindowSurface_Runtime" };
            if (m_Material.HasProperty("_BaseMap")) m_Material.SetTexture("_BaseMap", m_Texture);
            if (m_Material.HasProperty("_MainTex")) m_Material.SetTexture("_MainTex", m_Texture);
            if (m_Material.HasProperty("_BaseColor")) m_Material.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = m_Material;
        }
        else Debug.LogError("[Salazar] WINDOW: the picture surface has no Renderer / material.");
        pictureCamera.enabled = true;                      // the first pictures are always drawn, so the window is never an empty rectangle
        m_ForceUntil = Time.time + 2.0f;
        m_DiagAt = Time.time + 1.2f;                       // one diagnostic reading shortly after the first drawing
        m_LastCamPos = pictureCamera.transform.position;
        Debug.Log("[Salazar] WINDOW: start. Pipeline=" + (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "built-in") + ", fog in the scene=" + RenderSettings.fog
                  + " (density " + RenderSettings.fogDensity.ToString("0.00") + "; the picture camera draws without fog), texture " + m_Texture.width + "x" + m_Texture.height + ".");
    }

    void Update()
    {
        if (pictureCamera == null || window == null) return;
        if (m_DiagAt > 0f && Time.time >= m_DiagAt) { m_DiagAt = -1f; Diagnose("first drawing"); }
        else if (m_NextDiag > 0f && Time.time >= m_NextDiag && pictureCamera.enabled) { m_NextDiag = Time.time + 20f; Diagnose("periodic"); }
        if (Time.time < m_Next) return;
        m_Next = Time.time + checkEvery;
        var cam = Camera.main;
        bool on = Time.time < m_ForceUntil;
        if (cam != null && !on)
        {
            // the picture is drawn whenever the player is within 'activeDistance' of the window (no "looking at it" test). The camera is tiny, so it is cheap.
            float d = Vector3.Distance(window.position, cam.transform.position);
            on = d < activeDistance;
            if (on && !pictureCamera.enabled) m_ForceUntil = Time.time + 1.0f;          // a new start always draws for at least a second
        }
        if (pictureCamera.enabled != on)
        {
            pictureCamera.enabled = on;
            if (on && !m_Logged) { m_Logged = true; m_NextDiag = Time.time + 20f; Debug.Log("[Salazar] WINDOW: the picture camera is drawing (it is switched off when nobody is near)."); }
        }
        // is the animation really moving the camera? (the clip flies it about 0.6 m in the 1:50 world)
        float moved = (pictureCamera.transform.position - m_LastCamPos).magnitude;
        m_Moved = Mathf.Max(m_Moved, moved);
    }

    /// <summary>One log line that tells what is really going on (send it if the window is still not right).</summary>
    void Diagnose(string why)
    {
        var tex = pictureCamera.targetTexture;
        string pixel = "n/a";
        if (tex != null && tex.IsCreated())
        {
            var prev = RenderTexture.active;
            RenderTexture.active = tex;
            var one = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            one.ReadPixels(new Rect(tex.width * 0.5f, tex.height * 0.35f, 1, 1), 0, 0);
            var c = one.GetPixel(0, 0);
            Destroy(one);
            RenderTexture.active = prev;
            pixel = ((int)(c.r * 255)) + "," + ((int)(c.g * 255)) + "," + ((int)(c.b * 255));
        }
        var anim = pictureCamera.GetComponentInParent<Animator>();
        var r = window.GetComponent<Renderer>();
        Texture shown = r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap") ? r.sharedMaterial.GetTexture("_BaseMap") : null;
        Debug.Log("[Salazar] WINDOW DIAG (" + why + "): camera enabled=" + pictureCamera.enabled + ", targetTexture=" + (tex != null ? tex.name : "NONE") + " created=" + (tex != null && tex.IsCreated())
                  + ", surface shows the same texture=" + (shown == tex) + ", centre pixel RGB=" + pixel + " (fog colour would be 51,60,77), camera at " + pictureCamera.transform.position.ToString("0.00")
                  + " rot " + pictureCamera.transform.eulerAngles.ToString("0") + ", cullingMask=" + pictureCamera.cullingMask + ", far=" + pictureCamera.farClipPlane
                  + ", animator=" + (anim != null ? (anim.enabled ? "on" : "OFF") + " state-time " + anim.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("0.00") : "MISSING") + ", camera moved so far " + m_Moved.ToString("0.000") + " m.");
        m_LastCamPos = pictureCamera.transform.position;
        m_Moved = 0f;
    }
}
