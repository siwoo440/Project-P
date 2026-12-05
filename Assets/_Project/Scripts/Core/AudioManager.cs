using System;
using ProjectP.Data;
using UnityEngine;

namespace ProjectP.Core
{
    public enum VolumeChannel
    {
        Master,
        Bgm,
        Sfx
    }

    /// <summary>
    /// BGM 1채널과 효과음 재생을 담당하고 설정의 볼륨을 적용한다.
    /// 선택·공격·피격과 메뉴 등 짧은 효과음의 공통 재생 채널.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private AudioSource bgmSource;
        private AudioSource sfxSource;
        private SettingsData settings;
        private GameAudioCues cues; // Boot에 등록된 상황별 효과음 원본
        private SettingsData CurrentSettings => GameServices.Save?.Settings ?? settings; // 파일에서 다시 읽은 현재 설정 적용

        public void Initialize(SettingsData settings, GameAudioCues cues = null) // 기존 볼륨과 효과음 원본 연결
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.cues = cues; // 실제 게임의 공통 효과음 참조

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            ApplyVolume();
        }

        public int GetVolume(VolumeChannel channel) => channel switch
        {
            VolumeChannel.Master => CurrentSettings.masterVolume, // 현재 설정의 마스터 볼륨
            VolumeChannel.Bgm => CurrentSettings.bgmVolume, // 현재 설정의 배경음 볼륨
            VolumeChannel.Sfx => CurrentSettings.sfxVolume, // 현재 설정의 효과음 볼륨
            _ => throw new ArgumentOutOfRangeException(nameof(channel))
        };

        /// <summary>
        /// 볼륨(0~100)을 바꾸고 바로 적용한다. UI는 설정 원본을 직접 고치지 않고 이 메서드로 요청한다.
        /// 디스크 저장은 SaveManager.SaveSettings()로 따로 한다.
        /// </summary>
        public void SetVolume(VolumeChannel channel, int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            var current = CurrentSettings; // 실제 옵션 파일에 기록할 설정 객체
            switch (channel)
            {
                case VolumeChannel.Master: current.masterVolume = value; break; // 마스터 볼륨 적용
                case VolumeChannel.Bgm: current.bgmVolume = value; break; // 배경음 볼륨 적용
                case VolumeChannel.Sfx: current.sfxVolume = value; break; // 효과음 볼륨 적용
                default: throw new ArgumentOutOfRangeException(nameof(channel));
            }

            ApplyVolume();
        }

        /// <summary>설정 볼륨을 다시 적용한다.</summary>
        public void ApplyVolume()
        {
            var current = CurrentSettings; // 방금 적용한 설정의 실제 볼륨
            var master = current.masterVolume / 100f; // 마스터 볼륨의 정규화
            bgmSource.volume = master * current.bgmVolume / 100f; // 배경음 채널의 최종 볼륨
            sfxSource.volume = master * current.sfxVolume / 100f; // 효과음 채널의 최종 볼륨
        }

        public void PlayBgm(AudioClip clip)
        {
            if (clip == null) return;
            if (bgmSource.clip == clip && bgmSource.isPlaying) return;

            bgmSource.clip = clip;
            bgmSource.Play();
        }

        public void StopBgm() => bgmSource.Stop();
        public void PlayCue(GameSound sound) => PlaySfx(cues?.Get(sound)); // 등록한 행동에 맞는 효과음만 재생

        public void PlaySfx(AudioClip clip)
        {
            if (clip == null) return;
            sfxSource.PlayOneShot(clip);
        }
    }
}
