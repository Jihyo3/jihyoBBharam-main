using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : Singleton<AudioManager>
{
    public static AudioManager instance;

    [Header("Background Music")]
    public AudioSource bgmSource;

    [Header("Sound Effects")]
    public AudioSource[] sfxSource;
    public List<AudioClip> sfxClips;
    public int initialSFXSourceCount = 10;

    private int sfxSourceIndex = 0;
    private Dictionary<string, AudioClip> sfxDictionary;

    protected override void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        else
        {
            Destroy(gameObject);
            return;
        }

        sfxDictionary = new Dictionary<string, AudioClip>();

        if (sfxClips != null)
        {
            foreach (var clip in sfxClips)
            {
                if (null != clip)
                    sfxDictionary[clip.name] = clip;
            }
        }

        else
        {
            Debug.Log("Clip List is Null");
        }

        // Resources/Sound 폴더의 효과음도 자동 등록 (씬의 목록에 빠진 Upgrade, EnemyHit 등)
        // → 이 폴더에 효과음 파일을 넣기만 하면 파일 이름으로 PlaySFX 가능
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sound"))
        {
            if (null != clip && !sfxDictionary.ContainsKey(clip.name))
                sfxDictionary[clip.name] = clip;
        }

        // 소리 파일들이 "미리 불러오기" 꺼짐이라 처음 재생할 때 소리가 빠질 수 있어서 시작할 때 미리 불러둠
        foreach (AudioClip clip in sfxDictionary.Values)
        {
            if (AudioDataLoadState.Unloaded == clip.loadState)
                clip.LoadAudioData();
        }

        InitializeSFX(initialSFXSourceCount);
    }

    private void InitializeSFX(int count)
    {
        sfxSource = new AudioSource[count];
        for (int i = 0; i < count; i++)
        {
            sfxSource[i] = CreateSFXSource();
        }
    }

    public void PlayBGM(AudioClip clip)
    {
        if (null == bgmSource)
            return;

        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            return;
        }

        if (null != clip && AudioDataLoadState.Unloaded == clip.loadState)
            clip.LoadAudioData();

        bgmSource.clip = clip;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (null != bgmSource)
            bgmSource.Stop();
    }

    public void PlaySFX(string clipName)
    {
        if (sfxDictionary.ContainsKey(clipName))
        {
            AudioSource sfxSource = GetAvilableSFXSource();
            sfxSource.PlayOneShot(sfxDictionary[clipName]);
        }
    }

    private AudioSource GetAvilableSFXSource()
    {
        for (int i = 0; i < sfxSource.Length; i++)
        {
            int index = (sfxSourceIndex + i) % sfxSource.Length;
            if (!sfxSource[index].isPlaying)
            {
                sfxSourceIndex = index;
                return sfxSource[index];
            }
        }

        ExpandSFX();
        return sfxSource[sfxSourceIndex];
    }

    private void ExpandSFX()
    {
        int newLength = sfxSource.Length + 1;
        AudioSource[] newArr = new AudioSource[newLength];
        for (int i = 0; i < sfxSource.Length; i++)
        {
            newArr[i] = sfxSource[i];
        }

        newArr[newLength - 1] = CreateSFXSource();
        sfxSource = newArr;
        sfxSourceIndex = newLength - 1;
    }

    public void SFXSourceCount(int count)
    {
        if (count > sfxSource.Length)
        {
            AudioSource[] newArr = new AudioSource[count];
            for (int i = 0; i < sfxSource.Length; i++)
            {
                newArr[i] = sfxSource[i];
            }

            for (int i = sfxSource.Length; i < count; i++)
            {
                newArr[i] = CreateSFXSource();
            }
            sfxSource = newArr;
        }

        else if (count < sfxSource.Length)
        {
            for (int i = count; i < sfxSource.Length; i++)
            {
                Destroy(sfxSource[i].gameObject);
            }

            AudioSource[] newArr = new AudioSource[count];

            for (int i = 0; i < count; i++)
            {
                newArr[i] = sfxSource[i];
            }

            sfxSource = newArr;
        }
    }

    private AudioSource CreateSFXSource()
    {
        GameObject sfxObj = new GameObject("SFX Source");
        sfxObj.transform.parent = transform;
        AudioSource newSource = sfxObj.AddComponent<AudioSource>();
        return newSource;
    }
}
