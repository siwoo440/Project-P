using UnityEngine; // 적 행동 에셋과 아이콘

namespace ProjectP.Data // 적 행동 데이터 영역
{ // 데이터 영역 시작
    public enum EnemyActionKind // 적의 다음 행동 분류
    { // 행동 종류 시작
        Damage, // 물리 또는 마법 피해
        Status, // 상태 효과 부여
        Board // 보드에 대한 방해
    } // 행동 종류 끝

    public enum EnemyActionTarget // 적 행동의 목적지
    { // 대상 목록 시작
        MainCharacter, // 플레이어의 메인 캐릭터
        PuzzleBoard // 플레이어의 퍼즐 보드
    } // 대상 목록 끝

    public enum EnemyStatusKind // 적 행동으로 부여하는 상태 효과
    { // 상태 목록 시작
        None, // 상태 적용 없음
        DamageOverTime // 턴마다 발동하는 지속 피해
    } // 상태 목록 끝

    public enum EnemyBoardEffect // 적의 보드 방해 방식
    { // 보드 효과 시작
        None, // 보드 영향 없음
        Lock // 선택한 칸의 보석 잠금
    } // 보드 효과 끝

    public enum EnemyBoardTarget // 보드 방해의 대상 선정 기준
    { // 보드 대상 시작
        None, // 보드 선택 없음
        RandomNormalGem // 무작위 일반 보석 칸
    } // 보드 대상 끝

    [CreateAssetMenu(fileName = "EnemySkill", menuName = "Project P/Enemy Skill Data")] // 적 개별 행동 생성 메뉴
    public sealed class EnemySkillData : ScriptableObject // 적의 행동 하나에 대한 원본 정의
    { // 적 행동 정의 시작
        [SerializeField] private string id; // 행동 고유 식별자
        [SerializeField] private string previewName; // 개발 화면 행동 이름
        [SerializeField] private Sprite icon; // 다음 행동 예고 아이콘
        [SerializeField] private EnemyActionKind kind; // 행동 분류
        [SerializeField] private EnemyActionTarget target; // 행동의 적용 대상
        [SerializeField] private SkillDamageType damageType; // 적용할 적의 물리·마법 공격력
        [SerializeField, Min(0f)] private float powerMultiplier; // 이 행동 전용 피해 배율
        [SerializeField] private EnemyStatusKind statusKind; // 부여할 상태 효과
        [SerializeField, Min(0)] private int statusAmount; // 상태 효과의 턴당 수치
        [SerializeField, Min(0)] private int durationTurns; // 상태나 보드 효과 지속 턴 수
        [SerializeField] private EnemyBoardEffect boardEffect; // 보드 방해 방식
        [SerializeField] private EnemyBoardTarget boardTarget; // 방해할 칸 선택 규칙
        [SerializeField, Min(0)] private int boardCellCount; // 방해에 적용할 칸 수

        public string Id => id; // 적 행동 ID 읽기
        public string NameTextKey => id + "_NAME"; // 추후 Localization에서 읽을 행동 이름 키
        public string PreviewName => previewName; // 개발 화면 행동 이름 읽기
        public Sprite Icon => icon; // 예고 아이콘 읽기
        public EnemyActionKind Kind => kind; // 행동 유형 읽기
        public EnemyActionTarget Target => target; // 행동 대상 읽기
        public SkillDamageType DamageType => damageType; // 공격력 유형 읽기
        public float PowerMultiplier => powerMultiplier; // 개별 배율 읽기
        public EnemyStatusKind StatusKind => statusKind; // 부여할 상태 효과 읽기
        public int StatusAmount => statusAmount; // 상태 효과 수치 읽기
        public int DurationTurns => durationTurns; // 행동 지속 턴 읽기
        public EnemyBoardEffect BoardEffect => boardEffect; // 보드 방해 종류 읽기
        public EnemyBoardTarget BoardTarget => boardTarget; // 대상 칸 선택 방식 읽기
        public int BoardCellCount => boardCellCount; // 방해할 칸 수 읽기

        public bool IsConfigured() // 지정한 행동의 필수 항목 확인
        { // 행동별 검사 시작
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(previewName)) return false; // 행동을 식별할 데이터 확인
            return kind switch // 유형에 맞는 수치와 목적지 검사
            { // 행동 유형 비교 시작
                EnemyActionKind.Damage => target == EnemyActionTarget.MainCharacter && // 공격 대상 확인
                    (damageType == SkillDamageType.Physical || damageType == SkillDamageType.Magic) && powerMultiplier > 0f && !float.IsInfinity(powerMultiplier), // 공격 유형과 배율 확인
                EnemyActionKind.Status => target == EnemyActionTarget.MainCharacter && statusKind == EnemyStatusKind.DamageOverTime && statusAmount > 0 && durationTurns > 0, // 상태 효과와 지속 턴 확인
                EnemyActionKind.Board => target == EnemyActionTarget.PuzzleBoard && boardEffect == EnemyBoardEffect.Lock && boardTarget == EnemyBoardTarget.RandomNormalGem && // 보드 방해의 효과와 대상 확인
                    boardCellCount > 0 && durationTurns > 0, // 방해할 칸 수와 지속 턴 확인
                _ => false // 인식하지 못한 행동 형태 거부
            }; // 행동 유형 비교 끝
        } // 행동별 검사 끝
    } // 적 행동 정의 끝
} // 데이터 영역 끝
