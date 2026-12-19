using UnityEngine;
using UnityEngine.Audio;

public class RollingBallAgent : MonoBehaviour
{
    [SerializeField] private GameObject EffectParticle;
    [SerializeField] private float effectParticleLifetime = 1.5f;
    [SerializeField] private AudioSource sfxAudioSource;

    protected RockinRackinPrototype Controller { get; private set; }
    protected bool PendingDestroy { get; private set; }
    private float pushRingOutScoreExpiresAt;
    private bool wasAffectedByPushForceField;

    public Rigidbody Body { get; private set; }
    public float Health { get; set; }
    public bool IsEnemy => this is EnemyBall;

    public virtual void Configure(RockinRackinPrototype owner, float health, GameObject effect = null)
    {
        Controller = owner;
        if (effect != null)
        {
            EffectParticle = effect;
        }
        Health = health;
        Body = GetComponent<Rigidbody>();
        pushRingOutScoreExpiresAt = float.NegativeInfinity;
        wasAffectedByPushForceField = false;
        PendingDestroy = false;

        if (EffectParticle != null)
        {
            EffectParticle.SetActive(false);
        }
    }

    public void PlayEffectParticle()
    {
        if (EffectParticle == null)
        {
            return;
        }

        GameObject effect = Instantiate(EffectParticle, transform.position, transform.rotation);
        effect.transform.localScale = EffectParticle.transform.lossyScale;
        effect.SetActive(true);

        ParticleSystem[] particleSystems = effect.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            particleSystems[i].Play(true);
        }

        Destroy(effect, Mathf.Max(0.01f, effectParticleLifetime));
    }

    public float PlaySfx(AudioClip clip, float volume, AudioMixerGroup outputAudioMixerGroup)
    {
        if (clip == null)
        {
            return 0f;
        }

        CacheSfxAudioSource();
        sfxAudioSource.outputAudioMixerGroup = outputAudioMixerGroup;
        sfxAudioSource.PlayOneShot(clip, volume);
        return clip.length;
    }

    public void PrepareForDelayedDestroy()
    {
        PendingDestroy = true;

        if (Body != null)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Body.detectCollisions = false;
        }

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = false;
        }
    }

    public void MarkAffectedByPushForceField(float duration)
    {
        wasAffectedByPushForceField = true;
        pushRingOutScoreExpiresAt = Mathf.Max(pushRingOutScoreExpiresAt, Time.time + Mathf.Max(0f, duration));
    }

    public bool HasConfirmedPushRingOut(float minimumPlanarSpeed)
    {
        if (!wasAffectedByPushForceField || Time.time > pushRingOutScoreExpiresAt || Body == null)
        {
            return false;
        }

        Vector3 planarVelocity = Body.linearVelocity;
        planarVelocity.y = 0f;
        return planarVelocity.sqrMagnitude >= minimumPlanarSpeed * minimumPlanarSpeed;
    }

    private void CacheSfxAudioSource()
    {
        if (sfxAudioSource == null)
        {
            sfxAudioSource = GetComponent<AudioSource>();
        }

        if (sfxAudioSource == null)
        {
            sfxAudioSource = gameObject.AddComponent<AudioSource>();
        }

        sfxAudioSource.playOnAwake = false;
        sfxAudioSource.spatialBlend = 1f;
    }
}
