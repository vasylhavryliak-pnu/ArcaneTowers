using System;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    [SerializeField] private float speed = 7f;
    [SerializeField] private float hitDistance = 0.15f;
    [SerializeField] private bool rotateTowardsTarget = true;
    [SerializeField] private float rotationOffsetDegrees = 0f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip flightLoopSound;
    [SerializeField, Range(0f, 1f)] private float flightVolume = 0.65f;
    [SerializeField] private bool loopFlightSound = true;

    [Header("VFX (Optional)")]
    [SerializeField] private bool enableFireTrail = false;
    [SerializeField] private float fireTrailScale = 1f;

    private DamageableEntity target;
    private Vector3 lastTargetPos;
    private float damage;
    private bool launched;
    private bool pointTargetMode;
    private Action onArrived;
    private AudioSource flightAudioSource;
    private GameObject fireTrailObj;
    public void Launch(DamageableEntity targetEntity, float projectileDamage)
    {
        target = targetEntity;
        damage = projectileDamage;
        lastTargetPos = targetEntity != null ? targetEntity.transform.position : transform.position;
        lastTargetPos.z = 0f;
        pointTargetMode = false;
        onArrived = null;
        launched = true;
        StartFlightSound();
        StartFireTrail();
    }

    public void LaunchToPoint(Vector3 destination, Action arrivedCallback)
    {
        target = null;
        damage = 0f;
        lastTargetPos = new Vector3(destination.x, destination.y, 0f);
        pointTargetMode = true;
        onArrived = arrivedCallback;
        launched = true;
        StartFlightSound();
        StartFireTrail();
    }

    private void Update()
    {
        if (!launched) return;

        if (MatchManager.Instance != null && MatchManager.Instance.IsMatchOver)
        {
            SimpleVfx.DetachAndStop(fireTrailObj);
            Destroy(gameObject);
            return;
        }

        if (!pointTargetMode && target != null && target.IsAlive)
        {
            lastTargetPos = target.transform.position;
            lastTargetPos.z = 0f;
        }

        Vector3 dir = lastTargetPos - transform.position;
        dir.z = 0f;

        if (rotateTowardsTarget && dir.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + rotationOffsetDegrees;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        transform.position = Vector3.MoveTowards(transform.position, lastTargetPos, speed * Time.deltaTime);

        if (Vector2.Distance(transform.position, lastTargetPos) <= hitDistance)
        {
            if (pointTargetMode)
            {
                onArrived?.Invoke();
            }
            else if (target != null && target.IsAlive)
            {
                target.TakeDamage(damage);
            }
            SimpleVfx.DetachAndStop(fireTrailObj);
            Destroy(gameObject);
        }
    }

    private void StartFlightSound()
    {
        if (flightLoopSound == null) return;

        flightAudioSource = gameObject.AddComponent<AudioSource>();
        flightAudioSource.clip = flightLoopSound;
        flightAudioSource.loop = loopFlightSound;
        flightAudioSource.playOnAwake = false;
        flightAudioSource.spatialBlend = 0f;
        flightAudioSource.volume = AudioManager.Instance != null
            ? flightVolume * AudioManager.Instance.MasterSfxVolume
            : flightVolume;
        flightAudioSource.Play();
    }

    private void StartFireTrail()
    {
        if (!enableFireTrail) return;
        fireTrailObj = SimpleVfx.AttachFireTrail(transform, GetComponentInChildren<SpriteRenderer>(), fireTrailScale);
    }
}