using System; // 설정 변경과 오류 형식
using System.IO; // 옵션 파일 쓰기 오류
using ProjectP.Core;
using ProjectP.Data; // 표시 모드와 효과음 설정
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectP.UI
{
    /// <summary>
    /// 타이틀과 Gameplay에서 공유하는 설정 창. 볼륨·창 모드·조작은 즉시 적용한다.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text masterValueText;
        [SerializeField] private TMP_Text bgmValueText;
        [SerializeField] private TMP_Text sfxValueText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button displayMode; // 전체 화면과 창 모드 전환
        [SerializeField] private Button reduceMotion; // 보드 연출 줄이기
        [SerializeField] private Button autoTutorial; // 첫 스테이지 조작 안내 자동 열기
        [SerializeField] private Button rightClick; // 우클릭 취소 입력의 허용
        [SerializeField] private TMP_Text errorLabel; // 저장 오류와 재시도 상태

        public event Action Closed;

        private bool listenersAdded;

        public void Open()
        {
            if (!listenersAdded) AddListeners();

            var audio = GameServices.Audio; // 효과음과 실제 볼륨 적용 서비스
            audio.ApplyVolume(); // 파일에서 다시 읽은 설정도 재생에 반영
            audio.PlayCue(GameSound.Ui); // 설정 진입의 버튼 피드백
            ShowValue(masterSlider, masterValueText, audio.GetVolume(VolumeChannel.Master));
            ShowValue(bgmSlider, bgmValueText, audio.GetVolume(VolumeChannel.Bgm));
            ShowValue(sfxSlider, sfxValueText, audio.GetVolume(VolumeChannel.Sfx));

            gameObject.SetActive(true);
            RefreshOptions(); // 현재 표시 모드와 접근성 설정 표시
        }

        public void Close()
        {
            CancelInvoke(nameof(PersistOptions)); // 마지막 슬라이더 변경의 저장 예약 정리
            if (!SaveOptions()) return; // 실패 시 설정을 확인하고 재시도할 화면 유지
            GameServices.Audio.PlayCue(GameSound.Ui); // 정상 닫기 피드백

            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void AddListeners()
        {
            masterSlider.onValueChanged.AddListener(v => OnSliderChanged(VolumeChannel.Master, v, masterValueText));
            bgmSlider.onValueChanged.AddListener(v => OnSliderChanged(VolumeChannel.Bgm, v, bgmValueText));
            sfxSlider.onValueChanged.AddListener(v => OnSliderChanged(VolumeChannel.Sfx, v, sfxValueText));
            closeButton.onClick.AddListener(Close);
            displayMode.onClick.AddListener(() => ChangeOption(settings => // 전체 화면 설정 변경과 즉시 적용
            { // 표시 모드 바꾸기 시작
                settings.fullScreen = !settings.fullScreen; // 두 표시 모드 전환
                settings.ApplyDisplay(); // 실제 실행 창에 반영
            })); // 표시 모드 바꾸기 끝
            reduceMotion.onClick.AddListener(() => ChangeOption(settings => settings.reduceMotion = !settings.reduceMotion)); // 보드 연출 단축 선택
            autoTutorial.onClick.AddListener(() => ChangeOption(settings => settings.autoTutorial = !settings.autoTutorial)); // 미완료 조작 안내 자동 표시 선택
            rightClick.onClick.AddListener(() => ChangeOption(settings => settings.rightClickCancels = !settings.rightClickCancels)); // 우클릭 입력 허용 선택
            listenersAdded = true;
        }

        private static void ShowValue(Slider slider, TMP_Text label, int value)
        {
            slider.SetValueWithoutNotify(value);
            label.text = value.ToString();
        }

        private void OnSliderChanged(VolumeChannel channel, float value, TMP_Text label) // 볼륨 즉시 반영과 드래그 저장 예약
        {
            var volume = Mathf.RoundToInt(value);
            GameServices.Audio.SetVolume(channel, volume);
            label.text = volume.ToString();
            CancelInvoke(nameof(PersistOptions)); // 직전 드래그 저장 예약 교체
            Invoke(nameof(PersistOptions), 0.2f); // 드래그 중 과도한 파일 쓰기 방지
        }

        private void ChangeOption(Action<SettingsData> update) // 사용자가 고른 설정의 적용과 저장
        { // 옵션 변경 시작
            update(GameServices.Save.Settings); // 화면·조작에 바로 쓰는 설정값 변경
            RefreshOptions(); // 실제 적용값으로 버튼 이름 갱신
            GameServices.Audio.PlayCue(GameSound.Ui); // 선택 결과 효과음
            PersistOptions(); // 단일 선택은 바로 파일에 기록
        } // 옵션 변경 끝

        private void RefreshOptions() // Text Key를 통해 옵션 버튼과 상태 표시
        { // 설정 상태 표시 시작
            var settings = GameServices.Save.Settings; // 저장과 게임에 적용 중인 실제 값
            displayMode.GetComponentInChildren<TMP_Text>().text = Label(settings.fullScreen ? "OPTIONS_FULLSCREEN" : "OPTIONS_WINDOW"); // 현재 창 모드
            reduceMotion.GetComponentInChildren<TMP_Text>().text = ToggleLabel("OPTIONS_MOTION", settings.reduceMotion); // 연출 줄이기 상태
            autoTutorial.GetComponentInChildren<TMP_Text>().text = ToggleLabel("OPTIONS_TUTORIAL", settings.autoTutorial); // 자동 조작 안내 상태
            rightClick.GetComponentInChildren<TMP_Text>().text = ToggleLabel("OPTIONS_RIGHT_CLICK", settings.rightClickCancels); // 우클릭 설정 상태
        } // 설정 상태 표시 끝

        private static string Label(string key) => GameServices.Data.Database.GetUiText(key); // 설정 Text Key의 한국어 문자열

        private static string ToggleLabel(string key, bool enabled) => $"{Label(key)} · {Label(enabled ? "OPTIONS_ON" : "OPTIONS_OFF")}"; // 이름과 켜짐 또는 꺼짐 표시 연결

        private void PersistOptions() => SaveOptions(); // 지연 저장에서 호출할 메서드

        private bool SaveOptions() // 진행 파일과 독립된 옵션 파일의 실제 저장
        { // 설정 저장 시작
            try // 파일 저장 결과 확인
            { // 옵션 파일 쓰기 시작
                GameServices.Save.SaveSettings(); // 새 게임에도 유지되는 옵션 저장
                errorLabel.text = ""; // 이전 저장 오류 안내 해제
                return true; // 정상 파일 기록 완료
            } // 옵션 파일 쓰기 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 계속 조작할 수 있는 파일 쓰기 실패
            { // 저장 실패 표시 시작
                errorLabel.text = Label("OPTIONS_SAVE_FAILED"); // 옵션 재시도 안내
                Debug.LogWarning($"옵션 저장 실패 · {error.GetType().Name}"); // 저장 장애의 원인 기록
                return false; // 닫기 요청에서 재시도 가능한 설정 창 유지
            } // 저장 실패 표시 끝
        } // 설정 저장 끝
    }
}
