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
            src.PlayOneShot(clip, volume * SfxScale);
        }

        /// <summary>name이 없으면 fallback을 대신 재생(새 효과음이 아직 안 왔을 때).</summary>
        public static void SfxOr(string name, string fallback, float volume = 1f, float pitch = 1f)
            => Sfx(GameAssets.Instance.Audio(name) != null ? name : fallback, volume, pitch);

        /// <summary>
        /// name이 있으면 그 소리를 제 음량·높이 그대로(사운드 세션이 맞춘 대로), 없을 때만 fallback을 fbVolume·fbPitch로 비틀어 대신 낸다.
        /// (SfxOr는 새 파일에도 대체용 음량·높이를 걸어 버려 — 사운드 세션 11-30 지적 — 새 카드 효과음 18개는 이걸 쓴다.)
        /// </summary>
        public static void SfxFb(string name, string fallback, float fbVolume = 1f, float fbPitch = 1f)
        {
            if (GameAssets.Instance.Audio(name) != null) Sfx(name);
            else Sfx(fallback, fbVolume, fbPitch);
        }

        /// <summary>배경음. 다른 곡이 나오고 있으면 0.4초에 줄였다가 바꿔 0.6초에 키운다. name = null이면 끈다.</summary>
        public static void Music(string name, float volume = 0.45f) { if (_i != null) { _i._musicVol = volume; _i.Switch(_i._music, name, volume * MusicScale, ref _i._musicCo); } }
        public static void Ambience(string name, float volume = 0.35f) { if (_i != null) { _i._ambVol = volume; _i.Switch(_i._amb, name, volume * SfxScale, ref _i._ambCo); } }

        /// <summary>설정의 음량(0~1): 배경음, 효과음(환경음 포함). 지금 나오는 곡에도 바로 적용한다.</summary>
        public static float MusicScale = 1f, SfxScale = 1f;
        float _musicVol = 0.45f, _ambVol = 0.35f;

        public static void SetScales(float music, float sfx)
        {
            MusicScale = Mathf.Clamp01(music); SfxScale = Mathf.Clamp01(sfx);
            if (_i == null) return;
            if (_i._music.isPlaying) _i._music.volume = _i._musicVol * MusicScale;
            if (_i._amb.isPlaying) _i._amb.volume = _i._ambVol * SfxScale;
        }

        Coroutine _musicCo, _ambCo;

        void Switch(AudioSource src, string name, float volume, ref Coroutine co)
        {
            var clip = name != null ? GameAssets.Instance.Audio(name) : null;
            if (name != null && clip == null) return;          // 파일이 없으면 지금 곡 그대로
            if (src.clip == clip && (clip == null || src.isPlaying)) return;
            if (co != null) StopCoroutine(co);
            co = StartCoroutine(SwitchCo(src, clip, volume));
        }

        static System.Collections.IEnumerator SwitchCo(AudioSource src, AudioClip clip, float volume)
        {
            if (src.isPlaying && src.clip != null)
            {
                float from = src.volume;
                for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { src.volume = Mathf.Lerp(from, 0f, t / 0.4f); yield return null; }
            }
            src.Stop();
            src.clip = clip;
            if (clip == null) yield break;
            src.volume = 0f;
            src.Play();
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { src.volume = Mathf.Lerp(0f, volume, t / 0.6f); yield return null; }
            src.volume = volume;
        }
    }
}
