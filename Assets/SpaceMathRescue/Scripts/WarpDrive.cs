using System.Collections;
using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Phase 3 - WARP JUMP (Expensive / Impossible: travelling to another planet).
    /// Tank full -> a big WARP button appears on the dashboard. It uses the package's
    /// TWIST interaction: look at it and tilt your head to the side to launch.
    /// </summary>
    public class WarpDrive : MonoBehaviour
    {
        public Vector3 buttonPosition = new Vector3(0f, -0.42f, 1.35f);
        public Vector2 buttonSize = new Vector2(0.55f, 0.28f);
        public float hintAfterSeconds = 8f;

        bool _launched;

        public IEnumerator Run(string planetName)
        {
            var hud = SMRHud.I;
            hud.SetTitle(SMRLoc.Get("warp_title"));
            hud.SetQuestion(SMRLoc.Get("warp_q"));
            hud.SetFeedback(SMRLoc.F("next_stop", planetName), hud.good);
            hud.SetInfo(SMRLoc.Get("warp_info"));
            SMRGuide.GoTo(NovaSpot.Board);
            SMRGuide.SayKey("nova_warp");

            _launched = false;
            var button = SMRButton.Create(transform, buttonPosition, buttonSize, SMRLoc.Get("warp_btn"), 0.12f,
                new Color(0.85f, 0.15f, 0.2f, 0.95f), InteractMode.Twist, b => _launched = true);
            button.transform.localRotation = Quaternion.LookRotation(buttonPosition);
            button.SetHighlight(true);

            float waited = 0f;
            bool hinted = false;
            while (!_launched)
            {
                waited += Time.deltaTime;
                if (!hinted && waited > hintAfterSeconds)
                {
                    hinted = true;
                    hud.SetInfo(SMRLoc.Get("warp_hint"));
                    SMRGuide.Say(SMRLoc.Get("warp_hint"));
                }
                yield return null;
            }

            Destroy(button.gameObject);
            hud.SetQuestion(SMRLoc.Get("warp_go"));
            SMRGuide.Happy();
            hud.SetFeedback("", hud.good);
            hud.SetInfo("");
            hud.ShowBoard(false);
            SMRHud.I.SetFuel(0f);
            yield return SMRWorld.I.Warp();
            hud.ShowBoard(true);
        }
    }
}
