using GameplayIngredients.Actions;
using UnityEngine;

namespace LUO.GameFramework
{
    public sealed class LuoSceneTransitionAction : ActionBase
    {
        private LuoGameServices owner;
        private string targetPath;
        public int RequestId { get; private set; }

        internal void Configure(LuoGameServices services, int requestId, string scenePath)
        {
            owner = services;
            RequestId = requestId;
            targetPath = scenePath;
        }

        public override void Execute(GameObject instigator = null)
        {
            if (owner != null) owner.StreamingCompleted(this, RequestId, targetPath);
        }
    }
}
