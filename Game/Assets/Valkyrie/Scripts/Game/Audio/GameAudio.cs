using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Valkyrie.Core.Audio;

namespace Valkyrie.Game.Audio
{
    /// <summary>
    /// Звук игры. Звуки собираются из кода в фоне при запуске, поэтому первые доли секунды игра может молчать.
    /// Записанный файл Resources/Audio/&lt;имя из Sfx или Tune&gt; заменяет собранный без правок кода.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        private const int Voices = 10;
        private const float FadeSeconds = 1.6f;

        private static GameAudio _instance;

        private readonly ConcurrentQueue<KeyValuePair<string, SoundData>> _ready = new ConcurrentQueue<KeyValuePair<string, SoundData>>();
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<Sfx, float> _lastPlayed = new Dictionary<Sfx, float>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private readonly AudioSource[] _music = new AudioSource[2];
        private int _nextVoice, _deck;
        private Tune? _tune;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _instance = null; }

        /// <summary>Сыграть звук. Один и тот же не чаще, чем раз в 40 мс: иначе удары по площади сливаются в треск.</summary>
        public static void Play(Sfx id, float volume = 1f, float pitchSpread = 0.06f)
        {
            if (_instance != null) _instance.PlayNow(id, volume, pitchSpread);
        }

        /// <summary>Какая музыка должна звучать. Можно звать каждый кадр. null — тишина.</summary>
        public static void Want(Tune? tune)
        {
            if (_instance != null) _instance._tune = tune;
        }

        private void Awake()
        {
            _instance = this;
            for (int i = 0; i < Voices; i++) _voices.Add(Source(false));
            for (int i = 0; i < 2; i++) _music[i] = Source(true);
            foreach (Sfx id in Enum.GetValues(typeof(Sfx))) Recorded(id.ToString());
            foreach (Tune id in Enum.GetValues(typeof(Tune))) Recorded(id.ToString());
            var known = new HashSet<string>(_clips.Keys);
            Task.Run(() => Build(known));
        }

        private AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        private void Recorded(string name)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip != null) _clips[name] = clip;
        }

        /// <summary>Идёт в фоне: к Unity отсюда обращаться нельзя, готовое забирает Update.</summary>
        private void Build(HashSet<string> known)
        {
            try
            {
                foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
                    if (!known.Contains(id.ToString())) _ready.Enqueue(new KeyValuePair<string, SoundData>(id.ToString(), SoundBank.Effect(id)));
                foreach (Tune id in Enum.GetValues(typeof(Tune)))
                    if (!known.Contains(id.ToString())) _ready.Enqueue(new KeyValuePair<string, SoundData>(id.ToString(), SoundBank.Music(id)));
            }
            catch (Exception e)
            {
                Debug.LogError("[Valkyrie] Звук не собрался: " + e);
            }
        }

        private void Update()
        {
            KeyValuePair<string, SoundData> made;
            if (_ready.TryDequeue(out made)) // по одному за кадр, чтобы не было рывка
            {
                SoundData d = made.Value;
                AudioClip clip = AudioClip.Create(made.Key, d.Samples.Length / d.Channels, d.Channels, d.Rate, false);
                clip.SetData(d.Samples, 0);
                _clips[made.Key] = clip;
            }
            UpdateMusic(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        private void UpdateMusic(float dt)
        {
            AudioClip want = null;
            if (_tune.HasValue) _clips.TryGetValue(_tune.Value.ToString(), out want);
            if (want != null && _music[_deck].clip != want)
            {
                _deck = 1 - _deck;
                if (_music[_deck].clip != want)
                {
                    _music[_deck].clip = want;
                    _music[_deck].volume = 0f;
                }
                if (!_music[_deck].isPlaying) _music[_deck].Play();
            }
            for (int i = 0; i < 2; i++)
            {
                bool on = i == _deck && _tune.HasValue && _music[i].clip == want;
                float level = on ? GameSettings.Master * GameSettings.Music : 0f;
                _music[i].volume = Mathf.MoveTowards(_music[i].volume, level, dt / FadeSeconds);
                if (!on && _music[i].volume <= 0f && _music[i].isPlaying) _music[i].Pause(); // при возвращении продолжит с того же места
                else if (on && !_music[i].isPlaying && _music[i].clip != null) _music[i].Play();
            }
        }

        private void PlayNow(Sfx id, float volume, float pitchSpread)
        {
            AudioClip clip;
            if (!_clips.TryGetValue(id.ToString(), out clip)) return;
            float last;
            if (_lastPlayed.TryGetValue(id, out last) && Time.unscaledTime - last < 0.04f) return;
            _lastPlayed[id] = Time.unscaledTime;
            AudioSource s = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            s.pitch = 1f + UnityEngine.Random.Range(-pitchSpread, pitchSpread);
            s.clip = clip;
            s.volume = volume * GameSettings.Master * GameSettings.Effects;
            s.Play();
        }

        private void OnDestroy() { if (_instance == this) _instance = null; }
    }
}
