using System;
using UnityEngine;

namespace ProjectP.Data
{
    /// <summary>
    /// 사용자 설정. 게임 진행(SaveData)과 별도 파일로 저장한다.
    /// 새 게임으로 진행을 초기화해도 설정은 유지되어야 하기 때문이다.
    /// </summary>
    [Serializable]
    public class SettingsData
    {
        /// <summary>설정 포맷 버전. 필드 구조가 바뀌면 올리고 마이그레이션한다.</summary>
        public int settingsVersion = 1;

        // 볼륨 기본값은 레거시 옵션표 참고값이다. 기획서에서 확정되면 다시 맞춘다.
        [Range(0, 100)] public int masterVolume = 80;
        [Range(0, 100)] public int bgmVolume = 70;
        [Range(0, 100)] public int sfxVolume = 80;
        public bool fullScreen = true; // 기존 플레이어 기본값과 같은 전체 화면
        public bool reduceMotion; // 없어지는 보석과 낙하의 애니메이션 단축
        public bool autoTutorial = true; // 첫 도전에서 미완료 조작 안내 자동 열기
        public bool rightClickCancels = true; // Esc와 함께 우클릭으로 경로 취소

        public void ApplyDisplay() // 저장된 표시 모드의 실제 적용
        { // PC 플레이어의 화면 모드 적용 시작
#if UNITY_STANDALONE && !UNITY_EDITOR // 에디터와 테스트 창의 크기 변경 방지
            Screen.fullScreenMode = fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; // 전체 화면과 창 모드 선택
#endif // PC 플레이어 화면 변경 끝
        } // PC 플레이어의 화면 모드 적용 끝
    }
}
