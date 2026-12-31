extern alias pc;
using PC = pc::Ridge;
using Ridge;
using System;
using System.Numerics;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.IO;

// Only the Java process launcher is substituted, the mobile C# control client is compiled unchanged.
namespace UnityEngine {
    class Debug { public static void LogWarning(string msg) => Console.WriteLine(msg); }
    public class AndroidJavaObject:IDisposable { public void Dispose(){} }
    class AndroidJavaClass:AndroidJavaObject {
        public AndroidJavaClass(string id){}
        public T GetStatic<T>(string k) where T:new()=>new T();
        static Process proc;
        internal static Action<int> StartupProbe;
        public void CallStatic(string method, params object[] args) {
            if(method=="close") { if(proc!=null && !proc.HasExited)proc.Kill(); return; }
            if(StartupProbe!=null) { StartupProbe((int)args[2]); return; }
            if(proc!=null && !proc.HasExited) return;
            var start=new ProcessStartInfo(Environment.GetEnvironmentVariable("HUSH_QUEST_NODE")) { UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.GetEnvironmentVariable("HUSH_QUEST_BUNDLE") };
            start.ArgumentList.Add("quest.cjs");start.ArgumentList.Add((string)args[1]);start.ArgumentList.Add(args[2].ToString());
            proc=Process.Start(start);
        }
    }
}
class Mixed {
    static void CheckStartup(){
        // Simulate a private process restart before 'ready'. No game/browser
        // command may be sent to either unauthenticated connection.
        TcpListener listener=null;
        UnityEngine.AndroidJavaClass.StartupProbe=port=>{
            listener=new TcpListener(IPAddress.Loopback,port);
            listener.Start();
        };
        try {
            using var lobby = new Lobby();
            lobby.Browse();
            for(int i=0;i<2;i++){
                using var tcp=listener.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
                tcp.ReceiveTimeout=3000;
                var stream=tcp.GetStream();
                using var reader=new StreamReader(stream);
                if(reader.ReadLine()?.Length!=32 || tcp.Available>0)throw new Exception("Unexpected command before ready");
                if(i==0)continue;
                using var writer=new StreamWriter(stream);
                writer.WriteLine("{\"type\":\"startupError\",\"name\":\"engine\"}");
            }
            if(!SpinWait.SpinUntil(()=>{lobby.Poll();return lobby.failure.Contains("engine");},3000) || !lobby.failed || lobby.ready)
                throw new Exception("Missing startup diagnostic: "+lobby.failure);
            Console.WriteLine("PASS Quest pre-ready retry and Android engine error");
        } finally {
            listener?.Stop();
            UnityEngine.AndroidJavaClass.StartupProbe=null;
            QuestLobby.Shutdown();
        }
    }
    static void Main(string[] args){
        CheckStartup();
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("HUSH_TEST_GROUP",Guid.NewGuid().ToString("N"));
        if(args.Length!=1 || !(args[0]=="auto" || args[0]=="relay" || args[0]=="lan" || args[0]=="dht"))
            throw new ArgumentException("Specify auto, relay, lan or dht");
        Environment.SetEnvironmentVariable("HUSH_TRANSPORT",args[0]=="auto" ? null : args[0]);
        using var headset=new Game(Path.Combine(path,"Quest"));
        headset.settings.name="VRGuest";
        var eye=Vector3.UnitY*1.71f;
        var hand=new Vector3(.21f,1.17f,.32f);
        var k=new Keys{vr=true,eye=eye,hand=hand,other=new Vector3(-.24f,1.21f,.3f),fingers=13};
        void Tap(float x,float y){headset.Step(new Keys{vr=true,mx=x,my=y,click=true,eye=eye,hand=hand},.014f);}
        void TapPc(PC.Game g, int x,int y){g.Step(new PC.Keys {click=true,mx=x,my=y},.014f);}
        PC.Game companion=null;
        Game second=null;
        var leftHand=new Vector3(-.32f,1.08f,.42f);
        var secondKeys=new Keys{vr=true,eye=eye,hand=leftHand,other=hand,fingers=10};
        void Wait(PC.Game g,Func<bool> ok,string label){
            var timer=Stopwatch.StartNew();
            while(!ok()){
                g.Step(new PC.Keys(),.014f);
                headset.Step(k,.014f);
                companion?.Step(new PC.Keys(),.014f);
                second?.Step(secondKeys,.014f);
                Thread.Sleep(12);
                if(timer.Elapsed.TotalSeconds>38)throw new Exception(label+" "+g.page+" "+g.status+" Quest "+headset.page+" "+headset.status+" "+headset.lobby?.status);
            }
            Console.WriteLine("PASS "+args[0]+" "+label+" "+timer.ElapsedMilliseconds+"ms");
        }
        try{
            using(var host=new PC.Game(Path.Combine(path,"host"))){
                TapPc(host,152,454);TapPc(host,960,424);TapPc(host,801,516);
                if(!host.Live || host.session.code!="PUBLIC")throw new Exception("public host");
                Tap(716,352);
                Wait(host,()=>headset.lobby?.rooms.Count==1,"PC public lobby on VR server list");
                Tap(599,300);
                Wait(host,()=>headset.Live && host.S.players.Count==2 && host.S.players[1].vr && host.S.players[1].hand==hand && host.S.players[1].fingers==13,"Quest join and hand pose on PC host");
                using (var extra=new PC.Game(Path.Combine(path,"extra"))) {
                    companion=extra;
                    TapPc(extra,152,454);
                    Wait(host,()=>PC.Checks.HasOneRoom(extra),"public listing for late PC");
                    TapPc(extra,600,303);
                    Wait(host,()=>extra.Live && headset.S.players.Count==3 &&
                        extra.session.id!=headset.session.id && extra.session.id!=host.session.id &&
                        extra.S.players[1].vr,"three mixed seats and ownership");
                    headset.SwapToolHand();
                    (k.hand,k.other)=(k.other,k.hand);
                    Wait(host,()=>host.S.players[1].left && extra.S.players[1].left &&
                        extra.S.players[1].hand==k.hand,"hand swap reaches both PCs");
                    headset.SwapToolHand();
                    (k.hand,k.other)=(k.other,k.hand);
                    Wait(host,()=>!host.S.players[1].left && !extra.S.players[1].left,"right hand restored");
                    host.Self.held=PC.I.Rifle;
                    host.Self.rounds=2;
                    Wait(host,()=>headset.S.players[0].held==I.Rifle && extra.S.players[0].held==PC.I.Rifle,"rifle equipped");
                    host.Step(new PC.Keys{click=true},.03f);
                    bool seenVR=false,seenPC=false;
                    Wait(host,()=>{
                        while(headset.session.TakeSound(out var vrCue))
                            if(vrCue.actor==host.Self.id && vrCue.sound==Sfx.gun)
                                seenVR=headset.session.PresentedPlayer(headset.S.players[0]).flash>0;
                        while(extra.session.TakeSound(out var pcCue))
                            if(pcCue.actor==host.Self.id && pcCue.sound==PC.Sfx.gun) seenPC=true;
                        return seenVR && seenPC;
                    },"PC shot reaches both listeners with VR muzzle flash");
                    host.S.day=10;
                    host.S.clock=359.92f;
                    Wait(host,()=>headset.S.BloodMoon && extra.S.BloodMoon && extra.S.NightEnd==840,"Blood Moon on all three");
                    host.S.clock=514.95f;
                    Wait(host,()=>headset.S.animals.Exists(a=>a.kind==K.HollowKing) &&
                        extra.S.animals.Exists(a=>a.kind==PC.K.HollowKing),"one host King replicates to PC and Quest");
                    host.S.clock=839.92f;
                    Wait(host,()=>headset.S.day==11 && extra.S.day==11 && !headset.S.BloodMoon,"shared daybreak");
                    companion=null;
                }
                headset.ReturnToBrowser();
                Wait(host,()=>headset.lobby.ready && !host.S.players[1].online,"leave, reopen VR browser");
            }
            using(var guest=new PC.Game(Path.Combine(path,"guest"))){
                Tap(841,517);
                if(headset.page==Page.Confirm)Tap(590,382);
                Wait(guest,()=>headset.Live && (args[0]=="lan" || headset.lobby.listed),"Quest private host");
                string code=headset.session.code;
                if(code.Length!=12)throw new Exception("wrong code length");
                TapPc(guest,152,454);
                guest.Step(new PC.Keys{typed=PC.Lobby.Format(code).ToLowerInvariant()},.014f);
                TapPc(guest,998,302);
                Wait(guest,()=>guest.Live && guest.S.players.Count==2 && guest.session.id!=headset.session.id && guest.S.seed==headset.S.seed && guest.S.players[0].vr,"PC joins private VR host with formatted code, two seats and same world");
                using (var mobile=new Game(Path.Combine(path,"secondVR"))) {
                    mobile.settings.name="Hickory";
                    second=mobile;
                    void Invite() {
                        mobile.Step(new Keys{vr=true,typed=Lobby.Format(code),eye=eye,hand=leftHand},.014f);
                        mobile.Step(new Keys{vr=true,mx=998,my=302,click=true,eye=eye,hand=leftHand},.014f);
                    }
                    mobile.Step(new Keys{vr=true,mx=716,my=352,click=true,eye=eye,hand=leftHand},.014f);
                    Wait(guest,()=>mobile.lobby?.ready==true,"second VR browser ready");
                    Invite();
                    Wait(guest,()=>mobile.Live && mobile.S.players.Count==3 && headset.S.players[2].hand==leftHand &&
                        guest.S.players.Count==3 && guest.S.players[2].vr && guest.S.players[2].fingers==10 &&
                        mobile.S.players[0].vr && !mobile.S.players[1].vr,"VR joins VR host alongside PC with independent hand poses");
                    int seat=mobile.session.id;
                    headset.S.Find(seat).bag[I.Glider]=1;
                    Wait(guest,()=>mobile.Self.bag[I.Glider]==1,"VR guest receives glider");
                    mobile.ReturnToBrowser();
                    Wait(guest,()=>!headset.S.Find(seat).online && mobile.lobby.ready,"VR guest disconnect");
                    mobile.invite="";
                    Invite();
                    Wait(guest,()=>mobile.Live && mobile.session.id==seat && mobile.Self.bag[I.Glider]==1 &&
                        headset.S.players.Count==3,"VR reconnect restores owner and inventory without duplicate seat");
                    headset.S.clock=headset.S.NightEnd-.12f;
                    Wait(guest,()=>guest.S.day==2 && mobile.S.day==2,"VR host shares dawn with both clients");
                    second=null;
                }
                headset.session.Checkpoint();
                headset.ReturnToBrowser();
                Wait(guest,()=>!guest.Live && headset.lobby.ready,"host exits and guest disconnects");
                Tap(837,560);
                Wait(guest,()=>headset.Live && headset.S.day==2 && headset.session.code!=code && (args[0]=="lan" || headset.lobby.listed),"private save resumes under new invite");
            }
        } finally {QuestLobby.Shutdown();}
    }
}
