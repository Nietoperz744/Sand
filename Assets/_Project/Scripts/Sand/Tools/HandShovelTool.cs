using Sandglass.Player;
using UnityEngine;

namespace Sandglass.Sand
{
    /// <summary>
    /// The bundled shovel. The scoop and tip animation lives in PlayerHands, and this
    /// class feeds the sand amounts and the dig moment into the SandTool base.
    /// </summary>
    public class HandShovelTool : SandTool
    {
        [SerializeField] PlayerHands hands;

        public override bool IsScooping => hands != null ? hands.IsScooping : base.IsScooping;

        public override bool TryPlayScoop() => hands != null ? hands.PlayScoop() : base.TryPlayScoop();

        public override bool ConsumeDig() => hands != null ? hands.ConsumeDig() : base.ConsumeDig();

        public override void PlayTip()
        {
            if (hands != null) hands.PlayTip();
            else base.PlayTip();
        }
    }
}
