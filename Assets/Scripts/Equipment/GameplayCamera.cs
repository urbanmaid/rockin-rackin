using UnityEngine;

[System.Serializable]
internal sealed class GameplayCamera
{
    [SerializeField] private bool FixCameraToPlayer = true;
    [SerializeField] private float cameraFieldOfView = 55f;
    [SerializeField] private float damageCameraShakeDuration = 0.22f;
    [SerializeField] private float damageCameraShakeMagnitude = 0.42f;
    [SerializeField] private float damageCameraShakeFrequency = 34f;
    [SerializeField] private float skillCameraFovIncrease = 6f;
    [SerializeField] private float skillCameraFovExpandDuration = 0.16f;
    [SerializeField] private float skillCameraFovRecoverDuration = 0.34f;

    private float cameraShakeTimer;
    private float cameraShakeSeed;
    private float skillCameraFovTimer;
    private float skillCameraFovTotalDuration;
    private Camera mainCamera;

    public void Initialize()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            mainCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        mainCamera.nearClipPlane = 0.1f;
        mainCamera.farClipPlane = 120f;
        mainCamera.fieldOfView = cameraFieldOfView;

    }

    public void Follow(Rigidbody player, Transform plate)
    {
        if (!mainCamera || !player || !plate)
        {
            return;
        }

        Vector3 focusPosition = FixCameraToPlayer ? player.position : plate.position;
        Vector3 wantedPosition = focusPosition + new Vector3(0f, 13f, -11f);
        Vector3 cameraPosition = Vector3.Lerp(mainCamera.transform.position, wantedPosition, Time.unscaledDeltaTime * 7f);
        cameraPosition += GetCameraShakeOffset();
        mainCamera.transform.position = cameraPosition;
        mainCamera.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
        mainCamera.fieldOfView = GetCameraFieldOfView();

    }

    private Vector3 GetCameraShakeOffset()
    {
        if (cameraShakeTimer <= 0f || damageCameraShakeDuration <= 0f || damageCameraShakeMagnitude <= 0f)
        {
            cameraShakeTimer = 0f;
            return Vector3.zero;
        }

        float elapsed = damageCameraShakeDuration - cameraShakeTimer;
        float shakeProgress = Mathf.Clamp01(cameraShakeTimer / damageCameraShakeDuration);
        float strength = damageCameraShakeMagnitude * shakeProgress * shakeProgress;
        float frequency = Mathf.Max(0.01f, damageCameraShakeFrequency);
        float sampleTime = elapsed * frequency;
        float x = Mathf.PerlinNoise(cameraShakeSeed, sampleTime) * 2f - 1f;
        float y = Mathf.PerlinNoise(cameraShakeSeed + 47.31f, sampleTime) * 2f - 1f;

        cameraShakeTimer = Mathf.Max(0f, cameraShakeTimer - Time.unscaledDeltaTime);

        return (mainCamera.transform.right * x + mainCamera.transform.up * y) * strength;
    }

    public void StartDamageCameraShake()
    {
        cameraShakeTimer = Mathf.Max(cameraShakeTimer, damageCameraShakeDuration);
        cameraShakeSeed = UnityEngine.Random.value * 1000f;
    }

    private float GetCameraFieldOfView()
    {
        return cameraFieldOfView + GetSkillCameraFovOffset();
    }

    private float GetSkillCameraFovOffset()
    {
        if (skillCameraFovTimer <= 0f || skillCameraFovIncrease <= 0f || skillCameraFovTotalDuration <= 0f)
        {
            skillCameraFovTimer = 0f;
            return 0f;
        }

        float elapsed = skillCameraFovTotalDuration - skillCameraFovTimer;
        float expandDuration = Mathf.Max(0.0001f, skillCameraFovExpandDuration);
        float recoverDuration = Mathf.Max(0.0001f, skillCameraFovRecoverDuration);
        float offset;

        if (elapsed <= expandDuration)
        {
            float t = Mathf.Clamp01(elapsed / expandDuration);
            offset = skillCameraFovIncrease * EaseOutCubic(t);
        }
        else
        {
            float t = Mathf.Clamp01((elapsed - expandDuration) / recoverDuration);
            offset = skillCameraFovIncrease * (1f - EaseOutCubic(t));
        }

        skillCameraFovTimer = Mathf.Max(0f, skillCameraFovTimer - Time.unscaledDeltaTime);
        return offset;
    }

    public void StartSkillCameraFovPulse()
    {
        skillCameraFovTotalDuration = Mathf.Max(0f, skillCameraFovExpandDuration) + Mathf.Max(0f, skillCameraFovRecoverDuration);
        skillCameraFovTimer = skillCameraFovTotalDuration;
    }

    private static float EaseOutCubic(float t)
    {
        float inverse = 1f - Mathf.Clamp01(t);
        return 1f - inverse * inverse * inverse;
    }
}
