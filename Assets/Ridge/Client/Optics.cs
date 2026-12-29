using System;
using UnityEngine;
using UnityEngine.Rendering;
using static Ridge.UnityClient.RidgeRenderer;
using Object = UnityEngine.Object;

namespace Ridge.UnityClient
{
    // A narrow view of the shared scene, visible only on the glass of a raised tool.
    // Never change either eye projection or render the hunter into their own scope.
    sealed class Optics : IDisposable
    {
        Camera scope;
        float focus;
        RenderTexture texture;
        Material lens;
        Mesh quad;
        bool rifle;
        Matrix4x4 pose;
        public bool Active => scope && scope.enabled;

        void Create(Camera main)
        {
            texture = new RenderTexture(384,384,24,RenderTextureFormat.ARGB32)
            {
                name="Trail optics", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
            };
            texture.Create();
            scope = new GameObject("Trail optics").AddComponent<Camera>();
            scope.stereoTargetEye = StereoTargetEyeMask.None;
            scope.targetTexture = texture;
            scope.clearFlags = CameraClearFlags.SolidColor;
            scope.allowHDR = scope.allowMSAA = scope.useOcclusionCulling = false;
            scope.depth = main.depth - 1;
            scope.aspect = 1;
            scope.nearClipPlane = .12f;
            scope.farClipPlane = main.farClipPlane;
            lens = new Material(Resources.Load<Shader>("Eyepiece")) {mainTexture=texture};
            quad = new Mesh {name="Eyepiece"};
            quad.vertices = new [] { new Vector3(-1,-1,0), new Vector3(-1,1,0), new Vector3(1,1,0), new Vector3(1,-1,0) };
            quad.uv = new [] { Vector2.zero,Vector2.up,Vector2.one,Vector2.right };
            quad.triangles = new [] {0,1,2,2,3,0};
            quad.UploadMeshData(true);
        }

        public void Begin(Game game, Camera main)
        {
            if (!game.vr || !game.Captured || !game.Live || !game.Self.Alive || !game.k.right ||
                !game.k.pose.HasValue || !game.renderBase.HasValue || game.plan>=0 ||
                (game.Self.held != I.Rifle && game.Self.held != I.Glass))
            {
                focus=0;
                if (scope) scope.enabled=false;
                return;
            }
            rifle = game.Self.held == I.Rifle;
            if (!scope) Create(main);
            pose = Matrix(game.k.pose.Value);
            var hand = U(game.renderBase.Value+game.k.hand);
            var rotation = pose.rotation;
            pose = Matrix4x4.TRS(hand,rotation,Vector3.one);
            var origin = pose.MultiplyPoint3x4(rifle ? new Vector3(0,.174f,0) : Vector3.zero);
            scope.transform.SetPositionAndRotation(origin,rotation);
            focus=Mathf.Min(1,focus+Time.unscaledDeltaTime/.17f);
            scope.fieldOfView = Mathf.SmoothStep(53,rifle ? 18 : 19,focus);
            var sky=U(game.view.sky);
            scope.backgroundColor = new Color(sky.x,sky.y,sky.z);
            scope.enabled=true;
            lens.SetFloat("_Sight",rifle?1:0);
        }
        public void Draw(Camera main)
        {
            if(!Active) return;
            void Glass(Vector3 offset, float radius)
            {
                var m = pose*Matrix4x4.TRS(offset, Quaternion.identity, Vector3.one*radius);
                Graphics.DrawMesh(quad,m,lens,0,main,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
            }
            if (rifle) Glass(new Vector3(0,.174f,-.087f),.044f);
            else for(int side=-1;side<=1;side+=2) Glass(new Vector3(side*.036f,0,-.09f),.029f);
        }
        public void Dispose()
        {
            if (!scope) return;
            scope.enabled=false;
            scope.targetTexture=null;
            texture.Release();
            Object.Destroy(texture);
            Object.Destroy(scope.gameObject);
            Object.Destroy(quad);
            Object.Destroy(lens);
        }
    }
}
