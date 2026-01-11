using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;                // Car root
    public Vector3 offset = new Vector3(0f, 3f, -8f);  // Tweak height/distance
    public float smoothTime = 0.3f;         // Lower = snappier
    public float rotationSmoothTime = 0.15f;

    [Header("Collision")]
    public LayerMask obstacleMask = -1;
    public float minDistance = 2f;

    [Header("FOV")]
    public float normalFOV = 60f;
    public float maxFOV = 80f;

    private Vector3 velocity = Vector3.zero;
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (!target) return;

        // Desired position behind car using FORWARD direction
        Vector3 desiredPosition = target.position + target.TransformDirection(offset);

        // Collision avoidance
        Vector3 direction = (desiredPosition - target.position).normalized;
        RaycastHit hit;
        if (Physics.Raycast(target.position, direction, out hit, offset.magnitude + 1f, obstacleMask))
        {
            desiredPosition = target.position + direction * Mathf.Max(hit.distance - 0.5f, minDistance);
        }

        // Smooth position
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);

        // Smooth rotation to look at car (slightly ahead for better feel)
        Vector3 lookPoint = target.position + target.up * 1.5f;
        Quaternion targetRotation = Quaternion.LookRotation(lookPoint - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime / rotationSmoothTime);

        // Speed-based FOV
        float speed = target.GetComponent<Rigidbody>().linearVelocity.magnitude * 3.6f;
        cam.fieldOfView = Mathf.Lerp(normalFOV, maxFOV, speed / 200f);
    }
}