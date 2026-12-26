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
    public float activeDistance = 11f;
    public float checkEvery = 0.25f;

    float m_Next;

    void Start()
    {
        if (pictureCamera != null) pictureCamera.enabled = false;
    }

    void Update()
    {
        if (pictureCamera == null || window == null || Time.time < m_Next) return;
        m_Next = Time.time + checkEvery;
        var cam = Camera.main;
        bool on = false;
        if (cam != null)
        {
            Vector3 to = window.position - cam.transform.position;
            float d = to.magnitude;
            on = d < activeDistance && (d < 2.5f || Vector3.Dot(cam.transform.forward, to / Mathf.Max(0.01f, d)) > 0.25f);
        }
        if (pictureCamera.enabled != on) pictureCamera.enabled = on;
    }
}
