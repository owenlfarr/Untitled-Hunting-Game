using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Mat = System.Numerics.Matrix4x4;
using V3 = System.Numerics.Vector3;
namespace Ridge.UnityClient
{
    public sealed class RidgeRenderer : IDisposable
    {
        readonly Game game;
        readonly Camera camera;
        readonly Dictionary<Geo, Mesh> meshes = new Dictionary<Geo, Mesh>();
        class Batch
        {
            public Mesh mesh; public Material mat; public Matrix4x4[] data = new Matrix4x4[8]; public int count;
        }
        readonly Dictionary<(Geo, int), Batch> batches = new Dictionary<(Geo, int), Batch>();
        readonly Material[] mats = new Material[21];
        readonly Material letters;
        readonly Mesh hud;
        float comfort;
        readonly Optics optics = new Optics();
        bool shareWorld;
        void EndWorld()
        {
            if (!shareWorld) return;
            // Submit distant scenery to both cameras, then restrict arms and UI to the headset.
            foreach (var batch in batches.Values) Flush(batch);
            shareWorld = false;
        }
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> coords = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        public static Vector3 U(V3 p) => new Vector3(p.X, p.Y, p.Z);
        public static V3 N(Vector3 p) => new V3(p.x, p.y, p.z);
        static Color32 C(int c, int a = 255) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)a);
        public static Matrix4x4 Matrix(Mat m) => new Matrix4x4(
            new Vector4(m.M11, m.M12, m.M13, m.M14), new Vector4(m.M21, m.M22, m.M23, m.M24),
            new Vector4(m.M31, m.M32, m.M33, m.M34), new Vector4(m.M41, m.M42, m.M43, m.M44));
        public RidgeRenderer(Camera cam, Game app)
        {
            camera = cam;
            game = app;
            var shader = Resources.Load<Shader>("Ridge");
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i] = new Material(shader) { enableInstancing = true };
                m.SetFloat("uMode", i);
                if (i == 4 || i == 6 || i == 7 || i >= 9)
                {
                    m.SetFloat("_ZWrite", 0);
                    m.renderQueue = 3000;
                }
                else
                    m.renderQueue = i == 1 ? 2450 : i == 3 ? 2410 : 2000;
            }
            letters = new Material(Resources.Load<Shader>("Letterpress"));
            var tex = Resources.Load<Texture2D>("Textures/Print");
            tex.filterMode = FilterMode.Bilinear;
            letters.mainTexture = tex;
            hud = new Mesh { name = "Ranger HUD" };
            hud.MarkDynamic();
            app.view.draw = Queue;
            app.view.worldComplete = EndWorld;
            app.view.release = Free;
        }
        public static Mesh Bake(Geo g)
        {
            var mesh = new Mesh { name = "Ridge mesh" };
            if (g.Count > 65534)
                mesh.indexFormat = IndexFormat.UInt32;
            var points = new Vector3[g.Count];
            var ids = new int[g.Count];
            var cs = new Color32[g.Count];
            for (int i = 0; i < g.Count; i++)
            {
                points[i] = U(g.pos[i]);
                ids[i] = i;
                cs[i] = C(g.col[i]);
            }
            mesh.vertices = points;
            mesh.colors32 = cs;
            mesh.triangles = ids;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        void Free(Geo g)
        {
            if (meshes.TryGetValue(g, out var mesh))
            {
                UnityEngine.Object.Destroy(mesh);
                meshes.Remove(g);
            }
            for (int i = 0; i < mats.Length; i++)
                batches.Remove((g, i));
        }
        void Queue(Geo g, Mat world, int fx)
        {
            if (!batches.TryGetValue((g, fx), out Batch b))
            {
                if (!meshes.TryGetValue(g, out Mesh mesh))
                {
                    mesh = Bake(g);
                    mesh.UploadMeshData(true);
                    meshes[g] = mesh;
                }
                b = new Batch { mesh = mesh, mat = mats[fx] };
                batches[(g, fx)] = b;
            }
            if (b.count == b.data.Length)
                Array.Resize(ref b.data, b.count * 2);
            b.data[b.count++] = Matrix(world);
            if (b.count >= 512)
                Flush(b);
        }
        void Flush(Batch b)
        {
            if (b.count == 0)
                return;
            // The XR pipeline handles the eye instances. Use regular mesh draws
            // for repeated props, with distant vegetation grouped by terrain tile.
            if (!game.vr && b.count > 1 && SystemInfo.supportsInstancing)
                Graphics.DrawMeshInstanced(b.mesh, 0, b.mat, b.data, b.count, null, ShadowCastingMode.Off, false, 0, camera, LightProbeUsage.Off);
            else
                for (int i = 0; i < b.count; i++)
                    Graphics.DrawMesh(b.mesh, b.data[i], b.mat, 0, shareWorld ? null : camera, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
            b.count = 0;
        }
        public void Frame(Matrix4x4? panel = null)
        {
            View v = game.view;
            float moving = Mathf.Clamp01(Mathf.Abs(game.k.x)+Mathf.Abs(game.k.y));
            comfort = Mathf.MoveTowards(comfort,game.vr && game.Captured && game.settings.comfort ? moving*.57f : 0, Time.unscaledDeltaTime*2.8f);
            foreach (var m in mats)
            {
                m.SetVector("uEye", U(v.eye));
                m.SetVector("uPeak", U(v.nearPeak));
                m.SetVector("uPeakB", U(v.secondPeak));
                m.SetVector("uComfort", new Vector4(v.dir.X,v.dir.Y,v.dir.Z,comfort));
                m.SetVector("uMist", U(v.haze));
                m.SetVector("uLunar", new Vector4(v.crimson,0,0,0));
                m.SetVector("uSky", U(v.sky));
                m.SetVector("uSun", U(v.star));
                m.SetVector("uBeam", U(v.beam));
                m.SetVector("uOrigin", U(v.beamOrigin));
                var cave = v.caveVolume;
                m.SetVector("uCave",new Vector4(cave.X,cave.Y,cave.Z,cave.W));
                m.SetVector("uParams", new Vector4(v.light, v.time, v.fog, v.flash));
                m.SetVector("uLantern", U(v.lantern));
                m.SetVector("uBeacon", U(v.beacon));
                m.SetVector("uFire", new Vector4(v.fire.X, v.fire.Y, v.fire.Z, v.firePower));
            }
            optics.Begin(game,camera);
            shareWorld = optics.Active;
            game.Paint();
            optics.Draw(camera);
            if (game.vr && panel.HasValue)
            {
                var pose = panel.Value;
                var rotation = pose.rotation;
                var pos = pose.MultiplyPoint3x4(Vector3.zero);
                if (game.watchDrawn && game.Self.Alive)
                {
                    int wrist = game.settings.left ? 8 : 2;
                    var hand = U(v.joints[wrist]);
                    var forearm = Vector3.MoveTowards(hand,U(v.joints[wrist-1]),.123f);
                    pos = forearm + (camera.transform.position-forearm).normalized*.104f;
                    var look=pos-camera.transform.position;
                    if(look.sqrMagnitude>.001f) rotation=Quaternion.LookRotation(look,camera.transform.up);
                    panel=Matrix4x4.TRS(pos,rotation,new Vector3(.15f,.084375f,1));
                }
                float scale = game.watchDrawn ? 1 : pose.lossyScale.y/1.04f;
                v.Furniture(Mat.CreateScale(scale)*Mat.CreateFromQuaternion(new System.Numerics.Quaternion(rotation.x,rotation.y,rotation.z,rotation.w))*Mat.CreateTranslation(N(pos)),
                    game.watchDrawn, game.page==Page.Title);
            }
            foreach (var b in batches.Values)
                Flush(b);
            Panel(panel);
        }
        void Panel(Matrix4x4? fixedPose)
        {
            if (game.vr && !fixedPose.HasValue) return;
            letters.SetInt("_DepthTest",(int)(game.vr && (game.watchDrawn || game.page == Page.Title) ? CompareFunction.LessEqual : CompareFunction.Always));
            vertices.Clear();
            coords.Clear();
            colors.Clear();
            indices.Clear();
            foreach (var q in game.ui)
            {
                int n = vertices.Count;
                void Corner(float u, float v)
                {
                    vertices.Add(new Vector3((q.x + u * q.w) / 1280 - .5f, .5f - (q.y + v * q.h) / 720, 0));
                    coords.Add(new Vector2((q.sx + q.sw * u) / 1024, 1 - (q.sy + q.sh * v) / 1024));
                    colors.Add(C(q.color, q.alpha));
                }
                Corner(0, 0);
                Corner(1, 0);
                Corner(1, 1);
                Corner(0, 1);
                indices.Add(n);
                indices.Add(n + 1);
                indices.Add(n + 2);
                indices.Add(n + 2);
                indices.Add(n + 3);
                indices.Add(n);
            }
            if (indices.Count == 0)
                return;
            hud.Clear();
            hud.SetVertices(vertices);
            hud.SetUVs(0, coords);
            hud.SetColors(colors);
            hud.SetTriangles(indices, 0);
            var cam = camera.transform;
            float z = game.vr ? 1.39f : .32f;
            float h = game.vr ? 1.04f : 2 * z * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float w = game.vr ? 1.8488889f : h * camera.aspect;
            var matrix = fixedPose ?? Matrix4x4.TRS(cam.position + cam.forward * z, cam.rotation, new Vector3(w, h, 1));
            if (!game.watchDrawn && fixedPose.HasValue && game.k.mx >= 0 && game.k.mx < 1280 && game.k.my >= 0 && game.k.my < 720)
            {
                var hand = U(game.k.hand) + (game.renderBase.HasValue ? U(game.renderBase.Value) : cam.position - U(game.k.eye));
                var hit = matrix.MultiplyPoint3x4(new Vector3(game.k.mx / 1280 - .5f, .5f - game.k.my / 720, 0));
                game.view.MenuRay(N(hand), N(hit));
                foreach (var b in batches.Values) Flush(b);
            }
            Graphics.DrawMesh(hud, matrix, letters, 0, camera, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }
        public void Dispose()
        {
            optics.Dispose();
            game.view.worldComplete = null;
            foreach (var mesh in meshes.Values)
                UnityEngine.Object.Destroy(mesh);
            foreach (var m in mats)
                UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(hud);
            UnityEngine.Object.Destroy(letters);
        }
    }
}
