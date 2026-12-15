using RidahFPS.Controllers;
using UnityEngine;

namespace LUO.GameFramework
{
    public sealed class LuoFinishTrigger : MonoBehaviour
    {
        private bool fired;

        private void OnTriggerEnter(Collider other)
        {
            if (fired || other.GetComponentInParent<LZM>() == null) return;
            fired = true;
            LuoGameServices.Instance?.CompleteCurrentLevel("测试完成入口");
        }
    }
}
