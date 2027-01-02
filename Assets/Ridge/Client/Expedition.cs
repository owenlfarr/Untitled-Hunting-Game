using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;
using System.IO;
using static Ridge.UnityClient.RidgeRenderer;
using Mat = System.Numerics.Matrix4x4;
using Q = System.Numerics.Quaternion;
namespace Ridge.UnityClient
{
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    [DefaultExecutionOrder(-40)]
    public sealed class Expedition : MonoBehaviour
    {
        Game game;
        Camera cam;
        RidgeRenderer scene;
        WoodsAudio audioRig;
        readonly Motion motion = new Motion();
        readonly Transform[] bones = new Transform[12];
        void DriveSkeleton()
        {
            for (int i = 0; i < 12; i++)
            {
                if (!bones[i])
                {
                    string[] names = { "UpperArm", "Forearm", "Wrist", "Thigh", "Shin", "Ankle" };
                    bones[i] = new GameObject((i < 6 ? "L_" : "R_") + names[i % 6]).transform;
                    bones[i].SetParent(i % 3 == 0 ? null : bones[i - 1], false);
                }
                var a = U(game.view.joints[i]);
                var axis = i % 3 == 2 ? Vector3.zero : U(game.view.joints[i + 1]) - a;
                bones[i].SetPositionAndRotation(a, axis.sqrMagnitude < .00001f ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, axis.normalized));
            }
        }
        static bool Tap(KeyCode key) => Input.GetKeyDown(key);
        static bool Hold(KeyCode key) => Input.GetKey(key);
        public static Keys Desktop()
        {
            var k = new Keys();
            k.mx = Input.mousePosition.x / Screen.width * 1280;
            k.my = 720 - Input.mousePosition.y / Screen.height * 720;
            k.dx = Input.GetAxisRaw("Mouse X") * 9;
            k.dy = -Input.GetAxisRaw("Mouse Y") * 9;
            k.x = (Hold(KeyCode.D) ? 1 : 0) - (Hold(KeyCode.A) ? 1 : 0);
            k.y = (Hold(KeyCode.W) ? 1 : 0) - (Hold(KeyCode.S) ? 1 : 0);
            k.shift = Hold(KeyCode.LeftShift);
            k.duck = Hold(KeyCode.LeftControl);
            k.jump = Tap(KeyCode.Space);
            k.held = Input.GetMouseButton(0);
            k.click = Input.GetMouseButtonDown(0);
            k.attackUp = Input.GetMouseButtonUp(0);
            k.right = Input.GetMouseButton(1);
            k.wheel = Input.mouseScrollDelta.y;
            k.map = Tap(KeyCode.M);
            k.tab = Tap(KeyCode.Tab);
            k.craft = Tap(KeyCode.C);
            k.build = Tap(KeyCode.B);
            k.interact = Tap(KeyCode.E);
            k.devNight = Tap(KeyCode.L);
            k.light = Tap(KeyCode.F);
            k.reload = Tap(KeyCode.R);
            k.ptt = Hold(KeyCode.V);
            k.repair = Tap(KeyCode.J);
            k.upgrade = Tap(KeyCode.U);
            k.salvage = Tap(KeyCode.Delete);
            k.useFood = Tap(KeyCode.G);
            k.useWater = Tap(KeyCode.T);
            k.heal = Tap(KeyCode.H);
            k.accept = Tap(KeyCode.Return);
            k.back = Tap(KeyCode.Escape);
            k.del = Tap(KeyCode.Backspace);
            k.drop = Tap(KeyCode.Q);
            k.typed = Input.inputString;
            for (int j = 1; j <= 8; j++)
                if (Tap(KeyCode.Alpha0 + j))
                    k.number = j;
            return k;
        }
        void Awake()
        {
            Application.runInBackground = true;
            string data = Application.persistentDataPath;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Unity derives the desktop data directory from the display name.
            var legacy = Path.Combine(Path.GetDirectoryName(data), "Hush Ridge");
            if (Directory.Exists(Path.Combine(legacy, "HushRidge")))
                data = legacy;
#endif
            game = new Game(Path.Combine(data, "HushRidge"));
            if (!TryGetComponent<Camera>(out cam))
                cam = gameObject.AddComponent<Camera>();
            if (GetComponent<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = .037f;
            cam.farClipPlane = 4000;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.useOcclusionCulling = false;
            scene = new RidgeRenderer(cam, game);
            audioRig = new WoodsAudio(game);
            Application.onBeforeRender += LateTracking;
#if !UNITY_ANDROID
            if (!XRSettings.isDeviceActive)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 90;
                gameObject.AddComponent<FilmPass>().game = game;
            }
#endif
        }
        bool tracking;
        [BeforeRenderOrder(100)]
        void LateTracking()
        {
            if (tracking) motion.BeforeRender(cam);
        }
        void Update()
        {
            bool xr = XRSettings.isDeviceActive;
            if (tracking != xr)
            {
                tracking = xr;
                XRDevice.DisableAutoXRCameraTracking(cam, xr);
                if (xr)
                {
                    QualitySettings.vSyncCount = 0;
                    QualitySettings.antiAliasing = 2;
                    Application.targetFrameRate = -1;
                }
            }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!xr && Tap(KeyCode.F11))
                Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
#endif
            Keys input = xr ? motion.Read(game) : Desktop();
            if (game.plan >= 0 && !xr)
                input.right = Input.GetMouseButtonDown(1);
            game.Step(input, Time.unscaledDeltaTime);
            if (game.exit)
            {
                Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#endif
            }
            Cursor.lockState = game.Captured && !xr ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !game.Captured && !xr;
            game.Prepare();
            if (xr)
                motion.Position(game, cam);
            else
            {
                cam.transform.SetPositionAndRotation(U(game.view.eye), Quaternion.LookRotation(U(game.view.dir)));
                cam.fieldOfView = game.view.fov;
            }
            audioRig.Frame();
            scene.Frame(xr ? motion.Display(game) : null);
            if (xr && game.Live && game.Self.Alive)
                DriveSkeleton();
        }
        void OnApplicationPause(bool paused)
        {
            if (paused) audioRig?.Suspend();
            if (paused && game != null)
                game.session.Checkpoint();
        }
        void OnApplicationFocus(bool focused)
        {
            if (!focused) audioRig?.Suspend();
        }
        void OnDestroy()
        {
            for (int i = 0; i < 12; i += 3)
                if (bones[i])
                    Destroy(bones[i].gameObject);

            Application.onBeforeRender -= LateTracking;
#if UNITY_ANDROID && !UNITY_EDITOR
            QuestLobby.Shutdown();
#endif
            audioRig?.Dispose();
            game?.Dispose();
            scene?.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    public sealed class Motion
    {
        Quaternion heading = Quaternion.identity, headPose = Quaternion.identity;
        Vector3 rigBase, watchCenter;
        float eyeHeight, removeSince;
        bool grounded, removing;
        Vector3 removeAt;
        B removeKind;
        static bool Tracked(InputDevice device) => device.isValid &&
            (!device.TryGetFeatureValue(CommonUsages.isTracked, out bool ok) || ok);
        static bool Head(InputDevice h, out Vector3 raw, out Quaternion rot)
        {
            raw = default;
            rot = Quaternion.identity;
            return Tracked(h) &&
                (h.TryGetFeatureValue(CommonUsages.centerEyePosition, out raw) || h.TryGetFeatureValue(CommonUsages.devicePosition, out raw)) &&
                (h.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rot) || h.TryGetFeatureValue(CommonUsages.deviceRotation, out rot)) &&
                Quaternion.Dot(rot,rot) > .9f;
        }
        static Quaternion Aim(InputDevice device, bool left, float trim)
        {
            var xr = left ? UnityEngine.InputSystem.XR.XRController.leftHand : UnityEngine.InputSystem.XR.XRController.rightHand;
            var control = xr?.TryGetChildControl<UnityEngine.InputSystem.Controls.QuaternionControl>("pointerRotation");
            var q = control == null ? default : control.ReadValue();
            // Legacy XR exposes grip orientation, which points above the index finger.
            if (Quaternion.Dot(q,q) < .9f) q = Rotation(device) * Quaternion.Euler(32,0,0);
            return q * Quaternion.Euler(trim,0,0);
        }
        Vector3 Local(Vector3 v) => heading * (v-origin) + Vector3.up*eyeHeight;
        public void BeforeRender(Camera cam)
        {
            if (ready && Head(InputDevices.GetDeviceAtXRNode(XRNode.Head), out var raw, out var rot))
                cam.transform.SetPositionAndRotation(rigBase + Local(raw), heading * rot);
        }
        Vector3 last, headPos, mainPosition, lastOther, swingStart, priorBlade;
        I priorTool;
        Quaternion stable = Quaternion.identity, otherRotation = Quaternion.identity, drawPose;
        readonly RodMotion rodMotion = new RodMotion();
        float signalledBite;
        readonly Belt ammoBelt = new Belt();
        bool tracked, armed, nocked, holding, grippingBar, lastLeft;
        bool rungMain,rungOther,panelGrab,heldField,heldLoot;
        Vector3 grabAt; float grippedAt;
        int heldAlly, heldNode; Vector3 grabTarget; B grabType;
        float lastHit, previousAction;
        static int Curl(InputDevice d)
        {
            d.TryGetFeatureValue(CommonUsages.trigger, out float pressure);
            bool thumb = Get(d, CommonUsages.primaryTouch) || Get(d, CommonUsages.secondaryTouch) || Get(d, CommonUsages.primary2DAxisTouch);
            return Mathf.Clamp(Mathf.RoundToInt(pressure * 3), 0, 3) | (thumb ? 4 : 0) | 8;
        }
        Quaternion handPose;
        bool trigger, grip, aux, a, b, x, y, cancel, thumb, reset, ready;
        bool latched, cycle, menuActive;
        Vector3 panelCenter;
        float panelScale = 1;
        bool journal;
        Quaternion panelRotation;
        public Matrix4x4? Display(Game g)
        {
            if (g.Captured)
            {
                if (!g.watchDrawn || !tracked || !g.Live) return null;
                var toward = watchCenter - headPos;
                if (toward.sqrMagnitude < .01f) return null;
                var face = Quaternion.LookRotation(toward, headPose * Vector3.up);
                return Matrix4x4.TRS(rigBase + watchCenter, face, new Vector3(.15f,.084375f,1));
            }
            if (!menuActive || g.watchDrawn) return null;
            return Matrix4x4.TRS(rigBase + panelCenter, panelRotation, new Vector3(1.8488889f,1.04f,1)*panelScale);
        }
        float lastSwing;
        Vector3 origin; float height;
        static bool Get(InputDevice d, InputFeatureUsage<bool> key) => d.TryGetFeatureValue(key, out bool value) && value;
        static bool Edge(bool value, ref bool previous)
        {
            bool down = value && !previous;
            previous = value;
            return down;
        }
        static Vector3 PositionOf(InputDevice d) => d.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 v) ? v : Vector3.zero;
        static Quaternion Rotation(InputDevice d) => d.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion q) ? q : Quaternion.identity;
        static Vector2 Axis(InputDevice d) => d.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 v) ? v : Vector2.zero;
        public Keys Read(Game g)
        {
            var k = new Keys { vr = true, typed = Input.inputString };
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            var l = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var r = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            var prefs = g.settings;
            bool craft = Edge(Get(l, CommonUsages.secondaryButton), ref y);
            if (craft && g.Captured && g.plan < 0 && g.Self?.Alive == true &&
                !g.Self.climbing && !g.Self.Riding && !nocked && Tracked(l) && Tracked(r) &&
                !Get(l, CommonUsages.gripButton) && !Get(r, CommonUsages.gripButton) &&
                !Get(l, CommonUsages.triggerButton) && !Get(r, CommonUsages.triggerButton) &&
                (PositionOf(l)-PositionOf(r)).sqrMagnitude < .22f*.22f)
            {
                g.SwapToolHand();
                craft = false;
            }
            var main = prefs.left ? l : r;
            var off = prefs.left ? r : l;
            if (lastLeft != prefs.left)
            {
                lastLeft = prefs.left;
                // A change of controller is not a swing, grip, or trigger edge.
                tracked = holding = armed = nocked = removing = grippingBar = false;
                (last, lastOther) = (lastOther, last);
                ammoBelt.Reset();
                lastSwing = Time.unscaledTime;
                trigger = Get(main, CommonUsages.triggerButton);
                grip = Get(main, CommonUsages.gripButton);
                aux = Get(off, CommonUsages.gripButton);
                main.SendHapticImpulse(0, .36f, .065f);
            }
            var ls = Axis(l);
            var rs = Axis(r);
            if (ls.sqrMagnitude < .0225f) ls = Vector2.zero;
            if (!Head(head, out var raw, out var rawRotation))
            {
                tracked = armed = removing = false;
                return new Keys { vr=true, eye=N(headPos), hand=N(mainPosition), other=N(lastOther), yaw=g.yaw, tilt=g.pitch, mx=-100 };
            }

            if (!ready || Edge(Get(r, CommonUsages.primary2DAxisClick) && Get(l, CommonUsages.primary2DAxisClick), ref reset))
            {
                menuActive = false;
                origin = raw;
                ready = head.isValid;
                height = raw.y;
                heading = Quaternion.Euler(0, -rawRotation.eulerAngles.y, 0);
            }
            float turn = 0;
            if (prefs.smooth && Mathf.Abs(rs.x) > .2f)
                turn = Time.unscaledDeltaTime * rs.x * 102;
            else if (!latched && Mathf.Abs(rs.x) > .69f)
            {
                latched = true;
                turn = 30 * Mathf.Sign(rs.x);
            }
            if (Mathf.Abs(rs.x) < .25f)
                latched = false;
            if (g.Captured) menuActive = false;
            if (g.Captured && turn != 0)
            {
                var offset = heading * (raw-origin);
                heading = Quaternion.Euler(0,turn,0) * heading;
                origin = raw - Quaternion.Inverse(heading) * offset;
            }
            eyeHeight = prefs.height + (prefs.seated ? 1.55f : height > 1 ? height : 1.67f);
            headPose = heading * rawRotation;
            headPos = Local(raw);
            var forward = headPose * Vector3.forward;
            k.yaw = Mathf.Atan2(forward.x, forward.z);
            k.tilt = Mathf.Asin(Mathf.Clamp(forward.y, -1, 1));
            // Bound room-scale offsets without discarding tracked input when
            // the player steps away from the original standing position.
            if (new Vector2(headPos.x,headPos.z).sqrMagnitude>1.44f)
            {
                var shift = new Vector3(headPos.x,0,headPos.z);
                shift -= shift.normalized * 1.18f;
                origin += Quaternion.Inverse(heading) * shift;
                headPos -= shift;
                panelCenter -= shift;
            }
            k.eye = N(Vector3.ClampMagnitude(headPos, 2.99f));
            k.duck = !prefs.seated && headPos.y < eyeHeight - .35f;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, .004f, .06f);
            float blend = !tracked || Mathf.Abs(turn) > 9 ? 1 : 1 - Mathf.Exp(-dt * 48);
            bool hands = Tracked(main) && Tracked(off);
            var rawMain = Tracked(main) ? Local(PositionOf(main)) : last;
            var rawOther = Tracked(off) ? Local(PositionOf(off)) : lastOther;
            mainPosition = Vector3.Lerp(last, rawMain, blend);
            var other = Vector3.Lerp(lastOther, rawOther, blend);
            stable = Quaternion.Slerp(stable, heading * Aim(main,prefs.left,prefs.handPitch), blend);
            otherRotation = Quaternion.Slerp(otherRotation, heading * Aim(off,!prefs.left,prefs.handPitch), blend);
            handPose = stable;
            k.fingers = Curl(main);
            k.supportCurl = Curl(off);
            // Hysteresis lets a continuous trigger or grip work without a button binding.
            bool on = main.TryGetFeatureValue(CommonUsages.trigger,out float pressure)
                ? pressure>(trigger?.24f:.66f) : Get(main, CommonUsages.triggerButton);
            bool prior = trigger;
            k.click = Edge(on, ref trigger);
            k.held = on;
            k.attackUp = prior && !on;
            k.hand = N(Vector3.ClampMagnitude(mainPosition,2.99f));
            k.other = N(Vector3.ClampMagnitude(other,2.99f));
            bool grab = main.TryGetFeatureValue(CommonUsages.grip, out k.squeeze)
                ? k.squeeze>(grip?.30f:.62f) : Get(main, CommonUsages.gripButton);
            bool two = off.TryGetFeatureValue(CommonUsages.grip, out k.auxSqueeze)
                ? k.auxSqueeze>(aux?.30f:.62f) : Get(off, CommonUsages.gripButton);
            if(grab) k.squeeze=Mathf.Max(.5f,k.squeeze);
            if(two) k.auxSqueeze=Mathf.Max(.5f,k.auxSqueeze);
            k.grip = grab;
            k.interact = Edge(grab, ref grip);
            var dp = Quaternion.Inverse(headPose) * (other - headPos);
            bool auxDown = Edge(two, ref aux);
            k.openPack = auxDown && dp.z < -.04f && dp.y > -.46f;
            k.x = ls.x;
            k.y = ls.y;
            k.shift = Get(l, CommonUsages.primary2DAxisClick);
            k.ptt = Tracked(off) && (Get(off, CommonUsages.triggerButton) ||
                off.TryGetFeatureValue(CommonUsages.trigger, out float pttForce) && pttForce > .68f);
            k.jump = Edge(Get(r, CommonUsages.primary2DAxisClick), ref thumb);
            k.light = Edge(Get(r, CommonUsages.primaryButton), ref a);
            var wrist = other - otherRotation * Vector3.forward * .136f;
            watchCenter = wrist + (headPos-wrist).normalized * .092f;
            bool inspecting = dp.y > -.52f && dp.z > .09f && Vector3.Dot(forward,(watchCenter-headPos).normalized) > .9f;
            if (k.light && g.Captured && g.plan < 0 && hands && inspecting)
            {
                k.watch = true;
                k.light = false;
                off.SendHapticImpulse(0,.23f,.04f);
            }
            k.tab = Edge(Get(r, CommonUsages.secondaryButton), ref b);
            k.build = Edge(Get(l, CommonUsages.primaryButton), ref x);
            k.craft = craft;
            k.back = Edge(Get(l, CommonUsages.menuButton), ref cancel);
            if (!g.Captured)
            {
                holding = armed = nocked = removing = rungMain = rungOther = false;
            }
            if (!g.Captured || g.plan >= 0 || g.Self == null || g.Self.climbing || !Catalog.Ranged(g.Self.held))
                ammoBelt.Reset();
            if (!g.Captured || g.plan>=0 || g.Self?.held != I.Rod || g.Self.climbing || !tracked || !hands || Mathf.Abs(turn)>9)
                rodMotion.Reset();
            if (g.plan >= 0 && g.Captured)
            {
                // Keep the main trigger's rising edge. Selecting a blueprint
                // and holding the trigger must not place it automatically.
                holding = false;
                k.click |= k.interact && !panelGrab && Tracked(main);
                if (k.click && !k.back && !k.tab && Tracked(main) && g.Self?.climbing == false)
                    main.SendHapticImpulse(0, .43f, .081f);
                k.interact = false;
                k.reload = k.light || auxDown && !k.openPack;
                k.light = false;
                k.back |= k.tab;
                k.tab = false;
            }
            if (!g.Captured)
            {
                if (!menuActive || journal!=g.Live)
                {
                    journal = g.Live;
                    panelScale = journal ? .56f : .68f;
                    var horizontal = Quaternion.Euler(0,headPose.eulerAngles.y,0);
                    panelRotation = horizontal * Quaternion.Euler(journal ? 14 : 0,0,0);
                    panelCenter = headPos + horizontal * Vector3.forward * (journal ? .72f : .77f) - Vector3.up * (journal ? .2f : .08f);
                    menuActive = ready;
                }
                var inv = Quaternion.Inverse(panelRotation);
                var o = inv * (mainPosition - panelCenter);
                var ray = inv * handPose * Vector3.forward;
                float depth = -o.z / Mathf.Max(.01f, ray.z);
                var point = o + ray * depth;
                k.mx = 640 + point.x / (panelScale * 1.8488889f) * 1280;
                k.my = 360 - point.y / (panelScale * 1.04f) * 720;
                if (!Tracked(main) || ray.z < .06f || depth < 0 || depth > 4)
                {
                    k.mx = -100;
                    k.click = false;
                }
                // Touch the panel with a controller and grab items, or use the ray from farther away.
                bool touch=Tracked(main) && Mathf.Abs(o.z)<.16f &&
                    Mathf.Abs(o.x)<panelScale*.92445f && Mathf.Abs(o.y)<panelScale*.52f;
                bool wasPanelGrab=panelGrab;
                if(!grab || !Tracked(main))panelGrab=false;
                else if(k.interact && (touch || k.mx>=0 && k.mx<1280 && k.my>=0 && k.my<720))panelGrab=true;
                if(touch || panelGrab && Mathf.Abs(o.z)<.25f)
                {
                    k.mx=640+o.x/(panelScale*1.8488889f)*1280;
                    k.my=360-o.y/(panelScale*1.04f)*720;
                }
                if(panelGrab || wasPanelGrab)
                {
                    k.click=panelGrab&&!wasPanelGrab;
                    k.held=panelGrab;
                    k.attackUp=wasPanelGrab&&!panelGrab;
                    k.interact=false;
                }
                if (k.click && k.mx>=0 && k.mx<1280 && k.my>=0 && k.my<720)
                    main.SendHapticImpulse(0,.16f,.036f);
                if (g.page != Page.Pack && g.page != Page.Play && k.tab)
                {
                    k.back = true;
                    k.tab = false;
                }
            }
            else if (g.Self != null)
            {
                panelGrab=false;
                I tool = g.Self.held;
                bool bar = tool==I.Glider && !g.Self.climbing && g.plan<0 && hands && grab && two;
                if (bar && !grippingBar)
                {
                    main.SendHapticImpulse(0,.26f,.07f);
                    off.SendHapticImpulse(0,.26f,.07f);
                }
                grippingBar=bar;
                if (bar)
                {
                    // Some controller profiles expose digital grips without analog pressure.
                    k.squeeze=Mathf.Max(k.squeeze,.5f);
                    k.auxSqueeze=Mathf.Max(k.auxSqueeze,.5f);
                    k.interact=k.openPack=false;
                }
                bool valid = tracked && hands && Mathf.Abs(turn) < 9;
                Vector3 delta = mainPosition - last;
                float forwardStroke = Vector3.Dot(delta, forward);
                if (g.Self.hit > lastHit)
                    main.SendHapticImpulse(0, .78f, .146f);
                lastHit = g.Self.hit;
                var face = Quaternion.Inverse(headPose) * (mainPosition - headPos);
                if (g.Self.actionTime > previousAction && g.Self.strike != System.Numerics.Vector3.Zero)
                    main.SendHapticImpulse(0,.56f,.068f);
                previousAction=g.Self.actionTime;
                if(!grab || !valid)rungMain=false;
                if(!two || !valid)rungOther=false;
                bool freeRungs=g.plan<0 && (!g.Self.climbing || g.Self.freeLadder);
                if(freeRungs && valid)
                {
                    if(k.interact && g.S.RungContact(g.Self,g.session.Land,g.Self.p+k.hand))
                    {rungMain=true;main.SendHapticImpulse(0,.3f,.055f);}
                    if(auxDown && g.S.RungContact(g.Self,g.session.Land,g.Self.p+k.other))
                    {rungOther=true;off.SendHapticImpulse(0,.3f,.055f);}
                }
                if(rungMain || rungOther) k.interact=k.openPack=false;
                if (g.Self.climbing)
                {
                    if (valid)
                    {
                        float pull = (g.Self.freeLadder?rungMain:grab) ? last.y - mainPosition.y : 0;
                        if ((g.Self.freeLadder?rungOther:two) && Mathf.Abs(lastOther.y - other.y) > Mathf.Abs(pull))
                            pull = lastOther.y - other.y;
                        k.climb = Mathf.Clamp(1.28f * pull / (3.5f * dt), -1, 1);
                    }
                    k.interact = k.click = k.openPack = false;
                    if(!g.Self.freeLadder)k.x=0;
                    if (rungMain || rungOther || !g.Self.freeLadder && (grab || two)) k.y=0;
                }
                else if (g.plan < 0)
                {
                    // Hold a grip on a handle and move the controller. A short haptic
                    // confirms the grab, a longer one confirms the completed motion.
                    var focus = g.S.Look(g.Self, g.session.Land);
                    var target = Catalog.Axe(tool) ? g.S.Target(g.Self) : null;
                    if (!valid || target == null || !on || grab) removing = false;
                    else if (k.click)
                    {
                        removing = true;
                        removeAt = U(target.p);
                        removeKind = target.kind;
                        removeSince = Time.unscaledTime;
                    }
                    if (removing)
                    {
                        if (target.kind != removeKind || Vector3.Distance(removeAt,U(target.p)) > .01f) removing = false;
                        else if (Time.unscaledTime - removeSince >= .85f)
                        {
                            k.salvage = true;
                            removing = false;
                            main.SendHapticImpulse(0,.5f,.09f);
                        }
                    }
                    if (target != null && grab && k.click)
                    {
                        k.interact = false;
                        k.upgrade = k.click && two;
                        k.repair = k.click && !two;
                        k.click = false;
                        holding = false;
                    }
                    bool field=g.S.FieldGripPoint(g.Self,g.session.Land,out var fieldPoint);
                    bool handle = focus.piece?.kind == B.Chest || focus.piece?.Door == true ||
                        focus.piece?.kind==B.Furnace || focus.piece?.kind==B.Bench ||
                        focus.piece?.kind==B.ZipPost || focus.piece?.kind==B.Lantern ||
                        focus.piece?.kind==B.Catcher || focus.piece?.kind==B.Fire ||
                        focus.piece!=null && (Catalog.Trap(focus.piece.kind) || Catalog.Bed(focus.piece.kind));
                    bool pickup = focus.s.id != 0 && !focus.s.Tree;
                    bool loot=focus.loot!=null;
                    if (!grab || !valid)
                        holding = false;
                    if (k.interact && valid && (field || handle || pickup || loot || focus.mate != null))
                    {
                        var contact=field?U(fieldPoint-g.Self.p):loot?U(focus.loot.p-g.Self.p)+Vector3.up*.25f:
                            handle?U(focus.piece.p-g.Self.p)+Vector3.up*(focus.piece.Door?1.2f:focus.piece.kind==B.ZipPost?1.35f:.65f):
                            pickup?U((focus.glider>0?focus.s.GliderPoint(focus.glider-1):focus.s.pos)-g.Self.p)+Vector3.up*.35f:U(focus.mate.p-g.Self.p)+Vector3.up*.6f;
                        // Allow a tracked pull along the pointer for low or overhead objects.
                        // The host verifies the same hand ray before granting anything.
                        holding=Vector3.Distance(mainPosition,contact)<(pickup ? .65f : handle ? .75f : .52f) ||
                            Vector3.Dot(handPose*Vector3.forward,(contact-mainPosition).normalized)>.5f || handle;
                        k.interact=false;
                        heldField=field;heldLoot=loot&&!field;
                        grabAt = mainPosition;
                        grippedAt = Time.unscaledTime;
                        grabTarget = field?U(fieldPoint):loot?U(focus.loot.p):focus.piece == null ? Vector3.zero : U(focus.piece.p);
                        heldAlly = focus.mate?.id ?? 0;
                        heldNode = focus.s.id;
                        grabType = focus.piece?.kind ?? B.Fire;
                        if(holding) main.SendHapticImpulse(0, .16f, .035f);
                    }
                    if (holding)
                    {
                        k.interact = false;
                        bool stillThere = heldField ? field && Vector3.Distance(U(fieldPoint),grabTarget)<1.2f :
                            heldLoot ? loot && Vector3.Distance(U(focus.loot.p),grabTarget)<.05f : heldAlly != 0 ? focus.mate?.id == heldAlly : heldNode != 0 ? focus.s.id == heldNode :
                            handle && focus.piece.kind == grabType && Vector3.Distance(U(focus.piece.p), grabTarget) < .02f;
                        if (!stillThere)
                            holding = false;
                        else if (heldAlly != 0 ? Time.unscaledTime - grippedAt > .78f : Vector3.Distance(grabAt, mainPosition) > .096f)
                        {
                            k.interact = true;
                            holding = false;
                            armed = false;
                            lastSwing = Time.unscaledTime;
                            main.SendHapticImpulse(0, .47f, .08f);
                        }
                    }
                    if (Catalog.Melee(tool))
                    {
                        k.click = k.held = false;
                        bool thrust = Catalog.Spear(tool) || tool == I.Knife;
                        bool chop = Catalog.Axe(tool) || Catalog.Pick(tool);
                        var tip = chop ? mainPosition + handPose * (Catalog.Pick(tool) ?
                            new Vector3(0,.33f,.41f) : new Vector3(0,.405f,.25f)) : mainPosition;
                        var travel = tip - priorBlade;
                        bool stableTrack = valid && tool == priorTool && travel.sqrMagnitude < .24f;
                        if (!stableTrack || holding || k.interact || target != null || removing || Time.unscaledTime-lastSwing < .275f)
                            armed = false;
                        else
                        {
                            float speed = thrust ? forwardStroke/dt : travel.magnitude/dt;
                            bool brace = two && (mainPosition-other).sqrMagnitude < .18f;
                            if (!armed || speed < .37f || Vector3.Dot(tip-swingStart,travel)<0)
                            {
                                swingStart=priorBlade;
                                armed=true;
                            }
                            if (speed > (brace ? .79f : .94f) && Vector3.Distance(swingStart,tip) > (thrust ? .165f : .118f))
                            {
                                if (chop)
                                {
                                    k.bladeFrom=N(tip-Vector3.ClampMagnitude(tip-swingStart,.42f));
                                    k.bladeTo=N(tip+travel.normalized*Mathf.Min(.19f,speed*.068f));
                                }
                                // Keep sampling through the arc until the blade reaches the resource.
                                bool impact=!chop || !(focus.s.Tree && focus.s.id!=0 || focus.s.kind==Node.Rock) ||
                                    Simulation.BladeContact(g.S,g.session.Land,g.Self,new Controls {
                                        vr=true,hand=k.hand,eye=k.eye,bladeFrom=k.bladeFrom,bladeTo=k.bladeTo
                                    }).id!=0;
                                if (impact)
                                {
                                    armed = false;
                                    k.click = true;
                                    k.interact = false;
                                    lastSwing = Time.unscaledTime;
                                    main.SendHapticImpulse(0, .21f, .042f);
                                    if (brace) off.SendHapticImpulse(0,.13f,.035f);
                                }
                            }
                        }
                        priorBlade=tip;
                        priorTool=tool;
                    }
                    else
                    {
                        priorTool=I.None;
                        armed = false;
                    }
                    if (tool == I.Rod)
                    {
                        float biteAt = g.Self.bite;
                        bool bite = biteAt > 0 && g.S.elapsed >= biteAt;
                        if (bite && signalledBite != biteAt)
                        {
                            signalledBite = biteAt;
                            main.SendHapticImpulse(0,.8f,.24f);
                        }
                        var reel = Quaternion.Inverse(handPose) * (other-mainPosition) - new Vector3(0,-.03f,.09f);
                        float tilt = Mathf.Asin(Mathf.Clamp((handPose*Vector3.forward).y,-1,1));
                        k.click = valid && rodMotion.Sample(biteAt>0,bite,on,two,tilt,N(reel));
                        if (k.click) main.SendHapticImpulse(0,.38f,.076f);
                        if (two && biteAt>0) k.openPack=false;
                    }
                    if (tool == I.Bow)
                    {
                        float gap = Vector3.Distance(other, mainPosition);
                        if (auxDown && gap < .39f && !k.openPack)
                        {
                            nocked = true;
                            drawPose = handPose;
                        }
                        k.held = two && nocked;
                        k.attackUp = !two && nocked;
                        if (k.held)
                        {
                            k.draw = Mathf.Clamp01((gap - .20f) / .48f);
                            if (gap > .145f)
                                drawPose = Quaternion.LookRotation(mainPosition - other, handPose * Vector3.up);
                            handPose = drawPose;
                        }
                        if (k.attackUp)
                        {
                            handPose = drawPose;
                            nocked = false;
                            main.SendHapticImpulse(0, .28f, .063f);
                        }
                        k.click = false;
                    }
                    else
                        nocked = false;
                    if (Catalog.Ranged(tool))
                    {
                        float gap = Vector3.Distance(mainPosition, other);
                        var port = N(mainPosition + stable * U(Belt.Socket(tool)));
                        bool handling = ammoBelt.Move(g.Self, k, port, prefs.left, prefs.seated, valid, two, auxDown);
                        if (k.reload) off.SendHapticImpulse(0,.44f,.072f);
                        else if (k.ammo && auxDown) off.SendHapticImpulse(0,.23f,.04f);
                        if (two && gap > .215f && !handling)
                            handPose = Quaternion.LookRotation(other - mainPosition, Vector3.up);
                        if (k.click && g.Self.cool <= 0 && Belt.Loaded(g.Self) > 0)
                            main.SendHapticImpulse(0, .69f, .112f);
                    }
                    if (holding || k.interact)
                        k.click = false;
                    k.right = (Catalog.Ranged(tool) || tool == I.Glass) && Vector3.Dot(forward, handPose * Vector3.forward) > .956f && face.z > .05f && face.z < .57f && Mathf.Abs(face.x) < .25f;
                    if (two && Vector3.Distance(other, headPos) < .217f) k.ptt = false;
                    if (Vector3.Distance(other, headPos) < .217f && auxDown && !nocked && tool!=I.Rod)
                    {
                        k.openPack = false;
                        if (Get(off, CommonUsages.triggerButton))
                        {
                            k.useFood = true;
                            k.ptt = false;
                        }
                        else
                            k.useWater = true;
                    }
                }
                if (!cycle && Mathf.Abs(rs.y) > .78f)
                {
                    cycle = true;
                    k.next = rs.y > 0;
                    k.prev = !k.next;
                }
                if (Mathf.Abs(rs.y) < .3f)
                    cycle = false;
            }
            last = mainPosition;
            lastOther = other;
            tracked = hands;
            if (!Tracked(main)) k.click = k.interact = k.salvage = false;
            var aim = handPose * Vector3.forward;
            k.aimYaw = Mathf.Atan2(aim.x, aim.z);
            k.aimTilt = Mathf.Asin(Mathf.Clamp(aim.y, -1, 1));
            var basePosition = g.Self != null ? U(g.Self.p) : Vector3.zero;
            var world = mainPosition + basePosition;
            var support = otherRotation;
            k.support = Mat.CreateFromQuaternion(new Q(support.x, support.y, support.z, support.w)) * Mat.CreateTranslation(N(other + basePosition));
            k.pose = Mat.CreateFromQuaternion(new Q(handPose.x, handPose.y, handPose.z, handPose.w)) * Mat.CreateTranslation(N(world));
            return k;
        }
        public void Position(Game g, Camera cam)
        {
            var view = g.view;
            bool local = g.Live && g.POV == g.Self;
            Vector3 next = local ? U(g.session.RenderFeet) : U(view.eye) - Vector3.up*eyeHeight;
            // Ease small terrain steps only. Never filter a physical head movement.
            if (local && grounded && (next-rigBase).sqrMagnitude < .36f && Mathf.Abs(g.Self.fall) < .5f)
                next.y = Mathf.Lerp(rigBase.y,next.y,1-Mathf.Exp(-Time.unscaledDeltaTime*22));
            grounded = local;
            rigBase = next;
            g.renderBase = N(rigBase);
            var p = rigBase + headPos;
            cam.transform.SetPositionAndRotation(p, headPose);
            view.eye = N(p);
            view.dir = N(headPose * Vector3.forward);
            if (g.Live)
            {
                view.beamOrigin = N(rigBase + mainPosition);
                view.beam = N(handPose * Vector3.forward);
            }
        }
    }
}
