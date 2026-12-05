using System; // 진행 단계 비트와 저장 오류 검사
using System.IO; // 진행 저장 파일 오류
using ProjectP.Data; // 첫 플레이 저장 형식
using UnityEngine; // 저장 실패 진단

namespace ProjectP.Data // 새 게임의 첫 플레이 저장 상태
{ // 튜토리얼 기록 시작
    [Flags] // 성공한 조작의 개별 저장
    public enum FirstPlayStep // 플레이어가 실제로 수행한 학습 단계
    { // 학습 항목 시작
        None = 0, // 아직 기록된 조작 없음
        Welcome = 1 << 0, // 우주선 첫 인사 확인
        Planet = 1 << 1, // 행성 또는 캠페인 선택 성공
        Enter = 1 << 2, // Gameplay 입장과 초기화 완료
        Move = 1 << 3, // 연결 방 이동 성공
        Target = 1 << 4, // 생존한 공격 대상 선택
        Connect = 1 << 5, // 경로 확정과 낙하 보충 완료
        Backtrack = 1 << 6, // 이전 보석으로 되돌리기
        Cancel = 1 << 7, // 실제 경로 취소
        Pass = 1 << 8, // 실제 턴 넘기기
        Physical = 1 << 9, // 물리 피해 적용
        Magic = 1 << 10, // 마법 피해 적용
        Heal = 1 << 11, // 체력 회복 적용
        Chaos = 1 << 12, // 적 행동 지연 적용
        Balance = 1 << 13, // 다음 턴 행동력 확보
        Skill = 1 << 14, // 대표 스킬 실행 성공
        Combo = 1 << 15, // 연속 콤보 발동
        Enhanced = 1 << 16, // 강화 보석 생성
        RainbowCreated = 1 << 17, // 무지개 보석 생성
        RainbowClick = 1 << 18, // 무지개 클릭 기술 사용
        RainbowUltimate = 1 << 19, // 무지개 필살기 사용
        Fever = 1 << 20, // 실제 피버 시작
        Victory = 1 << 21, // 첫 승리 보상 확인
        Shop = 1 << 22, // 첫 상점 방문과 이용 종료
        Settlement = 1 << 23, // 스테이지 정산 완료
        Growth = 1 << 24, // 허브 성장 화면 진입
        All = (1 << 25) - 1 // 전체 조작과 안내의 완료 기준
    } // 학습 항목 끝
} // 튜토리얼 기록 끝

namespace ProjectP.Core // 씬 간 첫 플레이 진행 서비스
{ // 진행 서비스 시작
    internal static class FirstPlayProgress // 저장한 단계와 화면 표시 옵션의 공통 진입점
    { // 진행 상태 처리 시작
        public static bool Enabled => GameServices.Save?.Data?.firstPlayGuide == true; // 새 게임에서 시작한 안내 여부
        public static bool Hidden => GameServices.Save?.Data?.firstPlayGuideHidden == true; // 이어하기에도 적용하는 숨김 여부
        public static FirstPlayStep Steps => GameServices.Save?.Data?.firstPlaySteps ?? FirstPlayStep.None; // 현재 저장된 학습 항목
        public static bool Has(FirstPlayStep step) => (Steps & step) == step; // 묶인 항목을 모두 완료했는지 확인
        public static bool ShowAutomatically => Enabled && !Hidden && GameServices.Save.Settings.autoTutorial; // 옵션과 건너뛰기를 반영한 자동 안내

        public static void Record(FirstPlayStep steps) // 실제 성공한 새 조작을 이전 체크포인트에 추가
        { // 첫 플레이 기록 시작
            if (!Enabled || Has(steps)) return; // 이전 저장과 이미 완료한 성공 제외
            var candidate = GameServices.Save.CopyForUpdate(); // 기존 보드 체크포인트를 유지한 저장 후보
            candidate.firstPlaySteps |= steps; // 이번에 성공한 모든 조작 기록
            Commit(candidate); // 저장 성공 후 화면에 반영
        } // 첫 플레이 기록 끝

        public static void SetHidden(bool hidden) // 건너뛰기 또는 수동으로 다시 열기 저장
        { // 안내 표시 저장 시작
            if (!Enabled || Hidden == hidden) return; // 달라진 숨김 상태만 저장
            var candidate = GameServices.Save.CopyForUpdate(); // 진행과 보상을 유지한 저장 후보
            candidate.firstPlayGuideHidden = hidden; // 안내 표시 선호 반영
            Commit(candidate); // 원자적 진행 파일 교체
        } // 안내 표시 저장 끝

        private static void Commit(SaveData candidate) // 튜토리얼 기록 실패가 게임 조작을 막지 않도록 처리
        { // 안내 저장 시도 시작
            try // 기존 저장 방식으로 진행 기록
            { // 저장 시도 시작
                GameServices.Save.Commit(candidate); // 플레이어 진행의 독립 후보 확정
            } // 저장 시도 끝
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 디스크나 권한으로 기록할 수 없는 경우
            { // 저장 실패 기록 시작
                Debug.LogWarning($"튜토리얼 저장 실패 · {error.GetType().Name}"); // 정상 게임 진행을 유지한 실패 안내
            } // 저장 실패 기록 끝
        } // 안내 저장 시도 끝
    } // 진행 상태 처리 끝
} // 진행 서비스 끝
