// Spell projectile prefab: a small glowing sphere (or particle system) with
// Rigidbody (Is Kinematic ON) + Sphere Collider (Is Trigger ON) + this script.
using UnityEngine;

namespace WizardsApprentice.Spells
{
    public class SpellProjectile : MonoBehaviour
    {
        public float lifetime = 4f;
        [Tooltip("Renderers / lights tinted with the spell colour")]
        public Renderer[] tintRenderers;
        public Light tintLight;
        public string colorProperty = "_BaseColor";
        public ParticleSystem impactFxPrefab;

        string _spellName;
        Vector3 _velocity;

        public void Launch(string spellName, Vector3 velocity, Color color)
        {
            _spellName = spellName;
            _velocity = velocity;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in tintRenderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(colorProperty, color);
                mpb.SetColor("_EmissionColor", color * 2f);
                r.SetPropertyBlock(mpb);
            }
            if (tintLight) tintLight.color = color;
            Destroy(gameObject, lifetime);
        }

        void Update() => transform.position += _velocity * Time.deltaTime;

        void OnTriggerEnter(Collider other)
        {
            var target = other.GetComponentInParent<SpellTarget>();
            if (target == null) return;
            target.Hit(_spellName);
            if (impactFxPrefab)
            {
                var fx = Instantiate(impactFxPrefab, transform.position, Quaternion.identity);
                Destroy(fx.gameObject, 3f);
            }
            Destroy(gameObject);
        }
    }
}
