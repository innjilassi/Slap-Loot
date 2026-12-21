using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace SlapGame.EditorTools
{
    public class EnvironmentColliderReplicator : EditorWindow
    {
        public GameObject OriginalEnvironment;   // Scene side (has meshes)
        public GameObject ReplicatedEnvironment; // SubScene side (has colliders)
        public LayerMask TargetLayer;
        public bool CreateMissingSceneNodes = true;
        public bool SkipDisabledColliders = true;
        public bool SkipRemovedOverrides = true;
        public bool MeshFallbackForNoCollider = false;

        [MenuItem("Tools/SlapGame/Replicate Environment Colliders")]
        public static void ShowWindow()
        {
            GetWindow<EnvironmentColliderReplicator>("Collider Replicator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Environment ↔ DOTS Collider Proxy", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            OriginalEnvironment = (GameObject)EditorGUILayout.ObjectField(
                "Original Environment (Scene)", OriginalEnvironment, typeof(GameObject), true);
            ReplicatedEnvironment = (GameObject)EditorGUILayout.ObjectField(
                "Replicated (SubScene)", ReplicatedEnvironment, typeof(GameObject), true);
            TargetLayer = EditorGUILayout.LayerField("Target Layer", TargetLayer);
            CreateMissingSceneNodes = EditorGUILayout.Toggle(
                "Create Missing Scene Nodes", CreateMissingSceneNodes);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Collider Filtering", EditorStyles.boldLabel);
            SkipDisabledColliders = EditorGUILayout.Toggle("Skip Disabled Colliders", SkipDisabledColliders);
            SkipRemovedOverrides = EditorGUILayout.Toggle("Skip Removed Prefab Overrides", SkipRemovedOverrides);
            MeshFallbackForNoCollider = EditorGUILayout.Toggle(
                "Mesh Box Fallback (no collider)", MeshFallbackForNoCollider);

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Scene → SubScene", EditorStyles.boldLabel);
            if (GUILayout.Button("Create New Replica", GUILayout.Height(26)))
            {
                if (OriginalEnvironment != null) CreateNewReplica();
            }
            if (GUILayout.Button("Update Existing Replica", GUILayout.Height(26)))
            {
                if (OriginalEnvironment != null && ReplicatedEnvironment != null) UpdateExistingReplica();
            }

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("SubScene → Scene", EditorStyles.boldLabel);
            if (GUILayout.Button("Create New Colliders on Scene Side", GUILayout.Height(26)))
            {
                if (OriginalEnvironment != null && ReplicatedEnvironment != null) CreateNewCollidersOnScene();
            }
            if (GUILayout.Button("Update Existing Colliders on Scene Side", GUILayout.Height(26)))
            {
                if (OriginalEnvironment != null && ReplicatedEnvironment != null) ApplyCollidersBack();
            }

            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Diagnostics", EditorStyles.boldLabel);
            if (GUILayout.Button("Dump Both Hierarchies to Console", GUILayout.Height(24)))
            {
                if (OriginalEnvironment != null && ReplicatedEnvironment != null)
                {
                    DumpHierarchy(ReplicatedEnvironment.transform, "PROXY");
                    DumpHierarchy(OriginalEnvironment.transform, "SCENE");
                }
            }
            if (GUILayout.Button("Dump Removed Prefab Overrides (Scene)", GUILayout.Height(24)))
            {
                if (OriginalEnvironment != null)
                    DumpRemovedOverrides(OriginalEnvironment.transform, "SCENE");
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Scene → SubScene: mirrors the scene hierarchy (names + transforms) and adds colliders only.\n" +
                "SubScene → Scene: transfers collider settings from the proxy back onto the scene objects.\n" +
                "\n" +
                "Create = non-destructive (skips nodes that already have a collider).\n" +
                "Update = authoritative (removes existing colliders, then re-adds from source).\n" +
                "\n" +
                "When 'Create Missing Scene Nodes' is on, any proxy node with no scene " +
                "counterpart gets an empty GameObject created at the correct parent path.\n" +
                "\n" +
                "Collider Filtering:\n" +
                "• Skip Disabled Colliders — ignores colliders with the enabled checkbox off.\n" +
                "• Skip Removed Prefab Overrides — ignores colliders that exist on the prefab " +
                "asset but were removed via an override on this instance.\n" +
                "• Mesh Box Fallback — opt-in: nodes with a MeshFilter but no collider get a BoxCollider " +
                "from mesh bounds. Leave OFF to avoid inventing colliders on nodes whose collider was removed.",
                MessageType.Info);
        }

        // ====================================================================
        // Scene -> SubScene
        // ====================================================================

        private void CreateNewReplica()
        {
            GameObject replicatedRoot = new GameObject(OriginalEnvironment.name + "_Colliders");
            Undo.RegisterCreatedObjectUndo(replicatedRoot, "Create Collision Proxy");

            replicatedRoot.layer = TargetLayer;
            replicatedRoot.transform.SetParent(OriginalEnvironment.transform.parent, false);
            replicatedRoot.transform.localPosition = OriginalEnvironment.transform.localPosition;
            replicatedRoot.transform.localRotation = OriginalEnvironment.transform.localRotation;
            replicatedRoot.transform.localScale = OriginalEnvironment.transform.localScale;

            foreach (var col in GetEffectiveColliders(OriginalEnvironment))
                CopyCollider(col, replicatedRoot);

            CopyHierarchy(OriginalEnvironment.transform, replicatedRoot.transform);

            ReplicatedEnvironment = replicatedRoot;
            Selection.activeGameObject = replicatedRoot;
            EditorSceneManager.MarkSceneDirty(replicatedRoot.scene);

            Debug.Log("[Replicator] Created new collision proxy. Drag it into your SubScene, then assign it to the Replicated field.");
        }

        private void UpdateExistingReplica()
        {
            for (int i = ReplicatedEnvironment.transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(ReplicatedEnvironment.transform.GetChild(i).gameObject);

            foreach (var c in ReplicatedEnvironment.GetComponents<Collider>())
                DestroyImmediate(c);

            ReplicatedEnvironment.layer = TargetLayer;
            ReplicatedEnvironment.transform.localPosition = OriginalEnvironment.transform.localPosition;
            ReplicatedEnvironment.transform.localRotation = OriginalEnvironment.transform.localRotation;
            ReplicatedEnvironment.transform.localScale = OriginalEnvironment.transform.localScale;

            foreach (var col in GetEffectiveColliders(OriginalEnvironment))
                CopyCollider(col, ReplicatedEnvironment);

            CopyHierarchy(OriginalEnvironment.transform, ReplicatedEnvironment.transform);

            EditorSceneManager.MarkSceneDirty(ReplicatedEnvironment.scene);
            Debug.Log($"[Replicator] Updated collision proxy: {ReplicatedEnvironment.name}");
        }

        private void CopyHierarchy(Transform source, Transform destination)
        {
            for (int i = 0; i < source.childCount; i++)
            {
                Transform childSource = source.GetChild(i);

                GameObject childDest = new GameObject(childSource.name);
                childDest.layer = TargetLayer;
                childDest.transform.SetParent(destination, false);

                childDest.transform.localPosition = childSource.localPosition;
                childDest.transform.localRotation = childSource.localRotation;
                childDest.transform.localScale = childSource.localScale;

                var cols = GetEffectiveColliders(childSource.gameObject);
                if (cols.Length > 0)
                {
                    foreach (var col in cols)
                        CopyCollider(col, childDest);
                }
                else if (MeshFallbackForNoCollider)
                {
                    MeshFilter mf = childSource.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var box = childDest.AddComponent<BoxCollider>();
                        box.center = mf.sharedMesh.bounds.center;
                        box.size = mf.sharedMesh.bounds.size;
                        box.isTrigger = false;
                    }
                }

                CopyHierarchy(childSource, childDest.transform);
            }
        }

        // ====================================================================
        // SubScene -> Scene
        // ====================================================================

        private void CreateNewCollidersOnScene()
        {
            var claimed = new HashSet<Transform>();
            int added = CreateRecursive(ReplicatedEnvironment.transform, OriginalEnvironment.transform, "", claimed);
            EditorSceneManager.MarkSceneDirty(OriginalEnvironment.scene);
            Debug.Log($"[Replicator] Added {added} collider(s) to '{OriginalEnvironment.name}'.");
        }

        private int CreateRecursive(Transform proxyNode, Transform sceneNode, string proxyPath, HashSet<Transform> claimed)
        {
            int added = 0;

            var proxyColliders = proxyNode.GetComponents<Collider>();
            if (proxyColliders.Length > 0 && GetEffectiveColliders(sceneNode.gameObject).Length == 0)
            {
                foreach (var col in proxyColliders)
                {
                    CopyCollider(col, sceneNode.gameObject);
                    added++;
                }
            }

            for (int i = 0; i < proxyNode.childCount; i++)
            {
                Transform proxyChild = proxyNode.GetChild(i);
                string childPath = proxyPath.Length == 0 ? proxyChild.name : proxyPath + "/" + proxyChild.name;
                Transform sceneChild = ResolveOrCreate(proxyChild, sceneNode, i, childPath, claimed);

                if (sceneChild != null)
                    added += CreateRecursive(proxyChild, sceneChild, childPath, claimed);
            }

            return added;
        }

        private void ApplyCollidersBack()
        {
            var claimed = new HashSet<Transform>();
            int updated = ApplyRecursive(ReplicatedEnvironment.transform, OriginalEnvironment.transform, "", claimed);
            EditorSceneManager.MarkSceneDirty(OriginalEnvironment.scene);
            Debug.Log($"[Replicator] Updated {updated} collider(s) on '{OriginalEnvironment.name}'.");
        }

        private int ApplyRecursive(Transform proxyNode, Transform sceneNode, string proxyPath, HashSet<Transform> claimed)
        {
            int updated = 0;

            var proxyColliders = proxyNode.GetComponents<Collider>();
            if (proxyColliders.Length > 0)
            {
                foreach (var c in GetEffectiveColliders(sceneNode.gameObject))
                    DestroyImmediate(c);

                foreach (var col in proxyColliders)
                {
                    CopyCollider(col, sceneNode.gameObject);
                    updated++;
                }
            }

            for (int i = 0; i < proxyNode.childCount; i++)
            {
                Transform proxyChild = proxyNode.GetChild(i);
                string childPath = proxyPath.Length == 0 ? proxyChild.name : proxyPath + "/" + proxyChild.name;
                Transform sceneChild = ResolveOrCreate(proxyChild, sceneNode, i, childPath, claimed);

                if (sceneChild != null)
                    updated += ApplyRecursive(proxyChild, sceneChild, childPath, claimed);
            }

            return updated;
        }

        // ====================================================================
        // Resolution
        // ====================================================================

        private Transform ResolveOrCreate(Transform proxyChild, Transform sceneParent, int fallbackIndex,
                                          string childPath, HashSet<Transform> claimed)
        {
            Transform match = FindMatchingChild(sceneParent, proxyChild, fallbackIndex, claimed);
            if (match != null)
            {
                claimed.Add(match);
                return match;
            }

            match = FindByPath(OriginalEnvironment.transform, childPath, claimed);
            if (match != null)
            {
                claimed.Add(match);
                Debug.Log($"[Replicator] Path-fallback matched '{childPath}' (was reparented).");
                return match;
            }

            if (!CreateMissingSceneNodes)
            {
                Debug.Log($"[Replicator] Skipping '{proxyChild.name}' (no matching scene node at '{childPath}', creation disabled).");
                return null;
            }

            GameObject created = new GameObject(proxyChild.name);
            created.transform.SetParent(sceneParent, false);
            created.transform.localPosition = proxyChild.localPosition;
            created.transform.localRotation = proxyChild.localRotation;
            created.transform.localScale = proxyChild.localScale;
            created.layer = proxyChild.gameObject.layer;

            Undo.RegisterCreatedObjectUndo(created, $"Create Missing Scene Node '{proxyChild.name}'");
            EditorSceneManager.MarkSceneDirty(created.scene);

            claimed.Add(created.transform);
            Debug.Log($"[Replicator] Created missing scene node '{childPath}' under '{sceneParent.name}'.");
            return created.transform;
        }

        private Transform FindMatchingChild(Transform parent, Transform proxyChild, int fallbackIndex, HashSet<Transform> claimed)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (!claimed.Contains(c) && c.name == proxyChild.name) return c;
            }

            string normProxy = NormalizeName(proxyChild.name);
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (!claimed.Contains(c) && NormalizeName(c.name) == normProxy) return c;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (claimed.Contains(c)) continue;
                if (IsTokenPrefix(proxyChild.name, c.name) || IsTokenPrefix(c.name, proxyChild.name))
                    return c;
            }

            if (fallbackIndex < parent.childCount)
            {
                Transform c = parent.GetChild(fallbackIndex);
                if (!claimed.Contains(c)) return c;
            }

            return null;
        }

        private static bool IsTokenPrefix(string prefix, string full)
        {
            if (prefix == full) return true;
            if (prefix.Length >= full.Length) return false;
            if (!full.StartsWith(prefix)) return false;

            char next = full[prefix.Length];
            return next == '_' || next == '-' || next == '.' || next == ' ' ||
                   next == '(' || next == '[' || next == '/';
        }

        private Transform FindByPath(Transform sceneRoot, string relativePath, HashSet<Transform> claimed)
        {
            if (string.IsNullOrEmpty(relativePath)) return sceneRoot;

            string[] parts = relativePath.Split('/');
            Transform current = sceneRoot;
            foreach (var part in parts)
            {
                Transform next = null;
                for (int i = 0; i < current.childCount; i++)
                {
                    Transform c = current.GetChild(i);
                    if (claimed.Contains(c)) continue;
                    if (c.name == part) { next = c; break; }
                }
                if (next == null) return null;
                current = next;
            }
            return current;
        }

        // ====================================================================
        // Effective collider resolution (prefab-override safe)
        // ====================================================================

        private Collider[] GetEffectiveColliders(GameObject go)
        {
            var instanceColliders = go.GetComponents<Collider>();
            if (instanceColliders.Length == 0) return instanceColliders;

            if (!PrefabUtility.IsPartOfPrefabInstance(go))
            {
                if (!SkipDisabledColliders) return instanceColliders;
                var filtered = new List<Collider>(instanceColliders.Length);
                foreach (var c in instanceColliders)
                    if (c != null && c.enabled) filtered.Add(c);
                return filtered.ToArray();
            }

            var removedAssetColliders = new HashSet<Component>();
            if (SkipRemovedOverrides)
            {
                foreach (var rc in PrefabUtility.GetRemovedComponents(go))
                    if (rc.assetComponent is Collider)
                        removedAssetColliders.Add(rc.assetComponent);
            }

            var result = new List<Collider>(instanceColliders.Length);
            foreach (var instCol in instanceColliders)
            {
                if (instCol == null) continue;
                if (SkipDisabledColliders && !instCol.enabled) continue;

                if (removedAssetColliders.Count > 0)
                {
                    var assetCol = PrefabUtility.GetCorrespondingObjectFromSource(instCol);
                    if (assetCol != null && removedAssetColliders.Contains(assetCol))
                        continue;
                }

                result.Add(instCol);
            }

            return result.ToArray();
        }

        // ====================================================================
        // Collider copy
        // ====================================================================

        private void CopyCollider(Collider col, GameObject destination)
        {
            switch (col)
            {
                case BoxCollider box:
                {
                    var c = destination.AddComponent<BoxCollider>();
                    c.center = box.center;
                    c.size = box.size;
                    c.isTrigger = box.isTrigger;
                    c.sharedMaterial = box.sharedMaterial;
                    break;
                }
                case SphereCollider sphere:
                {
                    var c = destination.AddComponent<SphereCollider>();
                    c.center = sphere.center;
                    c.radius = sphere.radius;
                    c.isTrigger = sphere.isTrigger;
                    c.sharedMaterial = sphere.sharedMaterial;
                    break;
                }
                case CapsuleCollider capsule:
                {
                    var c = destination.AddComponent<CapsuleCollider>();
                    c.center = capsule.center;
                    c.radius = capsule.radius;
                    c.height = capsule.height;
                    c.direction = capsule.direction;
                    c.isTrigger = capsule.isTrigger;
                    c.sharedMaterial = capsule.sharedMaterial;
                    break;
                }
                case MeshCollider meshCol:
                {
                    var c = destination.AddComponent<MeshCollider>();
                    c.sharedMesh = meshCol.sharedMesh;
                    c.convex = meshCol.convex;
                    c.isTrigger = meshCol.isTrigger;
                    c.sharedMaterial = meshCol.sharedMaterial;
                    break;
                }
                default:
                    Debug.LogWarning($"[Replicator] Unsupported collider type: {col.GetType().Name} on '{col.name}'.");
                    break;
            }
        }

        private static string NormalizeName(string name)
        {
            int idx = name.LastIndexOf(" (", System.StringComparison.Ordinal);
            if (idx > 0 && name.EndsWith(")"))
                return name.Substring(0, idx);
            return name;
        }

        // ====================================================================
        // Diagnostics
        // ====================================================================

        private void DumpHierarchy(Transform t, string label, int depth = 0)
        {
            var effective = GetEffectiveColliders(t.gameObject).Length;
            var raw = t.GetComponents<Collider>().Length;
            Debug.Log($"[{label}] {new string('-', depth * 2)}{t.name}  " +
                      $"(idx {t.GetSiblingIndex()}, effective {effective}, raw {raw})");
            for (int i = 0; i < t.childCount; i++)
                DumpHierarchy(t.GetChild(i), label, depth + 1);
        }

        private void DumpRemovedOverrides(Transform root, string label)
        {
            int found = 0;
            DumpRemovedOverridesRecursive(root, label, ref found);
            Debug.Log($"[{label}] Removed collider overrides: {found}");
        }

        private void DumpRemovedOverridesRecursive(Transform t, string label, ref int found)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
            {
                foreach (var rc in PrefabUtility.GetRemovedComponents(t.gameObject))
                {
                    if (rc.assetComponent is Collider)
                    {
                        found++;
                        Debug.Log($"[{label}] {t.name}: removed {rc.assetComponent.GetType().Name}");
                    }
                }
            }

            for (int i = 0; i < t.childCount; i++)
                DumpRemovedOverridesRecursive(t.GetChild(i), label, ref found);
        }
    }
}