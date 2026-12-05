using System;
using UnityEngine;

// The screwdriver: touching its tip to a loose screw drives the screw (green confirm); touching a
// part or the case anywhere else shows a red warning. Runs before PCPart so the part's tint and
// hint pick up this frame's result.
[DefaultExecutionOrder(999)]
public class Screwdriver : MonoBehaviour
{
    public PCPart part;
    public Transform tip;
    [Tooltip("How close the tip must be, in the bench's own units (metres).")]
    public float reach = 0.015f;
    [Tooltip("The case model; touching it away from a screw is a mistake.")]
    public Transform caseModel;
    [Tooltip("Colliders that never count as a wrong touch (the motherboard's coarse box).")]
    public Collider[] ignore;
    public string wrongMessage = "That is not a screw. Touch the tip to one of the glowing screws.";

    public event Action<PCScrew> ScrewDriven;

    private float goodUntil;
    private readonly Collider[] hits = new Collider[16];

    private void LateUpdate()
    {
        part.toolProblem = null;
        part.toolGood = Time.time < goodUntil;
        if (!part.IsHeld) return;

        float r = reach * tip.lossyScale.x;
        PCScrew best = null;
        float bestDistance = r;
        foreach (var screw in PCScrew.All)
        {
            if (!screw.IsLoose) continue;
            float d = Vector3.Distance(tip.position, screw.HeadPosition);
            if (d < bestDistance) { bestDistance = d; best = screw; }
        }
        if (best != null)
        {
            DriveScrew(best);
            return;
        }
        if (part.toolGood) return;

        int count = Physics.OverlapSphereNonAlloc(tip.position, r * 0.7f, hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var c = hits[i];
            if (c.transform.IsChildOf(transform) || (ignore != null && Array.IndexOf(ignore, c) >= 0)) continue;
            var other = c.GetComponentInParent<PCPart>();
            if ((other != null && other != part) || (caseModel != null && c.transform.IsChildOf(caseModel)))
            {
                part.toolProblem = wrongMessage;
                return;
            }
        }
    }

    // Drives a screw (the tip touching it, or a tap on it after tapping the screwdriver).
    public void DriveScrew(PCScrew screw)
    {
        screw.Drive();
        goodUntil = Time.time + 0.6f;
        part.toolGood = true;
        ScrewDriven?.Invoke(screw);
    }
}
