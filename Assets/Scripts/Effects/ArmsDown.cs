using UnityEngine;

/// <summary>
/// The TA model has no animations, so it stands in a T-pose.
/// This bends the arm bones down so the hands rest at its sides.
/// Put it on the Character_Elf model (the setup tool does this).
/// </summary>
public class ArmsDown : MonoBehaviour
{
    [Tooltip("How far the hands sit out from the body (0 = straight down).")]
    [Range(0f, 0.5f)] public float outward = 0.12f;

    void Start()
    {
        Pose("Bip001 L UpperArm", "Bip001 L Forearm", "Bip001 L Hand");
        Pose("Bip001 R UpperArm", "Bip001 R Forearm", "Bip001 R Hand");
    }

    private void Pose(string upperName, string foreName, string handName)
    {
        Transform upper = Find(transform, upperName);
        Transform fore = Find(transform, foreName);
        Transform hand = Find(transform, handName);
        if (upper == null || fore == null) return;

        Vector3 side = upper.position - transform.position;
        side = Vector3.ProjectOnPlane(side, transform.up).normalized;
        Vector3 down = (-transform.up + side * outward).normalized;

        Aim(upper, fore.position, down);
        if (hand != null) Aim(fore, hand.position, (-transform.up + side * outward * 0.5f + transform.forward * 0.1f).normalized);
    }

    // rotate a bone so the direction to its child points along 'target'
    private static void Aim(Transform bone, Vector3 childPos, Vector3 target)
    {
        Vector3 current = (childPos - bone.position).normalized;
        if (current.sqrMagnitude < 0.0001f) return;
        bone.rotation = Quaternion.FromToRotation(current, target) * bone.rotation;
    }

    private static Transform Find(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            Transform f = Find(c, name);
            if (f != null) return f;
        }
        return null;
    }
}
