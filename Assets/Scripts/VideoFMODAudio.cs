using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Audio;
using UnityEngine.Experimental.Video;
using UnityEngine.Video;


// THIS IS NOT USED ANYMORE
// THIS IS NOT USED ANYMORE
// THIS IS NOT USED ANYMORE
// THIS IS NOT USED ANYMORE
// THIS IS NOT USED ANYMORE
// THIS IS NOT USED ANYMORE


// Plays a VideoPlayer's sound through FMOD.
// This project turns Unity's own audio off (Project Settings > Audio > Disable Unity Audio, because FMOD does the sound),
// so a VideoPlayer sending audio to an AudioSource is silent. This takes the video's audio samples and streams
// them into an FMOD sound instead. Used by CutsceneManager.
// With Unity audio off, the video decodes its sound faster than real time, so samples are queued here and
// fed to FMOD only as fast as FMOD plays them.
public class VideoFMODAudio : MonoBehaviour
{
    const float StartAfterSeconds = 0.1f;  // buffered audio needed before starting
    const float AheadSeconds = 0.5f;       // how far ahead of playback to keep FMOD's buffer filled
    const float BufferSeconds = 2f;        // size of FMOD's ring buffer

    AudioSampleProvider provider;
    FMOD.Sound sound;
    FMOD.Channel channel;
    bool active;
    int channels;
    uint bufferBytes, startBytes, aheadBytes;
    uint writeBytes;          // ring-buffer write position
    ulong totalWritten;       // bytes handed to FMOD so far
    ulong totalRead;          // bytes FMOD has played so far
    uint lastReadPos;

    readonly List<float> incoming = new List<float>();   // filled by the sample event (any thread)
    readonly object gate = new object();
    readonly List<float> queue = new List<float>();      // waiting to go to FMOD (main thread only)
    int queueHead;

    // call after the VideoPlayer is prepared (with audioOutputMode = APIOnly), right before Play()
    public void Begin(VideoPlayer vp)
    {
        Stop();
        if (vp.audioTrackCount == 0) return;
        provider = vp.GetAudioSampleProvider(0);
        if (provider == null || provider.channelCount == 0) return;

        channels = provider.channelCount;
        int rate = (int)provider.sampleRate;
        uint frameBytes = (uint)channels * sizeof(float);
        bufferBytes = (uint)(rate * BufferSeconds) * frameBytes;
        startBytes = (uint)(rate * StartAfterSeconds) * frameBytes;
        aheadBytes = (uint)(rate * AheadSeconds) * frameBytes;

        var info = new FMOD.CREATESOUNDEXINFO();
        info.cbsize = Marshal.SizeOf(typeof(FMOD.CREATESOUNDEXINFO));
        info.numchannels = channels;
        info.defaultfrequency = rate;
        info.format = FMOD.SOUND_FORMAT.PCMFLOAT;
        info.length = bufferBytes;
        var result = FMODUnity.RuntimeManager.CoreSystem.createSound("", FMOD.MODE.LOOP_NORMAL | FMOD.MODE.OPENUSER, ref info, out sound);
        if (result != FMOD.RESULT.OK) { Debug.LogWarning("VideoFMODAudio: createSound failed: " + result); return; }
        WriteSilence();

        provider.sampleFramesAvailable += OnSamples;
        provider.enableSampleFramesAvailableEvents = true;
        provider.freeSampleFrameCountLowThreshold = provider.maxSampleFrameCount / 2;
        active = true;
    }

    // the current volume (0..1), e.g. to fade the music out with the screen
    public void SetVolume(float volume)
    {
        if (channel.hasHandle()) channel.setVolume(volume);
    }

    void OnSamples(AudioSampleProvider p, uint frameCount)
    {
        if (frameCount == 0) return;
        using (var buffer = new NativeArray<float>((int)frameCount * p.channelCount, Allocator.Temp))
        {
            uint got = p.ConsumeSampleFrames(buffer);
            lock (gate)
            {
                for (int i = 0; i < got * p.channelCount; i++) incoming.Add(buffer[i]);
            }
        }
    }

    void Update()
    {
        if (!active) return;

        // pull samples here too, in case the provider's event doesn't fire
        if (provider != null && provider.availableSampleFrameCount > 0)
            OnSamples(provider, provider.availableSampleFrameCount);
        lock (gate)
        {
            if (incoming.Count > 0) { queue.AddRange(incoming); incoming.Clear(); }
        }

        if (channel.hasHandle())
        {
            channel.getPosition(out uint pos, FMOD.TIMEUNIT.PCMBYTES);
            uint step = pos >= lastReadPos ? pos - lastReadPos : pos + bufferBytes - lastReadPos;
            lastReadPos = pos;
            totalRead += step;
        }

        // keep FMOD's buffer about AheadSeconds ahead of what it's playing
        long ahead = (long)totalWritten - (long)totalRead;
        long want = (long)aheadBytes - ahead;
        int available = queue.Count - queueHead;
        if (want > 0 && available > 0)
        {
            int floats = (int)Mathf.Min(available, want / sizeof(float));
            floats -= floats % channels;
            if (floats > 0) Write(floats);
        }

        if (!channel.hasHandle())
        {
            if (totalWritten >= startBytes)
            {
                FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out FMOD.ChannelGroup master);
                FMODUnity.RuntimeManager.CoreSystem.playSound(sound, master, false, out channel);
            }
            return;
        }

        // pause rather than loop old audio if the video's sound runs dry
        bool starving = (long)totalWritten - (long)totalRead < (long)(startBytes / 2);
        channel.setPaused(starving);

        // drop what's already been sent so the queue doesn't grow forever
        if (queueHead > 48000 * 4) { queue.RemoveRange(0, queueHead); queueHead = 0; }
    }

    void Write(int floats)
    {
        uint bytes = (uint)floats * sizeof(float);
        if (sound.@lock(writeBytes, bytes, out IntPtr p1, out IntPtr p2, out uint l1, out uint l2) != FMOD.RESULT.OK) return;
        float[] chunk = new float[floats];
        queue.CopyTo(queueHead, chunk, 0, floats);
        Marshal.Copy(chunk, 0, p1, (int)(l1 / sizeof(float)));
        if (l2 > 0) Marshal.Copy(chunk, (int)(l1 / sizeof(float)), p2, (int)(l2 / sizeof(float)));
        sound.unlock(p1, p2, l1, l2);
        queueHead += floats;
        writeBytes = (writeBytes + bytes) % bufferBytes;
        totalWritten += bytes;
    }

    void WriteSilence()
    {
        if (sound.@lock(0, bufferBytes, out IntPtr p1, out IntPtr p2, out uint l1, out uint l2) != FMOD.RESULT.OK) return;
        Marshal.Copy(new float[l1 / sizeof(float)], 0, p1, (int)(l1 / sizeof(float)));
        sound.unlock(p1, p2, l1, l2);
    }

    public void Stop()
    {
        active = false;
        if (provider != null)
        {
            provider.enableSampleFramesAvailableEvents = false;
            provider.sampleFramesAvailable -= OnSamples;
            provider = null;
        }
        if (channel.hasHandle()) channel.stop();
        channel.clearHandle();
        if (sound.hasHandle()) sound.release();
        sound.clearHandle();
        lock (gate) incoming.Clear();
        queue.Clear();
        queueHead = 0;
        writeBytes = 0; totalWritten = 0; totalRead = 0; lastReadPos = 0;
    }

    void OnDestroy() => Stop();
}
