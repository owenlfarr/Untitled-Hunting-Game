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
        readonly Dictionary<Geo, Mesh> meshes = new Dictionary<Geo, Mesh>();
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
            if (meshes.Remove(g, out var m))
                UnloadMesh(m);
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
        void Set(string k, Vector3 x) => SetShaderValue(shader, GetShaderLocation(shader, k), x, ShaderUniformDataType.Vec3);
        void Set4(string k, Vector4 x) => SetShaderValue(shader, GetShaderLocation(shader, k), x, ShaderUniformDataType.Vec4);
        Vector3 Flip(Vector3 v) => new Vector3(v.X, v.Y, -v.Z);
        public void Begin(View v)
        {
            if (!v.mobile)
            {
                int width = Math.Max(4, GetScreenWidth()), height = Math.Max(4, GetScreenHeight());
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
            Set("uEye", Flip(v.eye));
            Set("uPeak", Flip(v.nearPeak));
            Set("uPeakB", Flip(v.secondPeak));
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
            if (!meshes.TryGetValue(g, out var m))
            {
                m = Make(g);
                meshes[g] = m;
            }
            if (mode != fx)
            {
                SetShaderValue(shader, loc, fx, ShaderUniformDataType.Int);
                mode = fx;
            }
            DrawMesh(m, mat, Matrix4x4.Transpose(world * Matrix4x4.CreateScale(1, 1, -1)));
        }
    }
}
