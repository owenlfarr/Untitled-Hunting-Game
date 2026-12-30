using System;
using System.Numerics;
using System.Collections.Generic;
using Raylib_cs;
using static Raylib_cs.Raylib;
using static Ridge.M;
namespace Ridge
{
    public unsafe class DesktopDraw
    {
        // Geometry is immutable between uploads. Cache its bounds for every instance.
        sealed class CachedMesh
        {
            public readonly Vector3 center, half;
            public Mesh mesh;
            public bool uploaded;
            public CachedMesh(Geo g)
            {
                Vector3 lo = g.pos[0], hi = lo;
                foreach (var p in g.pos)
                {
                    lo = Vector3.Min(lo,p);
                    hi = Vector3.Max(hi,p);
                }
                center = (lo+hi)*.5f;
                half = (hi-lo)*.5f;
            }
        }
        readonly Dictionary<Geo, CachedMesh> meshes = new Dictionary<Geo, CachedMesh>();
        readonly Vector3[] planes = new Vector3[4];
        readonly Dictionary<string,int> uniforms = new Dictionary<string,int>();
        Shader shader, film; int filmId;
        RenderTexture2D target;
        View current;
        Material mat;
        int mode, loc;
        public static Color ColorOf(int c, int a = 255) => new Color((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)a);
        public DesktopDraw(View view)
        {
            current = view;
            view.mergeTrees = true;
            film = LoadShader(null, "Film.fs");
            filmId = GetShaderLocation(film, "film");
            view.draw = Render;
            view.release = Free;
            shader = LoadShader("Woods.vs", "Woods.fs");
            mat = LoadMaterialDefault();
            mat.Shader = shader;
            loc = GetShaderLocation(shader, "uMode");
        }
        void Free(Geo g)
        {
            if (meshes.Remove(g, out var m) && m.uploaded)
                UnloadMesh(m.mesh);
        }
        Mesh Make(Geo g)
        {
            Mesh a = new Mesh(g.Count, g.Count / 3);
            a.AllocVertices();
            a.AllocNormals();
            a.AllocColors();
            a.AllocTexCoords();
            var v = a.VerticesAs<Vector3>();
            var no = a.NormalsAs<Vector3>();
            var col = a.ColorsAs<Color>();
            Vector3 normal = Up;
            for (int i = 0; i < g.Count; i++)
            {
                if (i % 3 == 0)
                    normal = Safe(Vector3.Cross(g.pos[i + 1] - g.pos[i], g.pos[i + 2] - g.pos[i]));
                v[i] = g.pos[i];
                no[i] = normal;
                col[i] = ColorOf(g.col[i]);
            }
            UploadMesh(ref a, false);
            return a;
        }
        int Uniform(string name)
        {
            if (!uniforms.TryGetValue(name,out int id))
                uniforms[name] = id = GetShaderLocation(shader,name);
            return id;
        }
        void Set(string k, Vector3 x) => SetShaderValue(shader, Uniform(k), x, ShaderUniformDataType.Vec3);
        void Set4(string k, Vector4 x) => SetShaderValue(shader, Uniform(k), x, ShaderUniformDataType.Vec4);
        Vector3 Flip(Vector3 v) => new Vector3(v.X, v.Y, -v.Z);
        void CameraPlanes(View v, float aspect)
        {
            var forward = Safe(v.dir);
            var right = Safe(Vector3.Cross(Up,forward));
            var up = Vector3.Cross(forward,right);
            float slope = MathF.Tan(v.fov*MathF.PI/360f);
            planes[0] = forward*(slope*aspect)+right;
            planes[1] = forward*(slope*aspect)-right;
            planes[2] = forward*slope+up;
            planes[3] = forward*slope-up;
        }
        bool InView(CachedMesh m, Matrix4x4 transform)
        {
            var delta = Vector3.Transform(m.center,transform)-current.eye;
            var half = Vector3.Abs(new Vector3(transform.M11,transform.M12,transform.M13))*m.half.X
                     + Vector3.Abs(new Vector3(transform.M21,transform.M22,transform.M23))*m.half.Y
                     + Vector3.Abs(new Vector3(transform.M31,transform.M32,transform.M33))*m.half.Z;
            foreach (var plane in planes)
                if (Vector3.Dot(plane,delta)+Vector3.Dot(Vector3.Abs(plane),half)<-.05f) return false;
            return true;
        }
        public void Begin(View v)
        {
            current = v;
            int width = Math.Max(4, GetScreenWidth()), height = Math.Max(4, GetScreenHeight());
            if (!v.mobile)
            {
                // Bound the post-processing pass on high-DPI displays. HUD stays native.
                float scale = Math.Min(1f,MathF.Sqrt(2073600f / ((float)width*height)));
                width=(int)MathF.Round(width*scale);
                height=(int)MathF.Round(height*scale);
                if (target.Texture.Width != width || target.Texture.Height != height)
                {
                    if (target.Id != 0)
                        UnloadRenderTexture(target);
                    target = LoadRenderTexture(width, height);
                    SetTextureFilter(target.Texture, TextureFilter.Bilinear);
                    SetTextureWrap(target.Texture, TextureWrap.Clamp);
                }
                BeginTextureMode(target);
                ClearBackground(Color.Black);
            }
            CameraPlanes(v,(float)width/height);
            Set("uEye", Flip(v.eye));
            Set4("uLunar", new Vector4(v.crimson,0,0,0));
            Set("uSky", v.sky);
            Set("uMist", v.haze);
            Set("uSun", Flip(v.star));
            Set("uOrigin", Flip(v.beamOrigin));
            Set("uBeam", Flip(v.beam));
            Set("uLantern", Flip(v.lantern));
            Set("uBeacon", Flip(v.beacon));
            Set4("uCave",new Vector4(v.caveVolume.X,v.caveVolume.Y,-v.caveVolume.Z,v.caveVolume.W));
            Set4("uFire", new Vector4(Flip(v.fire), v.firePower));
            Set4("uParams", new Vector4(v.light, v.time, v.fog, v.flash));
            mode = -1;
            BeginMode3D(new Camera3D(Flip(v.eye), Flip(v.eye + v.dir), Up, v.fov, CameraProjection.Perspective));
            Rlgl.DisableBackfaceCulling();
        }
        public void End()
        {
            Rlgl.EnableBackfaceCulling();
            EndMode3D();
            if (!current.mobile)
            {
                EndTextureMode();
                BeginShaderMode(film);
                SetShaderValue(film, filmId, new Vector4(current.light, current.impact, 0, 0), ShaderUniformDataType.Vec4);
                DrawTexturePro(target.Texture, new Rectangle(0,0,target.Texture.Width,-target.Texture.Height),
                    new Rectangle(0,0,GetScreenWidth(),GetScreenHeight()), Vector2.Zero, 0, Color.White);
                EndShaderMode();
            }
        }
        void Render(Geo g, Matrix4x4 world, int fx)
        {
            if (g.Count == 0) return;
            if (!meshes.TryGetValue(g, out var m))
                meshes[g] = m = new CachedMesh(g);
            if (!InView(m,world)) return;
            if (!m.uploaded)
            {
                m.mesh = Make(g);
                m.uploaded = true;
            }
            if (mode != fx)
            {
                SetShaderValue(shader, loc, fx, ShaderUniformDataType.Int);
                mode = fx;
            }
            DrawMesh(m.mesh, mat, Matrix4x4.Transpose(world * Matrix4x4.CreateScale(1, 1, -1)));
        }
    }
}
