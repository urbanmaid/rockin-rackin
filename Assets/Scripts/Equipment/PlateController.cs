using System.Collections.Generic;
using UnityEngine;

internal sealed class PlateController
{
    private readonly PlateDefiner definition;
    private float boostTiltDegrees, suddenTiltLiftImpulse;
    private float smoothedTiltDegrees;
    private Vector2 smoothedTilt;
    private readonly Transform stageRoot;
    public Transform Root => stageRoot;
    public Transform PickupRoot { get; }
    public float DropMargin => definition.fieldSize * 0.05f;

    public PlateController(PlateDefiner data, Transform parent)
    {
        definition = data;
        boostTiltDegrees = data.boostTiltDegrees;
        suddenTiltLiftImpulse = data.suddenTiltLiftImpulse;
        smoothedTiltDegrees = data.baseTiltDegrees;
        stageRoot = Object.Instantiate(data.prefab, Vector3.zero, Quaternion.identity, parent).transform;
        stageRoot.name = "Tilting Stage Root";
        stageRoot.gameObject.SetActive(true);
        ConfigureStageInstance();
        PickupRoot = stageRoot.Find("Health Item") ?? stageRoot;
        if (PickupRoot != stageRoot)
        {
            PickupRoot.localPosition = Vector3.zero;
            PickupRoot.localRotation = Quaternion.identity;
            PickupRoot.localScale = Vector3.one;
        }
    }

    public void UpgradeBoost(float multiplier)
    {
        boostTiltDegrees += 3.2f * multiplier;
        suddenTiltLiftImpulse += 0.9f * multiplier;
    }

    private void ConfigureStageInstance()
    {
        ConfigureEdgeMarker("North Edge", new Vector3(0f, -0.02f, definition.fieldSize * 0.5f), new Vector3(definition.fieldSize, 0.05f, 0.25f));
        ConfigureEdgeMarker("South Edge", new Vector3(0f, -0.02f, -definition.fieldSize * 0.5f), new Vector3(definition.fieldSize, 0.05f, 0.25f));
        ConfigureEdgeMarker("East Edge", new Vector3(definition.fieldSize * 0.5f, -0.02f, 0f), new Vector3(0.25f, 0.05f, definition.fieldSize));
        ConfigureEdgeMarker("West Edge", new Vector3(-definition.fieldSize * 0.5f, -0.02f, 0f), new Vector3(0.25f, 0.05f, definition.fieldSize));

    }

    private void ConfigureEdgeMarker(string markerName, Vector3 position, Vector3 scale)
    {
        Transform marker = stageRoot.Find(markerName);
        if (marker == null)
        {
            return;
        }

        marker.localPosition = position;
        marker.localScale = scale;
    }

    public Vector3 RandomPointOnStage(float margin)
    {
        if (definition.useCircularStage)
        {
            float radius = Mathf.Max(0f, definition.circularStageRadius - margin);
            Vector2 point = definition.circularStageCenter + UnityEngine.Random.insideUnitCircle * radius;
            return new Vector3(point.x, 0f, point.y);
        }

        float extent = Mathf.Max(0f, definition.fieldSize * 0.5f - margin);
        return new Vector3(UnityEngine.Random.Range(-extent, extent), 0f, UnityEngine.Random.Range(-extent, extent));
    }

    public bool IsTooCloseToPlayer(Rigidbody playerBody, Vector3 stageLocalPosition, float minimumDistance)
    {
        if (playerBody == null || stageRoot == null)
        {
            return false;
        }

        Vector3 playerLocalPosition = stageRoot.InverseTransformPoint(playerBody.position);
        stageLocalPosition.y = 0f;
        playerLocalPosition.y = 0f;
        return Vector3.Distance(stageLocalPosition, playerLocalPosition) < minimumDistance;
    }

    public Vector3 MoveLocalPointAwayFromPlayer(Rigidbody playerBody, Vector3 stageLocalPosition, float distance)
    {
        Vector3 playerLocalPosition = stageRoot.InverseTransformPoint(playerBody.position);
        Vector2 direction = new Vector2(stageLocalPosition.x - playerLocalPosition.x, stageLocalPosition.z - playerLocalPosition.z);
        if (direction.sqrMagnitude <= 0.0001f)
        {
            direction = UnityEngine.Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = Vector2.right;
            }
        }

        direction.Normalize();
        Vector3 movedPosition = new Vector3(
            playerLocalPosition.x + direction.x * distance,
            stageLocalPosition.y,
            playerLocalPosition.z + direction.y * distance);

        return ClampLocalPointToStage(movedPosition, 1f);
    }

    public void UpdateTilt(Vector2 targetTilt, bool boost, Rigidbody playerBody, IReadOnlyList<EnemyBall> enemies)
    {
        float targetTiltDegrees = boost ? boostTiltDegrees : definition.baseTiltDegrees;
        float smoothingFactor = 1f - Mathf.Exp(-definition.tiltSmoothing * Time.fixedDeltaTime);
        Vector2 previousSmoothedTilt = smoothedTilt;
        smoothedTilt = Vector2.Lerp(smoothedTilt, targetTilt, smoothingFactor);
        smoothedTiltDegrees = Mathf.Lerp(smoothedTiltDegrees, targetTiltDegrees, smoothingFactor);

        Quaternion targetRotation = Quaternion.Euler(smoothedTilt.y * smoothedTiltDegrees, 0f, -smoothedTilt.x * smoothedTiltDegrees);
        ApplyStageRotationAroundPlayer(targetRotation, playerBody);

        float tiltSpeed = (smoothedTilt - previousSmoothedTilt).magnitude * smoothedTiltDegrees / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
        if (definition.suddenTiltLiftThreshold > 0f && tiltSpeed >= definition.suddenTiltLiftThreshold)
        {
            LiftNearbyEnemies(playerBody, enemies, Mathf.InverseLerp(definition.suddenTiltLiftThreshold, definition.suddenTiltLiftThreshold * 2f, tiltSpeed));
        }
    }

    private void ApplyStageRotationAroundPlayer(Quaternion targetRotation, Rigidbody playerBody)
    {
        if (playerBody == null)
        {
            stageRoot.rotation = targetRotation;
            return;
        }

        Vector3 pivotWorld = playerBody.position;
        Vector3 pivotLocal = stageRoot.InverseTransformPoint(pivotWorld);

        stageRoot.rotation = targetRotation;

        Vector3 pivotAfterRotation = stageRoot.TransformPoint(pivotLocal);
        stageRoot.position += pivotWorld - pivotAfterRotation;
    }

    private void LiftNearbyEnemies(Rigidbody playerBody, IReadOnlyList<EnemyBall> enemies, float strength)
    {
        Vector3 playerPosition = playerBody.position;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyBall enemy = enemies[i];
            if (enemy == null)
            {
                continue;
            }

            Vector3 offset = enemy.transform.position - playerPosition;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance > definition.suddenTiltRadius)
            {
                continue;
            }

            float falloff = 1f - distance / definition.suddenTiltRadius;
            Vector3 impulse = Vector3.up * suddenTiltLiftImpulse * (0.4f + strength) * falloff;
            enemy.Body.AddForce(impulse, ForceMode.Impulse);
        }
    }

    public bool IsOutsideField(Vector3 position)
    {
        float limit = definition.fieldSize * 0.5f + 1.7f;
        if (definition.useCircularStage)
        {
            Vector3 localPosition = stageRoot.InverseTransformPoint(position);
            Vector2 offset = new Vector2(localPosition.x - definition.circularStageCenter.x, localPosition.z - definition.circularStageCenter.y);
            float circularLimit = Mathf.Max(0f, definition.circularStageRadius) + 1.7f;
            return offset.sqrMagnitude > circularLimit * circularLimit || position.y < stageRoot.transform.position.y - circularLimit;
        }

        return Mathf.Abs(position.x) > limit || Mathf.Abs(position.z) > limit || position.y < stageRoot.transform.position.y - limit;
    }

    public Vector3 ClampLocalPointToStage(Vector3 localPosition, float margin)
    {
        if (definition.useCircularStage)
        {
            float radius = Mathf.Max(0f, definition.circularStageRadius - margin);
            Vector2 center = definition.circularStageCenter;
            Vector2 offset = new Vector2(localPosition.x - center.x, localPosition.z - center.y);
            if (offset.sqrMagnitude > radius * radius)
            {
                offset = offset.sqrMagnitude > 0.0001f ? offset.normalized * radius : Vector2.zero;
            }

            return new Vector3(center.x + offset.x, localPosition.y, center.y + offset.y);
        }

        float extent = Mathf.Max(0f, definition.fieldSize * 0.5f - margin);
        return new Vector3(
            Mathf.Clamp(localPosition.x, -extent, extent),
            localPosition.y,
            Mathf.Clamp(localPosition.z, -extent, extent));
    }
}
