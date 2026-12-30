using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using Ridge.UnityClient;
using static Ridge.M;
using V3 = System.Numerics.Vector3;
namespace Ridge.Editor
{
    // Each .ridge file creates a native model prefab plus independently editable mesh
    // subassets. Runtime drawing and editor previews share the same geometry recipes.
    [ScriptedImporter(2, "ridge")]
    public sealed class RidgeModelImporter : ScriptedImporter
    {
        [Range(0, 3)] public int variant;
        [Range(0, 3)] public int season;
        public bool lowDetail;
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string name = Path.GetFileNameWithoutExtension(ctx.assetPath);
            var root = new GameObject(name);
            const string path = "Assets/Art/Swatch.shader";
            ctx.DependsOnSourceAsset(path);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            var mat = new Material(shader) { name = "Swatch" };
            ctx.AddObjectToAsset("pigment", mat);
            void Add(string part, Geo g, V3 pivot)
            {
                if (g.Count == 0)
                    return;
                var mesh = RidgeRenderer.Bake(g);
                mesh.name = part;
                ctx.AddObjectToAsset(part, mesh);
                var t = new GameObject(part);
                t.transform.SetParent(root.transform, false);
                t.transform.localPosition = RidgeRenderer.U(pivot);
                t.AddComponent<MeshFilter>().sharedMesh = mesh;
                t.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            if (Enum.TryParse<K>(name == "Bear" ? "BlackBear" : name, out K k))
            {
                var r = Art.Animal(k);
                var flip = V(-1, 1, 1);
                Add("Spine", r.core, V3.Zero);
                Add("Neck", r.head, r.neck);
                Add("Left front", r.left, r.shoulder * flip);
                Add("Right front", r.right, r.shoulder);
                Add("Left back", r.hindL, r.hip * flip);
                Add("Right back", r.hindR, r.hip);
                Add("Hollow jaw", r.extra, r.neck);
                if (k==K.Mothman) Add("Wings",Art.FoldedWings(),V3.Zero);
                root.transform.localScale = Vector3.one * r.size;
            }
            else if (name.StartsWith("World_"))
            {
                var id = (Node)Enum.Parse(typeof(Node), name.Substring(6));
                Add("Scenery", id >= Node.Cabin ? Art.Site(id) : Art.Plant(id, variant, lowDetail, season), V3.Zero);
            }
            else if (name.StartsWith("Build_"))
                Add("Frame", Art.Building((B)Enum.Parse(typeof(B), name.Substring(6))), V3.Zero);
            else if (name.StartsWith("Tool_"))
                Add("Equipment", Art.Tool((I)Enum.Parse(typeof(I), name.Substring(5))), V3.Zero);
            else
                Add("Rucksack", Art.Pack(), V3.Zero);
            ctx.AddObjectToAsset("root", root);
            ctx.SetMainObject(root);
        }
        [MenuItem("Untitled Hunting Game/Inspect models in a new scene")]
        public static void Gallery()
        {
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects);
            int n = 0;
            foreach (string relative in Directory.GetFiles("Assets/Art/Models", "*.ridge"))
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(relative.Replace('\\', '/'));
                if (source == null)
                    continue;
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(source);
                obj.transform.position = new Vector3((n % 8) * 8, 0, (n / 8) * 8);
                n++;
            }
            if (SceneView.lastActiveSceneView)
                SceneView.lastActiveSceneView.LookAt(new Vector3(23, 2, 21), Quaternion.Euler(28, -156, 0), 37);
        }
    }
}
