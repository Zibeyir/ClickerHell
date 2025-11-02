using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SoundSwitcher : MonoBehaviour
{
    public static SoundSwitcher Instance;
    [Header("Clips to cycle through (drag here)")]
    public List<AudioClip> clips = new List<AudioClip>();

    [Header("Settings")]
    [Range(0f, 1f)] public float volume = 1f;
    public bool loop = false; // istəsən aktiv et

    [Header("Settings")]
    [SerializeField] AudioClip mainSoundClip;
    [SerializeField] AudioClip captureSoundClip;
    [SerializeField] AudioClip clip;

    private AudioSource _as;
    private int _index = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        _as = GetComponent<AudioSource>();
        _as.playOnAwake = false;
        _as.loop = loop;
        _as.volume = volume;

        if (clips.Count > 0) _as.clip = clips[_index];
    }

    void Update()
    {
        if (clips.Count == 0) return;

        // Right click: next sound
        if (Input.GetMouseButtonDown(1))
        {
            //NextClip();
        }

        // Left click: play if not already playing (no restart spam)
        if (Input.GetMouseButtonDown(0))
        {
            //PlayIfIdle();
        }
    }

    void NextClip()
    {
        _index = (_index + 1) % clips.Count;
        _as.clip = clips[_index];

        // Əgər hazırda səslənirsə, dəyişdikdən sonra dayandırmırıq.
        // Növbəti sol klikdə yeni klip start alacaq.
        _as.loop = loop;
        _as.volume = volume;
    }

    public void PlayIfIdle(SoundType soundType)
    {
        switch (soundType)
        {
            case SoundType.MainSound:
                clip = mainSoundClip;
                break;
            case SoundType.CaptureSound:
                clip = captureSoundClip;
                break;
            default:
                clip = null;
                break;
        }
        if (_as.clip != null)
        {
            _as.PlayOneShot(clip);            // restart etmir, yalnız boşdursa başlayır
        }
    }

    // İstəsən editor dəyişiklikləri anında tətbiq olunsun
    void OnValidate()
    {
        if (_as == null) _as = GetComponent<AudioSource>();
        if (_as != null)
        {
            _as.loop = loop;
            _as.volume = volume;
        }
    }
}
public enum SoundType
{
    MainSound,
    CaptureSound
}