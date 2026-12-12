using UnityEngine;
using UnityEngine.Android;
using System.Collections;
using UnityEngine.InputSystem;

public class CharacterSensorsController : MonoBehaviour
{
  // Brujula
  private float rotationSpeed = 8f;
  private float landscapeLeftOffset = -90f;

  // Movimiento
  private float moveSpeed = 2f;
  private float deadZone = 0.1f;

  // Salto
  private float jumpThreshold = 1.6f;

  // GPS
  private float minLatitude = 28.4810f;
  private float maxLatitude = 28.4845f;
  private float minLongitude = -16.3235f;
  private float maxLongitude = -16.3195f;
  private float maxOutOfRangeSeconds = 5f;

  private CharacterController controller;
  private Animator animator;
  private float outOfRangeTimer = 0f;
  private bool isDead = false;

  private static readonly int MoveStateHash = Animator.StringToHash("MoveState");
  private static readonly int AttackHash = Animator.StringToHash("Attack");
  private static readonly int JumpHash = Animator.StringToHash("Jump");
  private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

  private void Awake()
  {
    controller = GetComponent<CharacterController>();
    animator = GetComponent<Animator>();
  }

  private void Start()
  {
    Screen.orientation = ScreenOrientation.LandscapeLeft;
    Input.location.Start();
    Input.compass.enabled = true;
    if (Accelerometer.current != null && !Accelerometer.current.enabled)
    {
      InputSystem.EnableDevice(Accelerometer.current);
    }
    animator.SetInteger(MoveStateHash, 0);
  }

  private void Update()
  {
    UpdateGpsGeofence();
    if (isDead) return;
    OrientToNorth();
    MoveWithAccelerometer();
    CheckAttackAndJump();
  }

  // Mira siempre hacia el norte 
  private void OrientToNorth() 
  {
    float heading = Input.compass.trueHeading;
    if (heading >= 0f)
    {
      float targetYaw = heading + landscapeLeftOffset;
        Quaternion targetRotation = Quaternion.Euler(0f, targetYaw, 0f);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }
  }

  // Se desplaza con velocidad proporcional a la inclinación del dispositivo
  private void MoveWithAccelerometer()
  {
    if (Accelerometer.current == null) return;
    Vector3 accel = Accelerometer.current.acceleration.ReadValue();

    float rawRight = accel.x;
    float rawForward = -accel.z; // Invertido por el sistema de coordenadas del sensor
    float rightInput = Mathf.Abs(rawRight) >= deadZone ? rawRight : 0f;
    float forwardInput = Mathf.Abs(rawForward) >= deadZone ? rawForward : 0f;

    Vector3 moveDir = (transform.right * rightInput) + (transform.forward * forwardInput);
    controller.Move(moveDir * moveSpeed * Time.deltaTime);
    UpdateMoveState(rightInput, forwardInput);
  }

  private void UpdateMoveState(float rightInput, float forwardInput)
  {
    int state = 0; // Idle

    bool forward = forwardInput > 0f;
    bool backward = forwardInput < 0f;
    bool right = rightInput > 0f;
    bool left = rightInput < 0f;
   
    if (forward && left) state = 5;       // RunForwardLeft
    else if (forward && right) state = 6; // RunForwardRight
    else if (forward) state = 1;          // RunForward
    else if (backward) state = 2;         // RunBackward
    else if (left) state = 3;             // RunLeft
    else if (right) state = 4;            // RunRight
    animator.SetInteger(MoveStateHash, state);
  }

  private void CheckAttackAndJump()
  {
    // Attack: al tocar la pantalla
    if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
    {
      animator.SetTrigger(AttackHash);
    }

    // Jump: pico brusco de aceleración vertical
    if (Accelerometer.current != null)
    {
      Vector3 accel = Accelerometer.current.acceleration.ReadValue();
      if (Mathf.Abs(accel.y) > jumpThreshold)
      {
        animator.SetTrigger(JumpHash);
      }
    }
  }

  private void UpdateGpsGeofence()
  {
    if (Input.location.status != LocationServiceStatus.Running)
      return;
    float lat = Input.location.lastData.latitude;
    float lon = Input.location.lastData.longitude;
    bool insideRange = lat >= minLatitude && lat <= maxLatitude &&
                       lon >= minLongitude && lon <= maxLongitude;
    if (insideRange)
    {
      outOfRangeTimer = 0f;
      if (isDead)
      {
        isDead = false;
        animator.SetBool(IsDeadHash, false);
        animator.SetInteger(MoveStateHash, 0);
      }
    }
    else
    {
      // Fuera de rango
      outOfRangeTimer += Time.deltaTime;
      if (!isDead && outOfRangeTimer >= maxOutOfRangeSeconds)
      {
        isDead = true;
        animator.SetBool(IsDeadHash, true);
        animator.SetInteger(MoveStateHash, 0);
      }
    }
  }
    
  private void OnGUI()
  {
    GUIStyle style = new GUIStyle(GUI.skin.box);
    style.fontSize = 32;
    style.alignment = TextAnchor.UpperLeft;
    style.padding = new RectOffset(20, 20, 15, 15);

    // 1. Brújula
    float heading = Input.compass.trueHeading;
    string compassText = $"Brújula: {heading:F1}° (Enabled: {Input.compass.enabled})";

    // 2. Acelerómetro
    Vector3 accel = Accelerometer.current != null
      ? Accelerometer.current.acceleration.ReadValue()
      : Input.acceleration;
    string accelText = $"Acelerómetro: X={accel.x:F2}, Y={accel.y:F2}, Z={accel.z:F2}";

    // 3. GPS
    string gpsText = Input.location.status == LocationServiceStatus.Running
      ? $"GPS: OK | Lat: {Input.location.lastData.latitude:F5}, Lon: {Input.location.lastData.longitude:F5}"
      : $"GPS: {Input.location.status}";

    // 4. Animación actual
    int moveState = animator.GetInteger(MoveStateHash);
    AnimatorClipInfo[] clips = animator.GetCurrentAnimatorClipInfo(0);
    string clipName = clips.Length > 0 ? clips[0].clip.name : "Transición...";
    string animText = $"Animación: {clipName} (MoveState: {moveState})";

    // Panel superior izquierdo con toda la info
    string info = $"{compassText}\n{accelText}\n{gpsText}\n{animText}";
    GUI.Box(new Rect(20, 20, 920, 210), info, style);

    // 4. Alerta y cuenta atrás si sale del rango GPS
    if (outOfRangeTimer > 0f)
    {
        GUIStyle alertStyle = new GUIStyle(GUI.skin.box);
        alertStyle.fontSize = 36;
        alertStyle.alignment = TextAnchor.MiddleCenter;

        float remaining = Mathf.Max(0f, maxOutOfRangeSeconds - outOfRangeTimer);
        string warning = isDead
            ? "FUERA DE RANGO - MUERTO"
            : $"FUERA DE RANGO: {remaining:F1} s";

      GUI.Box(new Rect(Screen.width / 2f - 300f, 205, 600, 80), warning, alertStyle);
    }
  }
}