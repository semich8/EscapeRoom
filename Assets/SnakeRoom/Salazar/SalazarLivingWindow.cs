using UnityEngine;

/// <summary>
/// The enchanted window in the treasure room: a gold-framed "living picture" that shows a night view of a castle on a lake. The picture is made by
/// a small separate camera that looks at a tiny miniature world (far above the room, so nothing else is in its view) and draws into a
/// small RenderTexture (512 x 384). An Animator plays a looping Animation Clip that slowly flies the camera over the lake and moves the clouds.
/// To keep the headset fast the picture camera is switched on ONLY while the player is near the window and looking roughly at it
/// (when it is off, the picture simply stays on the last frame).
/// </summary>
public class SalazarLivingWindow : MonoBehaviour
{
    public Camera pictureCamera;
    public Transform window;                  // the picture's surface
    public float activeDistance = 16f;
    public float checkEvery = 0.25f;

    float m_Next, m_ForceUntil;
    bool m_Logged;

    void Start()
    {
        if (pictureCamera == null) return;
        // make sure the picture camera really draws into the picture's texture, even if a reference was lost
        var tex = pictureCamera.targetTexture;
        if (tex != null && window != null)
        {
            var r = window.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseMap") && r.sharedMaterial.GetTexture("_BaseMap") != tex)
                r.sharedMaterial.SetTexture("_BaseMap", tex);
        }
        if (tex != null && !tex.IsCreated()) tex.Create();
        pictureCamera.enabled = true;                      // the first pictures are always drawn, so the window is never an empty rectangle
        m_ForceUntil = Time.time + 2.0f;
    }

    void Update()
    {
        if (pictureCamera == null || window == null || Time.time < m_Next) return;
        m_Next = Time.time + checkEvery;
        var cam = Camera.main;
        bool on = Time.time < m_ForceUntil;
        if (cam != null && !on)
        {
            // V6: the picture is drawn whenever the player is in the treasure room or within 'activeDistance' of the window (no "looking at it" test:
            // that test could leave the picture undrawn = a grey rectangle). The camera is tiny (512 x 384, unlit shapes, no shadows), so it is cheap.
            float d = Vector3.Distance(window.position, cam.transform.position);
            on = d < activeDistance;
            if (on && !pictureCamera.enabled) m_ForceUntil = Time.time + 1.0f;          // a new start always draws for at least a second
        }
        if (pictureCamera.enabled != on)
        {
            pictureCamera.enabled = on;
            if (on && !m_Logged) { m_Logged = true; Debug.Log("[Salazar] The living window's picture camera is drawing (it is switched off when nobody looks)."); }
        }
    }
}
