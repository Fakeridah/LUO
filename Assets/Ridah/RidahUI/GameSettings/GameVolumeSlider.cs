using UnityEngine;
using UnityEngine.UI;
using LUO.GameFramework;
namespace GameOptionsUtility.AA
{
    [RequireComponent(typeof(Slider))]
    public class GameVolumeSlider : MonoBehaviour
    {
        [SerializeField] private LuoLegacySettingsPanel settingsDraft;

        private void OnEnable()
        {
            var slider = GetComponent<Slider>();
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                var snapshot = settingsDraft.GetSettingsDraftSnapshot();
                if (snapshot != null) slider.SetValueWithoutNotify(snapshot.masterVolume);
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
            GetComponent<Slider>().value = GameOption.Get<GraphicOption>().gameVolume;
        }

        void UpdateOptions(float value)
        {
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                settingsDraft.TryUpdateSettingsDraft(s => s.masterVolume = value);
                return;
            }

            GameOption.Get<GraphicOption>().gameVolume = value;
            AudioListener.volume = Mathf.Clamp01(value);
            var option = GameOption.Get<AudioOption>();
            option.Apply();
        }

        private LuoLegacySettingsPanel FindSettingsDraft()
        {
            return settingsDraft != null ? settingsDraft : GetComponentInParent<LuoLegacySettingsPanel>(true);
        }
    }


}
