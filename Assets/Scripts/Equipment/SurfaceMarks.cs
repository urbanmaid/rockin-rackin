using System.Collections.Generic;
using UnityEngine;

internal sealed class SurfaceMarks
{
    private readonly Transform stageRoot;
    public SurfaceMarks(Transform stage) => stageRoot = stage;

    private readonly List<(Transform mark, float expires, float radius, float drag, bool lockHeading)> marks = new();
    private readonly Stack<Transform> unusedMarks = new();

    private MaterialPropertyBlock markProperties;
    private Vector3 lockedHeading;

    internal void LeaveMark(Vector3 localPoint, EnemyBall source, float lifetime, float radius, float drag)
    {
        if (lifetime <= 0f) return;
        if (!unusedMarks.TryPop(out Transform mark))
        {
            GameObject disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disk.GetComponent<Collider>().enabled = false;
            mark = disk.transform;
            mark.SetParent(stageRoot, false);
        }
        Renderer surface = source.GetComponent<Renderer>();
        Renderer visual = mark.GetComponent<Renderer>();
        visual.sharedMaterial = surface.sharedMaterial;
        markProperties ??= new MaterialPropertyBlock();
        surface.GetPropertyBlock(markProperties);
        visual.SetPropertyBlock(markProperties);
        mark.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
        mark.localPosition = localPoint;
        mark.gameObject.SetActive(true);
        marks.Add((mark, Time.time + lifetime, radius, drag, source is CoconutBall));
    }

    public void Apply(Rigidbody playerBody, float contactRadius)
    {
        if (marks.Count == 0 || playerBody == null) return;
        Vector3 center = stageRoot.InverseTransformPoint(playerBody.position);
        float drag = 0f;
        bool lockHeading = false;
        for (int i = marks.Count - 1; i >= 0; i--)
        {
            var entry = marks[i];
            if (entry.expires <= Time.time)
            {
                entry.mark.gameObject.SetActive(false);
                unusedMarks.Push(entry.mark);
                marks[i] = marks[^1];
                marks.RemoveAt(marks.Count - 1);
                continue;
            }
            Vector3 delta = center - entry.mark.localPosition;
            float edge = Mathf.Max(0f, new Vector2(delta.x, delta.z).magnitude - entry.radius);
            if (edge * edge + delta.y * delta.y > contactRadius * contactRadius) continue;
            drag = Mathf.Max(drag, entry.drag);
            lockHeading |= entry.lockHeading;
        }

        if (!lockHeading) lockedHeading = Vector3.zero;
        if (!lockHeading && drag <= 0f) return;
        // Preserve vertical motion and lock heading relative to the tilting plate.
        Vector3 velocity = stageRoot.InverseTransformDirection(playerBody.linearVelocity);
        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        if (lockHeading)
        {
            if (lockedHeading == Vector3.zero) lockedHeading = planar.normalized;
            planar = lockedHeading * planar.magnitude;
        }
        planar *= Mathf.Exp(-drag * Time.fixedDeltaTime);
        playerBody.linearVelocity = stageRoot.TransformDirection(planar + Vector3.up * velocity.y);
    }
}
