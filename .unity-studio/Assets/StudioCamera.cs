using UnityEngine;
using UnityEngine.Scripting;

[RequireComponent(typeof(Camera))]
public sealed class StudioCamera : MonoBehaviour
{
    public const float ImageAspect = 1672f / 941f;
    private const float MotionSeconds = 0.68f;

    private Camera studioCamera;
    private Vector3 initialPosition;
    private Vector3 startPosition;
    private Vector3 targetPosition;
    private float startSize;
    private float targetSize;
    private float elapsed = MotionSeconds;

    private void Awake()
    {
        studioCamera = GetComponent<Camera>();
        initialPosition = transform.position;
    }

    [Preserve]
    public void SetView(string request)
    {
        string[] arguments = request.Split(':');
        float zoom = 1f;
        Vector2 anchor = new Vector2(0.5f, 0.5f);

        switch (arguments[0])
        {
            case "honey":
                zoom = 1.8f;
                anchor = new Vector2(1f, 0.35f);
                break;
            case "legal":
                zoom = 1.55f;
                anchor = new Vector2(0.66f, 0.46f);
                break;
        }

        float focus = 1f - 1f / zoom;
        targetPosition = initialPosition + new Vector3((anchor.x - 0.5f) * ImageAspect, 0.5f - anchor.y, 0f) * focus;
        targetSize = 0.5f / zoom;
        startPosition = transform.position;
        startSize = studioCamera.orthographicSize;
        elapsed = arguments.Length > 1 && arguments[1] == "move" ? 0f : MotionSeconds;
        ApplyFrame();
    }

    private void Update()
    {
        if (elapsed >= MotionSeconds)
            return;

        elapsed = Mathf.Min(elapsed + Time.unscaledDeltaTime, MotionSeconds);
        ApplyFrame();
    }

    private void ApplyFrame()
    {
        float position = Mathf.SmoothStep(0f, 1f, elapsed / MotionSeconds);
        transform.position = Vector3.Lerp(startPosition, targetPosition, position);
        studioCamera.orthographicSize = Mathf.Lerp(startSize, targetSize, position);
    }
}
