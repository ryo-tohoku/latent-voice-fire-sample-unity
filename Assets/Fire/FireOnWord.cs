// FireOnWord — all the code a game needs for Latent Voice: subscribe to Voice.OnKeywordHeard, unsubscribe when disabled,
// and compare the word that arrives (as registered in the portal, in kana) with how loud it was said (0 to 1).
// What the fire looks like is FireEffects.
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
        public FireEffects effects;

        void OnEnable() { Voice.OnKeywordHeard += OnWord; }
        void OnDisable() { Voice.OnKeywordHeard -= OnWord; }

        void OnWord(string word, float loudness)
        {
            bool loud = loudness >= loudFrom;
            if (word == fireWord) effects.Light(loud ? 1f : 0.4f);
            else if (word == stopWord) effects.PutOut();
        }
    }
}
