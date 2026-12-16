using UnityEngine;
using UnityEngine.UI;
using LUO.GameFramework;
namespace GameOptionsUtility
{
    [RequireComponent(typeof(Slider))]
    public class SensitivityVariant : MonoBehaviour
    {
        [SerializeField] private LuoLegacySettingsPanel settingsDraft;

        private void OnEnable()
        {
            var slider = GetComponent<Slider>();
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                var snapshot = settingsDraft.GetSettingsDraftSnapshot();
                if (snapshot != null) slider.SetValueWithoutNotify(snapshot.sensitivity);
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
            GetComponent<Slider>().value = GameOption.Get<GraphicOption>().sensitivity;
        }

        void UpdateOptions(float value)
        {
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                settingsDraft.TryUpdateSettingsDraft(s => s.sensitivity = value);
                return;
            }

            GameOption.Get<GraphicOption>().sensitivity = value;
        }

        private LuoLegacySettingsPanel FindSettingsDraft()
        {
            return settingsDraft != null ? settingsDraft : GetComponentInParent<LuoLegacySettingsPanel>(true);
        }
    }


}
