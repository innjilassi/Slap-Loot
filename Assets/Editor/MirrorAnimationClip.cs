using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

public static class MirrorAnimationClip
{
    [MenuItem("Assets/Mirror Animation Clip (X-Axis)", false, 100)]
    private static void MirrorClip()
    {
        var sourceClip = Selection.activeObject as AnimationClip;
        if (sourceClip == null)
        {
            Debug.LogError("Please select an AnimationClip first.");
            return;
        }

        // Create a new clip
        var mirroredClip = Object.Instantiate(sourceClip);
        mirroredClip.name = sourceClip.name + "_Mirrored";

        // Get the bindings and curves
        var bindings = AnimationUtility.GetCurveBindings(sourceClip);
        var curves = new List<Keyframe[]>(bindings.Length);

        foreach (var binding in bindings)
        {
            var curve = AnimationUtility.GetEditorCurve(sourceClip, binding);
            var keys = curve.keys;

            // Negate X-axis rotation/position values
            for (int i = 0; i < keys.Length; i++)
            {
                // For rotations (quaternion or euler), mirroring usually means flipping the X rotation
                if (binding.propertyName.Contains("Rotation") || binding.propertyName.Contains("localEulerAnglesRaw"))
                {
                    // For Euler angles, flip the Y and Z rotations too depending on rig,
                    // but for a simple X-axis mirror, negating Y and Z is common.
                    // For quaternions, this is more complex. For simplicity, we'll negate Y and Z for Euler.
                    keys[i].value = -keys[i].value;
                }
                else if (binding.propertyName.Contains("Position"))
                {
                    // For position, mirror X (and sometimes Z depending on rig setup)
                    keys[i].value = -keys[i].value;
                }
            }
            curves.Add(keys);
        }

        // Set the curves on the new clip
        for (int i = 0; i < bindings.Length; i++)
        {
            var binding = bindings[i];
            var curve = new AnimationCurve(curves[i]);
            AnimationUtility.SetEditorCurve(mirroredClip, binding, curve);
        }

        // Save the new clip
        AssetDatabase.CreateAsset(mirroredClip, AssetDatabase.GetAssetPath(sourceClip).Replace(".anim", "_Mirrored.anim"));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"Mirrored clip created: {mirroredClip.name}");
    }
}