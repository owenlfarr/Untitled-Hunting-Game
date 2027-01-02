using UnityEngine;

namespace Ridge.UnityClient
{
    // Runs on the DSP thread. Avoid scheduling a new AudioClip for every packet.
    public sealed class VoiceOutput : MonoBehaviour
    {
        volatile VoicePlayback source;
        int rate;
        public void Init(VoicePlayback playback)
        {
            rate = AudioSettings.outputSampleRate;
            source = playback;
        }
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (rate > 0) source?.Read(data, channels, rate);
        }
    }
}
