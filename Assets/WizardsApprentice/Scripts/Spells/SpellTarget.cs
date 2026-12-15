// A practice dummy / target. Needs a Collider. Shakes and flashes when hit.
using System;
using System.Collections;
using UnityEngine;

namespace WizardsApprentice.Spells
{
    public class SpellTarget : MonoBehaviour
    {
        public ParticleSystem hitFx;
        public AudioClip hitSound;
        public float shakeAmount = 0.05f;
        public float shakeTime = 0.3f;

        public event Action<string> WasHit;
        Vector3 _basePos;
        Coroutine _shake;

        void Awake() => _basePos = transform.localPosition;

        public void Hit(string spellName)
        {
            if (hitFx) hitFx.Play();
            if (hitSound) AudioSource.PlayClipAtPoint(hitSound, transform.position);
            if (_shake != null) StopCoroutine(_shake);
            _shake = StartCoroutine(Shake());
            WasHit?.Invoke(spellName);
        }

        IEnumerator Shake()
        {
            float t = 0f;
            while (t < shakeTime)
            {
                transform.localPosition = _basePos + UnityEngine.Random.insideUnitSphere * shakeAmount;
                t += Time.deltaTime;
                yield return null;
            }
            transform.localPosition = _basePos;
        }
    }
}
