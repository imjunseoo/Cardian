using UnityEngine;

namespace Cardian
{
    /// <summary>효과음(변형 랜덤)·BGM·앰비언스. 이름 = ASSET_SPEC 6절 파일명. 파일이 없으면 조용히 넘어간다.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        static AudioManager _i;
        AudioSource[] _pool;
        AudioSource _music, _amb;
        int _next;

        public static void Create()
        {
            if (_i != null) return;
            var go = new GameObject("Audio");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<AudioManager>();
            _i._pool = new AudioSource[12];
            for (int k = 0; k < _i._pool.Length; k++) { _i._pool[k] = go.AddComponent<AudioSource>(); _i._pool[k].playOnAwake = false; }
            _i._music = go.AddComponent<AudioSource>();
            _i._music.loop = true; _i._music.playOnAwake = false;
            _i._amb = go.AddComponent<AudioSource>();
            _i._amb.loop = true; _i._amb.playOnAwake = false;
        }

        public static void Sfx(string name, float volume = 1f, float pitch = 1f)
        {
            if (_i == null) return;
            var clip = GameAssets.Instance.Audio(name);
            if (clip == null) return;
            var src = _i._pool[_i._next];
            _i._next = (_i._next + 1) % _i._pool.Length;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
        }

        /// <summary>name이 없으면 fallback을 대신 재생(새 효과음이 아직 안 왔을 때).</summary>
        public static void SfxOr(string name, string fallback, float volume = 1f, float pitch = 1f)
            => Sfx(GameAssets.Instance.Audio(name) != null ? name : fallback, volume, pitch);

        public static void Music(string name, float volume = 0.45f) => Loop(_i?._music, name, volume);
        public static void Ambience(string name, float volume = 0.35f) => Loop(_i?._amb, name, volume);

        static void Loop(AudioSource src, string name, float volume)
        {
            if (src == null) return;
            var clip = GameAssets.Instance.Audio(name);
            if (clip == null || src.clip == clip) return;
            src.clip = clip;
            src.volume = volume;
            src.Play();
        }
    }
}
