using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameOptionsUtility.AA
{
    public class AudioOption : GameOption
    {
        static List<AudioSource> _audio;
        static readonly Dictionary<EntityId, float> _originalVolumes = new Dictionary<EntityId, float>();

        public static void AddAudio(AudioSource audio)
        {
            if (_audio == null)
                _audio = new List<AudioSource>();

            if (!_audio.Contains(audio))
            {
                _audio.Add(audio);
                _originalVolumes[audio.GetEntityId()] = audio.volume;
            }

            Get<AudioOption>().Apply();
        }

        public static void RemoveAudio(AudioSource audio)
        {
            if (_audio == null)
                _audio = new List<AudioSource>();

            if (_audio.Contains(audio))
            {
                EntityId id = audio.GetEntityId();
                if (_originalVolumes.TryGetValue(id, out float originalVolume))
                    audio.volume = originalVolume;
                _originalVolumes.Remove(id);
                _audio.Remove(audio);
            }
        }

        public override void Apply()
        {
            if (_audio == null)
                return;

            var graphic = Get<GraphicOption>();
            for (int i = _audio.Count - 1; i >= 0; i--)
            {
                var audio = _audio[i];
                if (audio == null)
                {
                    _audio.RemoveAt(i);
                    continue;
                }

                EntityId id = audio.GetEntityId();
                if (!_originalVolumes.TryGetValue(id, out float originalVolume))
                {
                    originalVolume = audio.volume;
                    _originalVolumes[id] = originalVolume;
                }

                float categoryVolume = 1f;
                if (audio.GetComponent<ShootAudioOption>()) categoryVolume = graphic.shootVolume;
                else if (audio.GetComponent<BGMAudioOption>()) categoryVolume = graphic.bgmVolume;
                audio.volume = originalVolume * categoryVolume;
            }
        }
    }
}
