using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace SlapGame.EditorTools
{
    public class EnvironmentColliderReplicator : EditorWindow
    {
        public GameObject OriginalEnvironment;
        public GameObject ReplicatedEnvironment;
        public LayerMask TargetLayer;

        [MenuItem("Tools/SlapGame/Replicate Environment Colliders")]
        public static void ShowWindow()
        {
            GetWindow<EnvironmentColliderReplicator>("Collider Replicator");
        }

        private void OnGUI()
        {
            GUILayout.Label("Environment to DOTS Collider Proxy", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            OriginalEnvironment = (GameObject)EditorGUILayout.ObjectField("Original Environment", OriginalEnvironment, typeof(GameObject), true);
            ReplicatedEnvironment = (GameObject)EditorGUILayout.ObjectField("Replicated (SubScene)", ReplicatedEnvironment, typeof(GameObject), true);
            
            TargetLayer = EditorGUILayout.LayerField("Target Layer", TargetLayer);

            EditorGUILayout.Space();
            if (GUILayout.Button("Create New Replica", GUILayout.Height(30)))
            {
                if (OriginalEnvironment == null) return;
                CreateNewReplica();
            }

            if (GUILayout.Button("Update Existing Replica", GUILayout.Height(30)))
            {
                if (OriginalEnvironment == null || ReplicatedEnvironment == null) return;
                UpdateExistingReplica();
            }
        }

        private void CreateNewReplica()
        {
            GameObject replicatedRoot = new GameObject(OriginalEnvironment.name + "_Colliders");
            Undo.RegisterCreatedObjectUndo(replicatedRoot, "Create Collision Proxy");
            
            // Match root transform
            replicatedRoot.transform.position = OriginalEnvironment.transform.position;
            replicatedRoot.transform.rotation = OriginalEnvironment.transform.rotation;
            replicatedRoot.transform.localScale = OriginalEnvironment.transform.localScale;
            replicatedRoot.layer = TargetLayer;

            // Replicate children
            CopyHierarchy(OriginalEnvironment.transform, replicatedRoot.transform);

            ReplicatedEnvironment = replicatedRoot;
            Selection.activeGameObject = replicatedRoot;

            Debug.Log($"[Replicator] Created new collision proxy. Drag it into your SubScene, then assign it to the Replicated field.");
        }

        private void UpdateExistingReplica()
        {
            // 1. Clear existing children
            for (int i = ReplicatedEnvironment.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(ReplicatedEnvironment.transform.GetChild(i).gameObject);
            }

            // 2. Match root transform
            ReplicatedEnvironment.transform.position = OriginalEnvironment.transform.position;
            ReplicatedEnvironment.transform.rotation = OriginalEnvironment.transform.rotation;
            ReplicatedEnvironment.transform.localScale = OriginalEnvironment.transform.localScale;
            ReplicatedEnvironment.layer = TargetLayer;

            // 3. Rebuild hierarchy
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

                SetupColliders(childSource.gameObject, childDest);

                CopyHierarchy(childSource, childDest.transform);
            }
        }

        private void SetupColliders(GameObject source, GameObject destination)
        {
            Collider[] sourceColliders = source.GetComponents<Collider>();

            if (sourceColliders.Length > 0)
            {
                foreach (var col in sourceColliders)
                {
                    // Copy BoxCollider
                    if (col is BoxCollider box)
                    {
                        var newBox = destination.AddComponent<BoxCollider>();
                        newBox.center = box.center;
                        newBox.size = box.size;
                        newBox.isTrigger = box.isTrigger; // Mimic Trigger
                        newBox.sharedMaterial = box.sharedMaterial; // Mimic Physics Material
                    }
                    // Copy SphereCollider
                    else if (col is SphereCollider sphere)
                    {
                        var newSphere = destination.AddComponent<SphereCollider>();
                        newSphere.center = sphere.center;
                        newSphere.radius = sphere.radius;
                        newSphere.isTrigger = sphere.isTrigger;
                        newSphere.sharedMaterial = sphere.sharedMaterial;
                    }
                    // Copy CapsuleCollider
                    else if (col is CapsuleCollider capsule)
                    {
                        var newCapsule = destination.AddComponent<CapsuleCollider>();
                        newCapsule.center = capsule.center;
                        newCapsule.radius = capsule.radius;
                        newCapsule.height = capsule.height;
                        newCapsule.direction = capsule.direction;
                        newCapsule.isTrigger = capsule.isTrigger;
                        newCapsule.sharedMaterial = capsule.sharedMaterial;
                    }
                    // Copy MeshCollider
                    else if (col is MeshCollider meshCol)
                    {
                        var newMeshCol = destination.AddComponent<MeshCollider>();
                        newMeshCol.sharedMesh = meshCol.sharedMesh;
                        newMeshCol.convex = meshCol.convex;
                        newMeshCol.isTrigger = meshCol.isTrigger;
                        newMeshCol.sharedMaterial = meshCol.sharedMaterial;
                    }
                }
            }
            else
            {
                // Fallback: if no collider exists, add a BoxCollider based on mesh bounds
                MeshFilter mf = source.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var newBox = destination.AddComponent<BoxCollider>();
                    newBox.center = mf.sharedMesh.bounds.center;
                    newBox.size = mf.sharedMesh.bounds.size;
                    newBox.isTrigger = false;
                }
            }
        }
    }
}