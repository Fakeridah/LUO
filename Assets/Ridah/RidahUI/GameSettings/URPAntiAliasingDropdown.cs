using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using LUO.GameFramework;

namespace GameOptionsUtility.URP
{
    [RequireComponent(typeof(Dropdown))]
    public class URPAntiAliasingDropdown : MonoBehaviour
    {
        public bool ApplyImmediately = true;
        [SerializeField] private LuoLegacySettingsPanel settingsDraft;

        private void OnEnable()
        {
            var dropdown = GetComponent<Dropdown>();
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                var snapshot = settingsDraft.GetSettingsDraftSnapshot();
                if (snapshot != null) dropdown.SetValueWithoutNotify(snapshot.legacyAntiAliasing);
            }
            else
            {
                InitializeEntries(dropdown);
            }

            dropdown.onValueChanged.RemoveListener(UpdateOptions);
            dropdown.onValueChanged.AddListener(UpdateOptions);
            if (settingsDraft == null) UpdateOptions(dropdown.value);
        }

        private void OnDisable()
        {
            var dropdown = GetComponent<Dropdown>();
            if (dropdown != null) dropdown.onValueChanged.RemoveListener(UpdateOptions);
        }

        public void InitializeEntries(Dropdown dropdown)
        {
            dropdown.options.Clear();
            dropdown.options.Add(new Dropdown.OptionData("None"));
            dropdown.options.Add(new Dropdown.OptionData("FXAA"));
            dropdown.options.Add(new Dropdown.OptionData("SMAA"));
            dropdown.options.Add(new Dropdown.OptionData("TAA"));
            dropdown.SetValueWithoutNotify((int)GameOption.Get<URPCameraOption>().antiAliasing);
        }

        void UpdateOptions(int value)
        {
            settingsDraft = FindSettingsDraft();
            if (settingsDraft != null)
            {
                settingsDraft.TryUpdateSettingsDraft(s => s.legacyAntiAliasing = value);
                return;
            }

            var option = GameOption.Get<URPCameraOption>();
            option.antiAliasing = (AntialiasingMode)value;

            if (ApplyImmediately)
                option.Apply();
        }

        private LuoLegacySettingsPanel FindSettingsDraft()
        {
            return settingsDraft != null ? settingsDraft : GetComponentInParent<LuoLegacySettingsPanel>(true);
        }
    }


}
