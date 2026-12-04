using ProjectP.Core; // Boot가 등록한 게임 데이터
using ProjectP.Data; // 적 원본과 메인 캐릭터 방어력
using ProjectP.Gameplay.Battle; // 적 행동 상태와 읽기 전용 HUD
using TMPro; // 미리보기 버튼과 배치 안내
using UnityEngine; // 개발 씬 컴포넌트
using UnityEngine.UI; // 미리보기 제어 버튼

namespace ProjectP.Dev // 개발용 화면 영역
{ // 개발 화면 시작
    public sealed class DevBattlePreview : MonoBehaviour // 적 배치와 예고를 검사하는 개발 씬
    { // 개발 미리보기 시작
        public const int MaxEnemyCount = 5; // 기획서의 최대 동시 표시 적 수
        private static readonly string[] PrototypeEnemies = { "EN001", "EN002", "EN003" }; // 적 3종의 기본 배치 순서

        [SerializeField] private EnemyHudView[] cards; // 화면에 준비한 적 카드
        [SerializeField] private Button previewThree; // 일반 3명 배치 미리보기
        [SerializeField] private Button previewFive; // 최대 5명 배치 미리보기
        [SerializeField] private Button advance; // 카운트와 행동 순서 미리보기
        [SerializeField] private Button reset; // 현재 배치 초기화
        [SerializeField] private TMP_Text advanceLabel; // 현재 동작을 알려주는 진행 버튼 글자
        [SerializeField] private TMP_Text waveLabel; // 현재 표시 중인 적 수
        [SerializeField] private TMP_Text targetStatsLabel; // 피해 예고 계산에 사용할 기준 능력치

        private EnemyData[] prototypes; // 에셋에서 읽은 적 정의
        private EnemyActionState[] states; // 현재 배치한 적들의 행동 상태
        private CharacterStats targetStats; // 예고 대상의 방어·저항과 기타 스탯 사본

        private void Start() // Boot를 거친 뒤 개발 씬 초기화
        { // 미리보기 초기화 시작
            var database = GameServices.Data.Database; // 실제 전투에서 사용할 에셋 데이터베이스
            prototypes = new EnemyData[PrototypeEnemies.Length]; // 검증용 적 정의 배열
            for (var i = 0; i < prototypes.Length; i++) prototypes[i] = database.GetEnemy(PrototypeEnemies[i]); // ID 순서대로 적 정의 조회
            targetStats = database.GetCharacter("CH001").BaseStats; // 레벨 1 대표 메인 캐릭터를 피해 예고 대상에 사용
            targetStatsLabel.text = $"예고 대상 · CH001 Lv.1   방어력 {targetStats.Defense}   저항력 {targetStats.Resistance}"; // 피해 예고의 실제 기준 표시
            previewThree.onClick.AddListener(() => SetWave(3)); // 세 가지 적 유형 미리보기
            previewFive.onClick.AddListener(() => SetWave(MaxEnemyCount)); // 최대 배치 레이아웃 확인
            advance.onClick.AddListener(AdvancePreview); // 배치한 적의 다음 예고 확인
            reset.onClick.AddListener(() => SetWave(states.Length)); // 현재 배치의 카운트 초기화
            SetWave(3); // 일반 전투 규모 표시
        } // 미리보기 초기화 끝

        private void SetWave(int count) // 고정된 적 배치의 미리보기 갱신
        { // 배치 갱신 시작
            states = new EnemyActionState[count]; // 각 적에게 독립된 행동 상태 생성
            for (var i = 0; i < cards.Length; i++) // 화면 카드별 표시 상태 결정
            { // 카드 배치 시작
                var visible = i < count; // 현재 구성에 포함하는 카드 여부
                cards[i].gameObject.SetActive(visible); // 사용하지 않는 카드 공간 제거
                if (!visible) continue; // 숨긴 카드의 상태 생성 생략
                var data = PrototypeAt(i); // 왼쪽부터 사용하는 적 정의
                states[i] = new EnemyActionState(data.BaseActionCount, data.ActionPattern.Count); // 이 적의 기본 카운트와 패턴 설정
            } // 카드 배치 끝

            Render(); // 새 배치 상태 표시
        } // 배치 갱신 끝

        private void AdvancePreview() // 피해·보드 효과를 적용하지 않는 예고 조작
        { // 예고 조작 시작
            var hasReady = HasReadyEnemy(); // 다음 예고로 넘어갈 수 있는 적 유무
            foreach (var state in states) // 배치 순서대로 미리보기 상태 갱신
            { // 상태 갱신 시작
                if (hasReady) state.TryCompleteAction(); // 준비된 적만 다음 예고로 전환
                else state.Tick(); // 행동 가능 전이라면 카운트만 감소
            } // 상태 갱신 끝

            Render(); // 갱신한 적의 예고 표시
        } // 예고 조작 끝

        private void Render() // 현재 배치의 적 카드 표시
        { // 카드 다시 그리기 시작
            for (var i = 0; i < states.Length; i++) // 활성 적의 상태 표시
            { // 활성 적 표시 시작
                var data = PrototypeAt(i); // 이 자리에 표시할 적 데이터
                cards[i].Show(data, data.BaseStats.MaxHp, states[i], targetStats); // 피해 없는 미리보기와 예고 데이터 표시
            } // 활성 적 표시 끝

            waveLabel.text = $"적 배치  {states.Length} / {MaxEnemyCount}"; // 배치 인원과 최대치 안내
            advanceLabel.text = HasReadyEnemy() ? "다음 예고 보기" : "카운트 -1"; // 버튼에서 실행할 다음 미리보기 동작
        } // 카드 다시 그리기 끝

        private EnemyData PrototypeAt(int index) => prototypes[index % prototypes.Length]; // 추가 자리에 기존 세 유형 반복 배치

        private bool HasReadyEnemy() // 행동 가능 상태의 화면 존재 여부
        { // 행동 가능 적 검사 시작
            foreach (var state in states) // 현재 표시 중인 적 순회
            { // 행동 가능 비교 시작
                if (state.IsReady) return true; // 행동 가능한 적 발견
            } // 행동 가능 비교 끝

            return false; // 모두 카운트 진행 중
        } // 행동 가능 적 검사 끝
    } // 개발 미리보기 끝
} // 개발 화면 끝
