using System;
using System.Collections.Generic;
using UnityEngine;
using static Ridge.UnityClient.RidgeRenderer;
namespace Ridge.UnityClient
{
    public class WoodsAudio : IDisposable
    {
        readonly Game g;
        readonly GameObject root = new GameObject("Forest audio");
        readonly Dictionary<Sfx, AudioClip> sounds = new Dictionary<Sfx, AudioClip>();
        readonly AudioSource[] emitters = new AudioSource[30];
        readonly AudioSource grove, hollow, rain, fire, water,dayScore,nightSting;
        bool nightPlaying;
        int next;
        AudioClip mic;
        int offset;
        bool failed;
        float[] raw;
        float startTime;
        readonly VoicePlayback voices = new VoicePlayback();
        readonly AudioSource nearby;
        public WoodsAudio(Game game)
        {
            g = game;
            nearby = New("Nearby hunters");
            nearby.loop = true;
            nearby.spatialBlend = 0;
            nearby.priority = 8;
            nearby.clip = AudioClip.Create("Proximity", 1024, 2, AudioSettings.outputSampleRate, false);
            nearby.gameObject.AddComponent<VoiceOutput>().Init(voices);
            game.speech = PlayVoice;
            foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
                sounds[id] = Resources.Load<AudioClip>("Sounds/" + id);
            for (int i = 0; i < emitters.Length; i++)
                emitters[i] = New("Emitter " + i);
            grove = Loop("grove");
            hollow = Loop("hollow");
            rain = Loop("rain");
            fire = Loop("fire");
            water = Loop("water");
            dayScore=Loop("ridgeDay");
            nightSting=New("Title sting");
            nightSting.spatialBlend=0;
            nightSting.clip=Resources.Load<AudioClip>("Sounds/ridgeNight");
            nightSting.volume=.39f;
        }
        AudioSource New(string title)
        {
            var obj = new GameObject(title);
            obj.transform.SetParent(root.transform);
            var a = obj.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.dopplerLevel = 0;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
            a.minDistance = 3;
            a.maxDistance = 70;
            return a;
        }
        AudioSource Loop(string key)
        {
            var a = New(key);
            a.loop = true;
            a.volume = 0;
            a.spatialBlend = 0;
            a.clip = Resources.Load<AudioClip>("Sounds/" + key);
            a.Play();
            return a;
        }
        void PlayVoice(Speech s)
        {
            voices.Push(s, g.view.eye, g.view.dir);
            if (!nearby.isPlaying) nearby.Play();
        }
        void One(AudioClip clip, Vector3 p, float pitch, float volume, bool attenuated = false)
        {
            if (!clip)
                return;
            // Skip occupied channels rather than cutting off a long sound
            // when the pool wraps. Spatialization remains listener-relative.
            AudioSource a = null;
            for (int i=0; i<emitters.Length; i++)
            {
                var source = emitters[next];
                next = (next+1)%emitters.Length;
                if (!source.isPlaying) { a = source; break; }
            }
            if (!a) return;
            if (attenuated) { a.maxDistance = 160; a.minDistance = 150; }
            else { a.minDistance = 3; a.maxDistance = 70; }
            a.transform.position = p;
            a.clip = clip;
            a.spatialBlend = 1;
            a.pitch = pitch;
            a.volume = volume;
            a.Play();
        }
        void StopMic()
        {
            g.micActive = false;
            if (!mic) return;
            Microphone.End(null);
            UnityEngine.Object.Destroy(mic);
            mic = null;
        }
        public void Suspend()
        {
            StopMic();
            voices.Clear();
            nearby.Stop();
        }
        void Capture()
        {
            if (!Application.isFocused || !g.VoiceParty || !g.Captured || !g.voiceDown)
            {
                StopMic();
                failed = false;
                return;
            }
            if (failed) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            const string permission = UnityEngine.Android.Permission.Microphone;
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(permission))
            {
                failed = true;
                g.micError = "ALLOW MIC IN SETTINGS";
                UnityEngine.Android.Permission.RequestUserPermission(permission);
                return;
            }
#endif
            if (!mic)
            {
                if (Microphone.devices.Length > 0)
                {
                    Microphone.GetDeviceCaps(null, out int min, out int max);
                    int rate = max > 0 ? Mathf.Clamp(48000, min, max) : 48000;
                    mic = Microphone.Start(null, true, 1, rate);
                }
                if (!mic)
                {
                    failed = true;
                    g.micError = "CHECK MIC ACCESS";
                    return;
                }
                g.micError = null;
                startTime = Time.realtimeSinceStartup;
                offset = 0;
                int n = mic.frequency / 25 * mic.channels;
                if (raw == null || raw.Length != n) raw = new float[n];
                return;
            }
            int current = Microphone.GetPosition(null);
            if (current < 0 || !g.micActive && current == 0)
            {
                if (Time.realtimeSinceStartup - startTime > 1.5f)
                {
                    StopMic();
                    failed = true;
                    g.micError = "CHECK MIC ACCESS";
                }
                return;
            }
            g.micActive = true;
            int step = raw.Length / mic.channels;
            int pending = (current - offset + mic.samples) % mic.samples;
            if (pending > step * 4)
            {
                pending = step * 4;
                offset = (current - pending + mic.samples) % mic.samples;
            }
            while (pending >= step)
            {
                if (!mic.GetData(raw, offset)) break;
                g.session.Talk(VoicePcm.Packet(raw, mic.channels), g.settings.allowEcho);
                offset = (offset + step) % mic.samples;
                pending -= step;
            }
        }
        public void Frame()
        {
            float light = g.view.light;
            AudioListener.volume = g.settings.sound;
            if(g.TitleScore)
            {
                dayScore.volume=.32f*(1-.97f*g.NightReveal);
                if(!dayScore.isPlaying)dayScore.Play();
                bool night=g.NightReveal>.05f;
                if(night && !nightPlaying)nightSting.Play();
                nightPlaying=night;
            }
            else
            {
                if(dayScore.isPlaying)dayScore.Stop();
                if(nightSting.isPlaying)nightSting.Stop();
                nightPlaying=false;
            }
            float env = g.Live && g.S.silence > 0 ? .055f : .74f;
            grove.volume = env * light;
            hollow.volume = env * (1 - light);
            rain.volume = g.Live ? g.view.RainVolume : 0;
            fire.volume = g.view.firePower > 0 ? Mathf.Clamp01(1 - Vector3.Distance(U(g.view.fire), U(g.view.eye)) / 9) * .59f : 0;
            water.volume = g.Live ? .32f * Mathf.Clamp01(1 - Mathf.Abs(g.session.Land.Shore(g.view.eye.X, g.view.eye.Z)) / 10) : 0;
            if (g.Live)
                while (g.session.TakeSound(out var cue))
                {
                    float gain = cue.Volume(g.view.eye);
                    if (gain > 0 && sounds.TryGetValue(cue.sound, out var clip))
                        One(clip,U(cue.p),cue.Pitch,gain,true);
                }
            if (!g.VoiceParty || g.settings.mute || !Application.isFocused)
            {
                if (nearby.isPlaying) nearby.Stop();
                voices.Clear();
            }
            Capture();
        }
        public void Dispose()
        {
            Suspend();
            UnityEngine.Object.Destroy(nearby.clip);
            UnityEngine.Object.Destroy(root);
        }
    }
}
