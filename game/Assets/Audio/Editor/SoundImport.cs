// How the sound files are brought in: effects ready in memory, the score compressed on desktop and phone.
// On the web everything is decoded up front, because only decoded clips can be started on an exact sample.
using UnityEditor;
using UnityEngine;

namespace DBF.EditorTools
{
    public sealed class SoundImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (assetPath.IndexOf("Resources/Audio/", System.StringComparison.Ordinal) < 0) return;
            var a = (AudioImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool music = n.StartsWith("mus_"), place = n.StartsWith("amb_"), sting = n.StartsWith("sting_");
            a.forceToMono = false; a.loadInBackground = true;
            var s = a.defaultSampleSettings; s.compressionFormat = AudioCompressionFormat.Vorbis; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.quality = music ? .15f : place ? .08f : sting ? .35f : .3f; s.loadType = music || place ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.preloadAudioData = !(music || place);
            a.defaultSampleSettings = s;
            var w = s; w.compressionFormat = AudioCompressionFormat.AAC; w.loadType = AudioClipLoadType.DecompressOnLoad; w.quality = music ? .15f : place ? .08f : .3f; a.SetOverrideSampleSettings("WebGL", w);
        }
    }
}
