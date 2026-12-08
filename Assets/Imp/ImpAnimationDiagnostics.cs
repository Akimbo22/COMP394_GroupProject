#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ImpAnimationDiagnostics
{
    // Sample only a disposable copy. Test several times, including in-between frames.
    internal static int CountMovingBones(GameObject probe, AnimationClip clip)
    {
        var bones = probe.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .SelectMany(r => r.bones).Where(b => b != null).Distinct().ToArray();
        var all = probe.GetComponentsInChildren<Transform>(true);
        var positions = all.Select(t => t.localPosition).ToArray();
        var rotations = all.Select(t => t.localRotation).ToArray();
        var scales = all.Select(t => t.localScale).ToArray();
        var moving = new HashSet<Transform>();
        try
        {
            clip.SampleAnimation(probe, 0f);
            var startPositions = bones.Select(t => t.localPosition).ToArray();
            var startRotations = bones.Select(t => t.localRotation).ToArray();
            var startScales = bones.Select(t => t.localScale).ToArray();
            for (int frame = 1; frame <= 8; frame++)
            {
                clip.SampleAnimation(probe, clip.length * frame / 9f);
                for (int i = 0; i < bones.Length; i++)
                    if ((bones[i].localPosition - startPositions[i]).sqrMagnitude > 0.00000001f ||
                        Quaternion.Angle(bones[i].localRotation, startRotations[i]) > 0.05f ||
                        (bones[i].localScale - startScales[i]).sqrMagnitude > 0.00000001f)
                        moving.Add(bones[i]);
            }
        }
        finally
        {
            for (int i = 0; i < all.Length; i++)
            {
                all[i].localPosition = positions[i];
                all[i].localRotation = rotations[i];
                all[i].localScale = scales[i];
            }
        }
        return moving.Count;
    }

    [MenuItem("Tools/Imp Repair/Diagnose Selected Imp")]
    public static void Diagnose()
    {
        var selected = Selection.activeGameObject;
        if (!selected) { Debug.LogError("Select an Imp GameObject first."); return; }
        var animators = selected.GetComponentsInChildren<Animator>(true);
        if (animators.Length == 0) { Debug.LogError("No Animator on selected object or descendants.", selected); return; }
        Debug.Log("Imp diagnostics: Animator count = " + animators.Length + "; timeScale = " + Time.timeScale, selected);
        foreach (var animator in animators)
        {
            var controller = animator.runtimeAnimatorController;
            var avatar = animator.avatar;
            var meshes = animator.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Debug.Log("Imp diagnostics: Animator on " + animator.name + ", enabled=" + animator.enabled +
                ", active=" + animator.gameObject.activeInHierarchy + ", speed=" + animator.speed +
                ", initialized=" + animator.isInitialized + ", culling=" + animator.cullingMode +
                ", avatar=" + (avatar ? avatar.name + " valid=" + avatar.isValid + " human=" + avatar.isHuman : "NONE") +
                ", controller=" + (controller ? AssetDatabase.GetAssetPath(controller) : "NONE") +
                ", skinned renderers=" + meshes.Length, animator);
            if (!controller) continue;
            if (Application.isPlaying && animator.isInitialized && animator.layerCount > 0)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                Debug.Log("Imp diagnostics: current state hash=" + state.shortNameHash + ", normalized time=" + state.normalizedTime +
                    ", clips=" + string.Join(", ", animator.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name)), animator);
            }
            if (Application.isPlaying) continue;
            // Isolate the clone in a preview scene; do not execute enemy gameplay scripts.
            var preview = EditorSceneManagerBridge.NewScene();
            GameObject clone = null;
            try
            {
                clone = Object.Instantiate(animator.gameObject);
                SceneManager.MoveGameObjectToScene(clone, preview);
                foreach (var clip in controller.animationClips.Distinct())
                    Debug.Log("Imp diagnostics: " + clip.name + " / " + clip.length.ToString("F2") + " seconds / " + CountMovingBones(clone, clip) + " moving bones", animator);
            }
            finally
            {
                if (clone) Object.DestroyImmediate(clone);
                EditorSceneManagerBridge.Close(preview);
            }
        }
    }
    private static class EditorSceneManagerBridge
    {
        public static Scene NewScene() => UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        public static void Close(Scene scene) => UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    }
}
#endif