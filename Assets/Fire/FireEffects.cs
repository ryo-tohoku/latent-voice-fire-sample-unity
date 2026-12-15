// FireEffects — how the sample's fire looks and sounds. Nothing here uses the SDK: replace it with your own game.
// Light() starts the fire; called again while it burns, the fire flares up and grows. PutOut() ends it.
// The ground fog is a Particle System in the scene (the Fog object): Charge() plays it, CancelCharge() stops it, ReleaseWind() blows it
// away and the fire drops (more for a bigger charge), then recovers by itself. The fire's glow and sound follow its size at every moment.
using UnityEngine;

namespace LatentVoiceSamples
{
    public sealed class FireEffects : MonoBehaviour
    {
        [Tooltip("The fire effect to play.")]
        public ParticleSystem fire;

        [Tooltip("Optional: a light that is on while the fire burns.")]
        public Light glow;

        [Tooltip("Optional: the fire's steady sound (a looping AudioSource), louder as the fire grows.")]
        public AudioSource sound;

        [Tooltip("Optional: the sound of the fire flaring up.")]
        public AudioClip flareSound;

        [Range(0f, 1f)] public float flareVolume = 0.7f;

        [Tooltip("How many steps the fire can grow.")]
        [Range(1, 5)] public int maxSize = 3;

        [Tooltip("The ground fog: a Particle System that is played while ウィンドー is held. Leave it empty for no fog.")]
        public ParticleSystem fog;

        [Tooltip("How fast the fog is blown away to the right when the end word comes.")]
        public float gustSpeed = 12f;

        [Tooltip("How many seconds the fire takes to come back after it was blown small.")]
        [Range(1f, 10f)] public float recoverSeconds = 4f;

        /// <summary>0 when out; 1 when lit; one more each time Light is called while it burns, up to maxSize.</summary>
        public int Size { get; private set; }

        float _baseSize, _baseRate, _baseGlow, _baseVolume, _flash;
        float _fogRate;
        float _dip, _dipFrom, _dipTo, _since = 99f;   // _dip: 0 = the fire is its full size, 1 = out. It drives size, glow and sound.

        void Awake()
        {
            _baseSize = fire.main.startSizeMultiplier;
            _baseRate = fire.emission.rateOverTimeMultiplier;
            _baseGlow = glow != null ? glow.intensity : 1f;
            _baseVolume = sound != null ? sound.volume : 1f;
            Size = fire.isEmitting ? 1 : 0;
            if (fog != null) _fogRate = fog.emission.rateOverTimeMultiplier;
            Apply();
        }

        /// <summary>The fog gathers: call it again and again with amount 0 (just started) to 1 (fully charged); it gets thicker.</summary>
        public void Charge(float amount)
        {
            if (fog == null) return;
            if (!fog.isEmitting)   // starting: the fog's own burst puffs at once
            {
                var gust = fog.velocityOverLifetime;
                gust.x = 0f;
                fog.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                fog.Play(true);
            }
            var emission = fog.emission;
            emission.rateOverTimeMultiplier = _fogRate * (0.4f + 0.6f * Mathf.Clamp01(amount));
        }

        /// <summary>The charge is dropped: the fog stops coming and fades away; the fire stays as it is.</summary>
        public void CancelCharge()
        {
            if (fog != null) fog.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>The fog is blown away and a lit fire drops: not out for a small charge, almost out for a full one.
        /// It then recovers by itself over recoverSeconds.</summary>
        public void ReleaseWind(float amount)
        {
            amount = Mathf.Clamp01(amount);
            float drop = 0.4f + 0.55f * amount;
            Debug.Log("[Fire sample] the wind is released (charge " + amount.ToString("0.00") + ", the fire drops to " + Mathf.RoundToInt(100 * (1f - drop)) + " %)", this);
            if (fog != null)
            {
                fog.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                var gust = fog.velocityOverLifetime;
                gust.x = gustSpeed;
            }
            if (Size > 0) { _dipFrom = _dip; _dipTo = drop; _since = 0f; }
        }

        public void Light() { Light(0.5f); }

        /// <summary>strength 0 (a quiet word) to 1 (a shout): a stronger word makes a bigger burst and flash, and a
        /// shout (0.75 or more) grows the fire two steps at once.</summary>
        public void Light(float strength)
        {
            strength = Mathf.Clamp01(strength);
            int steps = strength >= 0.75f ? 2 : 1;
            if (Size == 0)
            {
                Size = Mathf.Min(steps, maxSize);
                Debug.Log("[Fire sample] the fire is lit (strength " + strength.ToString("0.00") + ")", this);
                fire.Play(true);
            }
            else
            {
                Size = Mathf.Min(Size + steps, maxSize);
                Debug.Log("[Fire sample] the fire flares up (size " + Size + "/" + maxSize + ", strength " + strength.ToString("0.00") + ")", this);
                if (sound != null && flareSound != null) sound.PlayOneShot(flareSound, flareVolume * (0.5f + 0.5f * strength));
            }
            Apply();
            fire.Emit(Mathf.RoundToInt(40 * Size * (0.4f + 1.6f * strength)));   // a burst, so saying the word again always shows
            _flash = 0.4f + 1.2f * strength;
        }

        public void PutOut()
        {
            Debug.Log("[Fire sample] the fire is out", this);
            Size = 0;
            _dip = _dipTo = 0f;
            _since = 99f;
            fire.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Apply();
        }

        // Each size step makes the flames 35 % larger and denser; a blown fire is smaller by _dip.
        float Scale { get { return (1f + 0.35f * Mathf.Max(0, Size - 1)) * (1f - _dip); } }

        void Apply()
        {
            float scale = Scale;
            var main = fire.main;
            main.startSizeMultiplier = _baseSize * scale;
            var emission = fire.emission;
            emission.rateOverTimeMultiplier = _baseRate * scale;
            if (glow != null) glow.enabled = Size > 0;
            if (sound != null && Size > 0 && !sound.isPlaying) { sound.volume = 0f; sound.Play(); }
        }

        // The glow and the sound follow the size, with a short flash after each word; the sound fades out with the flames.
        // After a release the fire drops quickly, stays low for a moment, then comes back smoothly.
        void Update()
        {
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 2f);
            bool dipping = _since < 1.05f + recoverSeconds;
            if (dipping)
            {
                _since += Time.deltaTime;
                if (_since < 0.25f) _dip = Mathf.Lerp(_dipFrom, _dipTo, _since / 0.25f);
                else if (_since < 1.05f) _dip = _dipTo;
                else _dip = Mathf.Lerp(_dipTo, 0f, Mathf.SmoothStep(0f, 1f, (_since - 1.05f) / recoverSeconds));
                if (_since >= 1.05f + recoverSeconds) _dip = 0f;
                Apply();
            }
            if (glow != null && Size > 0)
                glow.intensity = _baseGlow * Scale * (1f + 1.5f * _flash);
            if (sound != null && sound.isPlaying)
            {
                float target = Size == 0 ? 0f : _baseVolume * (0.6f + 0.2f * (Size - 1)) * (1f - _dip) * (1f + 0.5f * _flash);
                float speed = dipping ? 100f : Size == 0 ? 0.8f : 3f;   // while the fire dips or returns, the sound is exactly its size
                sound.volume = Mathf.MoveTowards(sound.volume, Mathf.Min(1f, target), Time.deltaTime * speed);
                if (Size == 0 && sound.volume <= 0f) sound.Stop();
            }
        }
    }
}
