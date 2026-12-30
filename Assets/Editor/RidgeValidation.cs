using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Ridge.Editor
{
    public static class RidgeValidation
    {
        [MenuItem("Untitled Hunting Game/Check project")]
        public static void Validate()
        {
            void Check(bool ok, string item)
            {
                if (!ok)
                    throw new InvalidDataException(item);
            }
            Check(AssetDatabase.LoadAssetAtPath<SceneAsset>(RidgeBuild.Scene) != null, "Missing expedition scene");
            Check(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == RidgeBuild.Scene), "Add the expedition scene to Build Settings");
            foreach (string name in new[] { "Ridge", "Letterpress", "Film" })
            {
                var shader = Resources.Load<Shader>(name);
                Check(shader != null && !ShaderUtil.ShaderHasError(shader), "Check shader " + name);
            }
            foreach (Sfx effect in Enum.GetValues(typeof(Sfx)))
                Check(Resources.Load<AudioClip>("Sounds/" + effect) != null, "Missing audio " + effect);
            Check(Resources.Load<Texture2D>("Textures/Print") != null, "Missing HUD atlas");
            int models = 0;
            foreach (var file in Directory.GetFiles("Assets/Art/Models", "*.ridge"))
            {
                var obj = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
                Check(obj != null && obj.GetComponentsInChildren<MeshFilter>().Length > 0, "Model import failed: " + file);
                models++;
            }
            Check(models == 88, "Expected 88 study models");
            var sim = new Simulation(7524);
            var host = sim.Join("Maple");
            var guest = sim.Join("Birch");
            guest.Hurt(150);
            sim.Do(host, new Controls { action = Act.Use });
            Check(guest.Alive, "Revival failed");
            sim.s.clock = sim.s.NightEnd - .01f;
            sim.Tick(.025f);
            var copy = Codec.Decode<Run>(Codec.Encode(sim.s));
            Check(copy.players.Count == 2 && copy.day == 2, "Save and dawn check failed");
            Debug.Log("Untitled Hunting Game project checks passed.");
        }
    }
}
