// FireOnWord — all the code a game needs for Latent Voice: subscribe to Voice.OnKeywordHeard, unsubscribe when disabled,
// and compare the word that arrives (as registered in the portal, in kana) with how loud it was said (0 to 1).
// When the fire word is a held command in the portal (ファイアーーー), Voice.OnHoldUpdated also arrives while the
// voice is held, and the fire keeps growing. What the fire looks like is FireEffects.
using UnityEngine;
using Latent;

namespace LatentVoiceSamples
{
    public sealed class FireOnWord : MonoBehaviour
    {
        public string fireWord = "ファイア";
        public string stopWord = "ストップ";
        [Tooltip("A word at least this loud (0 = silence, 1 = the loudest the microphone takes) is a loud word: the fire grows twice as much.")]
        [Range(0f, 1f)] public float loudFrom = 0.7f;
        [Tooltip("While the fire word is held (a held command), the fire grows one step each time the voice has been held this many seconds more.")]
        [Range(0.2f, 3f)] public float growEvery = 0.7f;
        public FireEffects effects;

        float _nextGrow;

        void OnEnable()
        {
            Voice.OnKeywordHeard += OnWord;
            Voice.OnHoldStarted += OnHoldStarted;
            Voice.OnHoldUpdated += OnHoldUpdated;
        }

        void OnDisable()
        {
            Voice.OnKeywordHeard -= OnWord;
            Voice.OnHoldStarted -= OnHoldStarted;
            Voice.OnHoldUpdated -= OnHoldUpdated;
        }

        void OnWord(string word, float loudness)
        {
            bool loud = loudness >= loudFrom;
            if (word == fireWord) effects.Light(loud ? 1f : 0.4f);
            else if (word == stopWord) effects.PutOut();
        }

        void OnHoldStarted(VoiceHoldInfo hold) { _nextGrow = growEvery; }

        void OnHoldUpdated(VoiceHoldInfo hold)
        {
            if (hold.Start != fireWord || hold.HeldSeconds < _nextGrow) return;
            _nextGrow += growEvery;
            effects.Light(0.4f);
        }
    }
}
