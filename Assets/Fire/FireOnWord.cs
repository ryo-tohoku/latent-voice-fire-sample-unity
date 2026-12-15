// FireOnWord — all the code a game needs for Latent Voice: subscribe to Voice.OnKeywordHeard, unsubscribe when disabled,
// and compare the word that arrives (as registered in the portal, in kana) with how loud it was said (0 to 1).
// A held command (a word you keep saying until it ends) arrives through Voice.OnHoldStarted and Voice.OnHoldEnded.
// Here ウィンドー is held: holding it gathers a fog over the ground, and its end word ブロウ blows it away: the fire drops, then recovers.
// What the fire and the wind look like is FireEffects.
using UnityEngine;
using Latent;

namespace LatentVoiceSamples
{
    public sealed class FireOnWord : MonoBehaviour
    {
        public string fireWord = "ファイア";
        public string stopWord = "ストップ";
        [Tooltip("The held command: the longer it is held, the harder its end word blows the fire down.")]
        public string windWord = "ウィンドー";
        [Tooltip("A word at least this loud (0 = silence, 1 = the loudest the microphone takes) is a loud word: the fire grows twice as much.")]
        [Range(0f, 1f)] public float loudFrom = 0.7f;
        public FireEffects effects;

        void OnEnable()
        {
            Voice.OnKeywordHeard += OnWord;
            Voice.OnHoldStarted += OnHoldStarted;
            Voice.OnHoldUpdated += OnHoldUpdated;
            Voice.OnHoldEnded += OnHoldEnded;
        }

        void OnDisable()
        {
            Voice.OnKeywordHeard -= OnWord;
            Voice.OnHoldStarted -= OnHoldStarted;
            Voice.OnHoldUpdated -= OnHoldUpdated;
            Voice.OnHoldEnded -= OnHoldEnded;
            effects.CancelCharge();
        }

        void OnWord(string word, float loudness)
        {
            bool loud = loudness >= loudFrom;
            if (word == fireWord) effects.Light(loud ? 1f : 0.4f);
            else if (word == stopWord) effects.PutOut();
        }

        // 0 = just started, 1 = held as long as it can be.
        static float ChargeOf(VoiceHoldInfo hold) { return Mathf.Clamp01(hold.HeldSeconds / Mathf.Max(hold.LimitSeconds, 0.1f)); }

        void OnHoldStarted(VoiceHoldInfo hold) { if (hold.Start == windWord) effects.Charge(0f); }

        void OnHoldUpdated(VoiceHoldInfo hold) { if (hold.Start == windWord) effects.Charge(ChargeOf(hold)); }

        // Ended by its end word: blow the fog away. Ended any other way (silence, the limit): the charge is dropped.
        void OnHoldEnded(VoiceHoldInfo hold)
        {
            if (hold.Start != windWord) return;
            if (hold.EndReason == VoiceHoldEnd.EndSound) effects.ReleaseWind(ChargeOf(hold));
            else effects.CancelCharge();
        }
    }
}
