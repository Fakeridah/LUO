using UnityEngine;
using UnityEngine.UI;
using LUO.GameFramework;
namespace GameOptionsUtility
{
    [RequireComponent(typeof(Slider))]
    public class ShootVolumeSlider : MonoBehaviour
    {
        [SerializeField] private LuoLegacySettingsPanel settingsDraft;

        private void OnEnable()
        {
            var slider = GetComponent<Slider>();
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                var snapshot = settingsDraft.GetSettingsDraftSnapshot();
                if (snapshot != null) slider.SetValueWithoutNotify(snapshot.effectsVolume);
            }
            else
            {
                InitializeEntries();
            }

            slider.onValueChanged.RemoveListener(UpdateOptions);
            slider.onValueChanged.AddListener(UpdateOptions);
        }

        private void OnDisable()
        {
            var slider = GetComponent<Slider>();
            if (slider != null) slider.onValueChanged.RemoveListener(UpdateOptions);
        }

        public void InitializeEntries()
        {
            GetComponent<Slider>().value = GameOption.Get<GraphicOption>().shootVolume;
        }

        void UpdateOptions(float value)
        {
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                settingsDraft.TryUpdateSettingsDraft(s => s.effectsVolume = value);
                return;
            }

            GameOption.Get<GraphicOption>().shootVolume = value;
            var option = GameOption.Get<AudioOption>();
            option.Apply();
        }

        private LuoLegacySettingsPanel FindSettingsDraft()
        {
            return settingsDraft != null ? settingsDraft : GetComponentInParent<LuoLegacySettingsPanel>(true);
        }
    }


}
