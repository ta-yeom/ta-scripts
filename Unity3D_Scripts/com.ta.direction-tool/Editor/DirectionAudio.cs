using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TA.DirectionTool.Editor
{
    // Unity's editor preview channel is global. UI explicitly opts into its use.
    public sealed class DirectionAudio : IDisposable
    {
        static readonly Type AudioUtil = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil");
        static readonly MethodInfo PlayMethod = AudioUtil?.GetMethod("PlayPreviewClip", BindingFlags.Static | BindingFlags.Public);
        static readonly MethodInfo StopMethod = AudioUtil?.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public);
        bool ownsPreview;
        public bool Supported => PlayMethod != null && StopMethod != null;
        public void Play(AudioClip clip, float offset = 0)
        {
            if (!Supported || clip == null || offset >= clip.length) return;
            Stop();
            PlayMethod.Invoke(null, new object[] { clip, Mathf.Clamp((int)(offset * clip.frequency), 0, clip.samples - 1), false });
            ownsPreview = true;
        }
        public void Stop() { if (ownsPreview) StopMethod.Invoke(null, null); ownsPreview = false; }
        public void Dispose() => Stop();
    }
}
