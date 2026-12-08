#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ImpRepairBuilder
{
    private const string BaseFolder = "Assets/ImpRepair";
    private static readonly string[] Colours = { "Red", "Blue", "Brown" };
    private const float TargetHeight = 1.8f;

    [MenuItem("Tools/Imp Repair/Build Ready-to-Use Imps V3")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Imp Repair V3: exit Play Mode before building.");
            return;
        }
        string folder = BaseFolder;
        int completed = 0;
        var problems = new List<string>();
        try
        {
            Debug.Log("Imp Repair V3: starting.");
            EnsureFolder(BaseFolder);
            folder = AssetDatabase.GenerateUniqueAssetPath(BaseFolder + "/GeneratedV3");
            EnsureFolder(folder);
            EnsureFolder(folder + "/Animations");
            EnsureFolder(folder + "/Prefabs");
            Debug.Log("Imp Repair V3: output created at " + folder);

            // The original FBX contains the eight takes on its actual skeleton.
            // Work on a copy so the source model and existing enemies are untouched.
            string modelPath = AssetDatabase.GUIDToAssetPath("e294eebfc7d387146a0ca4214b75375d");
            if (string.IsNullOrEmpty(modelPath))
            {
                var models = AssetDatabase.GetAllAssetPaths().Where(x => x.StartsWith("Assets/", StringComparison.Ordinal) &&
                    !x.StartsWith(BaseFolder + "/", StringComparison.Ordinal) &&
                    string.Equals(Path.GetFileName(x), "Imp.fbx", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (models.Length != 1) throw new Exception("Expected one original Imp.fbx; found " + models.Length);
                modelPath = models[0];
            }
            EnsureFolder(folder + "/Model");
            string copiedModelPath = folder + "/Model/Imp.fbx";
            if (!AssetDatabase.CopyAsset(modelPath, copiedModelPath)) throw new Exception("Could not copy original FBX.");
            AssetDatabase.ImportAsset(copiedModelPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(copiedModelPath) as ModelImporter;
            if (importer == null) throw new Exception("FBX importer unavailable.");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.clipAnimations = new ModelImporterClipAnimation[0];
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(copiedModelPath);
            if (!model) throw new Exception("Could not load copied FBX model.");
            var embedded = AssetDatabase.LoadAllAssetsAtPath(copiedModelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
            Debug.Log("Imp Repair V3: embedded clips: " + string.Join(", ", embedded.Select(c => c.name + " (" + c.length.ToString("F2") + "s)")));
            var map = new Dictionary<string, string> { {"Idle","Idle"}, {"Walk","Move"}, {"Attack1","Attack1"},
                {"Attack2","Attack2"}, {"Hit","Take Damage"}, {"Hit2","Take Damage2"}, {"Die","Dead"}, {"MoveForward","Move2.forvard"} };
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var pair in map)
            {
                var original = embedded.FirstOrDefault(c => c.name == pair.Value);
                if (!original) throw new Exception("Missing FBX take: " + pair.Value);
                var clip = Object.Instantiate(original);
                clip.name = pair.Key;
                clip.hideFlags = HideFlags.None;
                clip.legacy = false;
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = pair.Key == "Idle" || pair.Key == "Walk" || pair.Key == "MoveForward";
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, folder + "/Animations/" + pair.Key + ".anim");
                clips.Add(pair.Key, clip);
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(copiedModelPath).OfType<Avatar>().FirstOrDefault(x => x.isValid && !x.isHuman);
            if (!avatar) throw new Exception("The copied FBX did not produce a valid Generic Avatar. Inspect its Rig import settings.");
            var ac = BuildController(folder + "/Imp.controller", clips);
            AssetDatabase.SaveAssets();
            Debug.Log("Imp Repair V3: native clips and Animator Controller saved; Generic Avatar valid.");

            var types = TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .Where(t => t.Name == "EnemyController" && !t.IsAbstract && !t.ContainsGenericParameters).ToArray();
            Type enemyType = types.Length == 1 ? types[0] : null;
            if (enemyType == null)
                problems.Add("Expected one EnemyController type, found " + types.Length + ". Prefabs will still be generated; attach the correct EnemyController manually.");
            var paths = AssetDatabase.GetAllAssetPaths();
            foreach (var colour in Colours)
            {
                try
                {
                    string sourceName = "Imp " + colour;
                    string sourcePath = FindSource(colour, paths);
                    if (string.IsNullOrEmpty(sourcePath))
                        throw new Exception("Original " + sourceName + ".prefab not found in Assets. Import the original Imp ZIP, including its .meta files.");
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                    if (!source) throw new Exception("Unable to load prefab at " + sourcePath);
                    Debug.Log("Imp Repair V3: found " + sourcePath);
                    EditorUtility.DisplayProgressBar("Imp Repair V3", "Creating " + sourceName, 0.85f);
                    BuildPrefab(source, model, avatar, ac, clips, enemyType, folder + "/Prefabs/" + sourceName + " Enemy.prefab");
                    completed++;
                    AssetDatabase.SaveAssets();
                }
                catch (Exception e)
                {
                    problems.Add(colour + ": " + e.Message);
                    Debug.LogError("Imp Repair V3 [" + colour + "]: " + e);
                }
            }
        }
        catch (Exception e)
        {
            problems.Add(e.Message);
            Debug.LogError("Imp Repair V3: " + e);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var generatedFolder = AssetDatabase.LoadAssetAtPath<Object>(folder);
            if (generatedFolder) { Selection.activeObject = generatedFolder; EditorGUIUtility.PingObject(generatedFolder); }
            string report = "Output: " + folder + "\nEnemy prefabs created: " + completed + "/3";
            if (problems.Count > 0) report += "\n\n" + string.Join("\n\n", problems);
            Debug.Log("Imp Repair V3 finished. " + report);
            EditorUtility.DisplayDialog("Imp Repair V3 - Results", report, "OK");
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/');
        string parent = path.Substring(0, split);
        EnsureFolder(parent);
        string guid = AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        if (string.IsNullOrEmpty(guid) || !AssetDatabase.IsValidFolder(path))
            throw new Exception("Cannot create output folder: " + path);
    }

    private static string FindSource(string colour, string[] paths)
    {
        // Original GUIDs from the supplied Imp.zip, followed by filename fallback.
        string guid = colour == "Red" ? "fd132d79e14fc814f812e55ca7814262" :
                      colour == "Blue" ? "47d8165626b41a243b1a0222655960b7" :
                      "fe549c3ae3ca39d4f82ccae00eafc008";
        string exact = AssetDatabase.GUIDToAssetPath(guid);
        if (!string.IsNullOrEmpty(exact) && exact.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return exact;
        string name = "Imp " + colour + ".prefab";
        var candidates = paths.Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) &&
            string.Equals(Path.GetFileName(p), name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (candidates.Length == 1) return candidates[0];
        if (candidates.Length > 1)
        {
            var valid = candidates.Where(p => {
                var obj = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                return obj && obj.transform.Find("metarig.004");
            }).ToArray();
            if (valid.Length == 1) return valid[0];
            throw new Exception("Multiple original prefab candidates: " + string.Join(", ", candidates));
        }
        return null;
    }

    private static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips)
    {
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("UseAttack2", AnimatorControllerParameterType.Bool);
        var sm = ac.layers[0].stateMachine;
        var idle = State(sm, "Idle", clips["Idle"], 260, 80);
        var walk = State(sm, "Walk", clips["Walk"], 260, 180);
        var a1 = State(sm, "Attack1", clips["Attack1"], 530, 40);
        var a2 = State(sm, "Attack2", clips["Attack2"], 530, 120);
        var hit = State(sm, "Hit", clips["Hit"], 530, 220);
        var die = State(sm, "Die", clips["Die"], 820, 130);
        sm.defaultState = idle;
        hit.speed = 1.5f; // 1.625 second original plays in about 1.08 seconds.
        a1.AddStateMachineBehaviour<ImpAttackAlternator>().nextAttackIsSecond = true;
        a2.AddStateMachineBehaviour<ImpAttackAlternator>().nextAttackIsSecond = false;

        // Death has first priority, including during regular blends. Die has no exits.
        foreach (var s in new[] { idle, walk, a1, a2, hit })
            Trigger(s, die, "Die", terminal: true);

        // Use the base EnemyController's existing Attack trigger. No subclass or patch.
        foreach (var s in new[] { idle, walk, hit })
        {
            var t1 = Trigger(s, a1, "Attack");
            t1.AddCondition(AnimatorConditionMode.IfNot, 0, "UseAttack2");
            var t2 = Trigger(s, a2, "Attack");
            t2.AddCondition(AnimatorConditionMode.If, 0, "UseAttack2");
        }
        // Hit reactions never interrupt an attack that may already be dealing damage.
        Trigger(idle, hit, "Hit");
        Trigger(walk, hit, "Hit");
        var move = Transition(idle, walk);
        move.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        var stop = Transition(walk, idle);
        stop.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
        foreach (var s in new[] { a1, a2, hit })
        {
            var end = Transition(s, idle);
            end.hasExitTime = true;
            end.exitTime = 1f;
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    private static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion, float x, float y)
    {
        var s = sm.AddState(name, new Vector3(x, y, 0));
        s.motion = motion;
        s.writeDefaultValues = true;
        return s;
    }

    private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, bool terminal = false)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.04f;
        t.offset = 0f;
        t.interruptionSource = terminal ? TransitionInterruptionSource.None : TransitionInterruptionSource.SourceThenDestination;
        t.orderedInterruption = true;
        return t;
    }

    private static AnimatorStateTransition Trigger(AnimatorState from, AnimatorState to, string name, bool terminal = false)
    {
        var t = Transition(from, to, terminal);
        t.AddCondition(AnimatorConditionMode.If, 0, name);
        return t;
    }

    private static void BuildPrefab(GameObject source, GameObject model, Avatar avatar, AnimatorController ac, Dictionary<string, AnimationClip> clips, Type enemyType, string path)
    {
        var root = new GameObject(source.name + " Enemy");
        try
        {
            var holder = new GameObject("Visual");
            holder.transform.SetParent(root.transform, false);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, holder.transform);
            if (!visual) throw new Exception("Unable to instantiate " + source.name);
            // Disconnect this copy so modifications don't affect the original creature prefab.
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // Keep the FBX root name and its own skeleton. The native clips and avatar
            // were imported from this exact model, not from the old prefab.
            CopyMaterials(source, visual);
            foreach (var r in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            var bounds = MeasureMesh(visual);
            var scale = TargetHeight / bounds.size.y;
            holder.transform.localScale = Vector3.one * scale;
            holder.transform.localPosition = Vector3.up * (-bounds.min.y * scale);

            var animator = visual.GetComponent<Animator>();
            if (!animator) animator = visual.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = ac;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = true;
            animator.speed = 1f;
            // Direct clip sampling is an independent test of skeletal animation.
            // Use a temporary clone so the saved prefab retains its bind pose.
            var probe = Object.Instantiate(visual);
            try
            {
                foreach (var pair in clips)
                {
                    int count = ImpAnimationDiagnostics.CountMovingBones(probe, pair.Value);
                    Debug.Log("Imp Repair V3: " + source.name + " / " + pair.Key + " direct sample: " + count + " moving bones.");
                    if (count == 0) Debug.LogWarning("Imp Repair V3: no bone movement detected for " + pair.Key + ". See diagnostics before relying on this clip.");
                }
            }
            finally { Object.DestroyImmediate(probe); }
            var cc = root.AddComponent<CharacterController>();
            cc.height = TargetHeight;
            cc.radius = 0.38f;
            cc.center = Vector3.up * (TargetHeight / 2f);
            cc.skinWidth = 0.04f;
            cc.stepOffset = 0.2f;
            cc.minMoveDistance = 0f;
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            if (UnityEditorInternal.InternalEditorUtility.tags.Contains("Enemy")) root.tag = "Enemy";
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) root.layer = enemyLayer;
            if (enemyType != null)
            {
                var enemy = root.AddComponent(enemyType);
                var so = new SerializedObject(enemy);
                SetObject(so, "animator", animator);
                SetObject(so, "audioSource", audio);
                SetObject(so, "enemyModelForFlash", visual);
                SetFloat(so, "attackCooldown", Mathf.Max(1.9f, Mathf.Max(clips["Attack1"].length, clips["Attack2"].length) + 0.25f));
                SetFloat(so, "attackWindup", 0.55f);
                SetFloat(so, "deathDespawnDelay", Mathf.Max(2.4f, clips["Die"].length + 0.3f));
                SetFloat(so, "followSpeed", 2.6f);
                SetFloat(so, "patrolSpeed", 1.5f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new Exception("Could not save " + path);
            Debug.Log(source.name + " generated. Original mesh height: " + bounds.size.y.ToString("F2") + "; model scale: " + scale.ToString("F3"));
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void CopyMaterials(GameObject source, GameObject visual)
    {
        var original = source.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var match = original.FirstOrDefault(r => r.name == renderer.name);
            if (match != null && match.sharedMaterials.All(m => m != null)) renderer.sharedMaterials = match.sharedMaterials;
            else Debug.LogWarning("Imp Repair V3: keeping imported materials for " + renderer.name + " (no matching original renderer).");
        }
    }

    private static Bounds MeasureMesh(GameObject visual)
    {
        bool found = false;
        Bounds b = default;
        foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!renderer.sharedMesh) continue;
            var mesh = new Mesh();
            try
            {
                renderer.BakeMesh(mesh);
                var matrix = visual.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                foreach (var vertex in mesh.vertices)
                {
                    var p = matrix.MultiplyPoint3x4(vertex);
                    if (!found) { b = new Bounds(p, Vector3.zero); found = true; }
                    else b.Encapsulate(p);
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }
        if (!found || b.size.y < 0.001f || float.IsNaN(b.size.y) || float.IsInfinity(b.size.y))
            throw new Exception("Cannot measure creature's skinned geometry. Inspect source prefab and model import.");
        return b;
    }

    private static void SetObject(SerializedObject so, string name, Object value)
    {
        var p = so.FindProperty(name);
        if (p == null || p.propertyType != SerializedPropertyType.ObjectReference)
            { Debug.LogWarning("Imp Repair V3: EnemyController field missing: " + name); return; }
        p.objectReferenceValue = value;
    }
    private static void SetFloat(SerializedObject so, string name, float value)
    {
        var p = so.FindProperty(name);
        if (p == null || p.propertyType != SerializedPropertyType.Float)
            { Debug.LogWarning("Imp Repair V3: EnemyController float missing: " + name); return; }
        p.floatValue = value;
    }
}
#endif