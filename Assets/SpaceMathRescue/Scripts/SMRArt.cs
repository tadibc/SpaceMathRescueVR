using UnityEngine;

namespace SpaceMathRescue
{
    /// <summary>
    /// Holds every model and material the game uses. The scene builder fills these in;
    /// swap in your own rockets / planets / asteroids here and the game will use them.
    /// </summary>
    public class SMRArt : MonoBehaviour
    {
        public static SMRArt I;

        [Header("Models (any prefab works - colliders are removed automatically)")]
        public GameObject[] asteroidModels;
        [Tooltip("Size (in metres) the asteroid models are scaled to.")]
        public float asteroidModelSize = 1.6f;

        [Header("Materials - solid (URP Lit / Unlit)")]
        public Material rock;          // fallback asteroid
        public Material crystal;       // number crystals
        public Material metal;         // pods, tank, cockpit
        public Material metalDark;
        public Material pupBody;       // space pups
        public Material pupBody2;
        public Material eyeWhite;
        public Material eyeBlack;
        public Material glowBlue;      // emissive bits
        public Material glowGreen;
        public Material glowGold;
        public Material glowRed;

        [Header("Materials - transparent (Sprites/Default)")]
        public Material panel;         // HUD panels
        public Material beam;          // laser + tractor beam
        public Material halo;          // hint glow / shield
        public Material fade;          // warp fade sphere

        [Header("Particles")]
        public Material particle;

        /// <summary>Panels draw just before other transparent things, so text on them is never hidden.</summary>
        public const int PanelQueue = 2990;

        void Awake()
        {
            I = this;
            if (panel != null) panel.renderQueue = PanelQueue;
        }

        public Material CloneTinted(Material m, Color c)
        {
            var copy = new Material(m);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", c);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", c);
            return copy;
        }
    }
}
