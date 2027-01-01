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
        bool asked;
        public WoodsAudio(Game game)
        {
            g = game;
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
            if (s.clip == null || s.clip.Length < 2)
                return;
            var samples = new float[s.clip.Length / 2];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = BitConverter.ToInt16(s.clip, 2 * i) / 32768f;
            var clip = AudioClip.Create("radio", samples.Length, 1, 12000, false);
            clip.SetData(samples, 0);
            One(clip, U(s.pos), s.echo ? .78f : 1, 1);
            UnityEngine.Object.Destroy(clip, 4f);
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
        void Capture()
        {
            if (!g.voiceDown || !g.Live || !g.session.Remote && !g.session.Serving)
            {
                if (mic)
                {
                    Microphone.End(null);
                    UnityEngine.Object.Destroy(mic);
                    mic = null;
                }
                return;
            }
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                if (!asked)
                {
                    Application.RequestUserAuthorization(UserAuthorization.Microphone);
                    asked = true;
                }
                return;
            }
            if (!mic)
            {
                if (Microphone.devices.Length == 0)
                    return;
                mic = Microphone.Start(null, true, 2, 12000);
                offset = 0;
                return;
            }
            int current = Microphone.GetPosition(null);
            if (current < 0)
                return;
            int size = (current - offset + mic.samples) % mic.samples;
            if (size >= 1200)
            {
                size = Math.Min(size, 2400);
                float[] raw = new float[size * mic.channels];
                mic.GetData(raw, offset);
                offset = (offset + size) % mic.samples;
                byte[] buffer = new byte[size * 2];
                for (int i = 0; i < size; i++)
                {
                    short n = (short)(Mathf.Clamp(raw[i * mic.channels], -1, 1) * 32767);
                    buffer[i * 2] = (byte)n;
                    buffer[i * 2 + 1] = (byte)(n >> 8);
                }
                g.session.Talk(buffer, g.settings.allowEcho);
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
            Capture();
        }
        public void Dispose()
        {
            if (mic)
                Microphone.End(null);
            UnityEngine.Object.Destroy(root);
        }
    }
}
