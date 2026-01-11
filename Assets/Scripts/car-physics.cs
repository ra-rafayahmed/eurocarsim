using UnityEngine;

public class CarController : MonoBehaviour
{
    [System.Serializable]
    public class AxleInfo
    {
        public WheelCollider leftWheelCollider;
        public WheelCollider rightWheelCollider;
        public Transform leftWheelMesh;
        public Transform rightWheelMesh;
        public bool motor;
        public bool steering;
    }

    [Header("Axles")]
    public AxleInfo frontAxle = new AxleInfo();
    public AxleInfo rearAxle = new AxleInfo();

    [Header("Car Settings")]
    public float maxMotorTorque = 2000f;  // Balanced for no spin
    public float maxBrakeTorque = 3000f;
    public float maxSteerAngle = 30f;
    public float downforce = 50f;         // Moderate
    public float topSpeed = 200f;

    [Header("Damping")]
    public float linearDamping = 0.3f;    // Replaces old drag
    public float angularDamping = 4f;     // Replaces old angularDrag

    [Header("Traction Control")]
    public float tractionControl = 0.8f;

    private Rigidbody rb;
    private bool isGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        
        // Setup damping (new names)
        rb.linearDamping = linearDamping;
        rb.angularDamping = angularDamping;
        
        // Lower CoM
        rb.centerOfMass = new Vector3(0, -0.8f, 0);
        
        // Physics tweaks
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        
        // Axle defaults
        frontAxle.steering = true;
        rearAxle.motor = true;
    }

    void FixedUpdate()
    {
        // Ground check to prevent falling
        isGrounded = Physics.Raycast(transform.position, -Vector3.up, 1.5f);
        if (!isGrounded) return;  // Don't apply forces if flying

        float throttle = Input.GetAxis("Vertical");
        float steering = maxSteerAngle * Input.GetAxis("Horizontal");
        float brake = Input.GetKey(KeyCode.Space) ? maxBrakeTorque : 0f;

        float speed = rb.linearVelocity.magnitude;
        float speedKmh = speed * 3.6f;

        // Torque with curve
        float torqueFactor = 1f - (speedKmh / topSpeed);
        float torque = maxMotorTorque * throttle * torqueFactor;

        ApplyMotorTorque(rearAxle, torque);

        // Steering (less at high speed)
        float steerFactor = Mathf.Clamp01(1f - (speedKmh / 100f));
        frontAxle.leftWheelCollider.steerAngle = steering * steerFactor;
        frontAxle.rightWheelCollider.steerAngle = steering * steerFactor;

        // Brakes
        ApplyBrakeTorque(frontAxle, brake);
        ApplyBrakeTorque(rearAxle, brake);

        // Downforce only when grounded
        if (isGrounded)
        {
            rb.AddForce(-transform.up * downforce * speed);
        }

        // Air drag (manual quadratic)
        Vector3 dragForce = -rb.linearVelocity.normalized * speed * speed * 0.005f;
        rb.AddForce(dragForce);

        // Update wheels
        UpdateWheelVisual(frontAxle.leftWheelCollider, frontAxle.leftWheelMesh);
        UpdateWheelVisual(frontAxle.rightWheelCollider, frontAxle.rightWheelMesh);
        UpdateWheelVisual(rearAxle.leftWheelCollider, rearAxle.leftWheelMesh);
        UpdateWheelVisual(rearAxle.rightWheelCollider, rearAxle.rightWheelMesh);
    }

    private void ApplyMotorTorque(AxleInfo axle, float torque)
    {
        if (!axle.motor) return;

        // Improved TC to stop spins
        WheelHit hitL, hitR;
        float gripL = axle.leftWheelCollider.GetGroundHit(out hitL) ? 1f - hitL.forwardSlip : 0f;
        float gripR = axle.rightWheelCollider.GetGroundHit(out hitR) ? 1f - hitR.forwardSlip : 0f;
        float grip = Mathf.Min(gripL, gripR);

        float adjustedTorque = torque * Mathf.Lerp(0.5f, 1f, grip * tractionControl);

        axle.leftWheelCollider.motorTorque = adjustedTorque;
        axle.rightWheelCollider.motorTorque = adjustedTorque;
    }

    private void ApplyBrakeTorque(AxleInfo axle, float brake)
    {
        axle.leftWheelCollider.brakeTorque = brake;
        axle.rightWheelCollider.brakeTorque = brake;
    }

    private void UpdateWheelVisual(WheelCollider collider, Transform mesh)
    {
        if (mesh == null) return;
        collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        mesh.position = pos;
        mesh.rotation = rot;
    }
}