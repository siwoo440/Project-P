using UnityEngine; // Unity 스킬 에셋과 직렬화 필드

namespace ProjectP.Data // 대표 스킬 데이터 영역
{ // 데이터 영역 시작
    public enum SkillEffectKind // 스킬의 주효과
    { // 주효과 목록 시작
        Damage, // 공격 피해
        Heal, // 메인 체력 회복
        Shield, // 메인 보호막
        GrantActionPoints, // 행동력 지급
        CreateGems, // 지정 종류의 보석 생성
        ConvertGems, // 특정 종류의 보석 변환
        RandomizeGems, // 무작위 보석 변환
        GrantStatus // 지정한 상태 효과 부여
    } // 주효과 목록 끝

    public enum SkillDamageType // 공격력과 방어 계산 구분
    { // 피해 유형 목록 시작
        None, // 공격 피해 없음
        Physical, // 물리 공격력과 적 방어력
        Magic // 마법 공격력과 적 저항력
    } // 피해 유형 목록 끝

    public enum SkillTargetType // 대표 스킬의 적용 범위
    { // 대상 목록 시작
        None, // 대상 지정 없는 보드·행동력 효과
        SelectedEnemy, // 현재 선택한 적
        AllEnemies, // 살아 있는 모든 적
        MainCharacter // 메인 캐릭터
    } // 대상 목록 끝

    public enum SkillStatusEffect // 스킬에 연결할 상태 효과
    { // 상태 효과 목록 시작
        None, // 상태 효과 없음
        Shield, // 수치형 보호막
        DefenseUp, // 방어력 증가
        ResistanceUp // 저항력 증가
    } // 상태 효과 목록 끝

    [CreateAssetMenu(fileName = "Skill", menuName = "Project P/Skill Data")] // 대표 스킬 정의 생성 메뉴
    public sealed class SkillData : ScriptableObject // 스킬의 읽기 전용 원본 정의
    { // 스킬 정의 시작
        public const int MaxEnhanceLevel = 5; // 스킬 강화 상한

        [SerializeField] private string id; // 스킬 식별자
        [SerializeField] private SkillEffectKind effectKind; // 대표 스킬의 주효과
        [SerializeField] private SkillDamageType damageType; // 물리·마법 피해 구분
        [SerializeField] private SkillTargetType targetType; // 효과 대상 범위
        [SerializeField, Min(0f)] private float powerMultiplier; // 스탯 또는 상태 효과 비율
        [SerializeField, Min(1)] private int cooldown = 3; // 사용 후 대기 턴 수
        [SerializeField] private SkillStatusEffect statusEffect; // 함께 적용할 상태 효과
        [SerializeField, Min(0)] private int statusTurns; // 보호막 외 상태 효과의 지속 턴
        [SerializeField, Min(0)] private int fixedAmount; // 행동력처럼 정수인 추가 효과량
        [SerializeField, Min(0)] private int gemCount; // 보드에 영향을 주는 보석 개수
        [SerializeField] private GemType sourceGem; // 종류를 지정해 변환할 때 확인할 보석
        [SerializeField] private GemType resultGem; // 생성·변환 후 보석 종류

        public string Id => id; // 대표 스킬 ID 읽기
        public string NameTextKey => id + "_NAME"; // 이름 Localization 키
        public string AnimationKey => "ANIM_" + id; // 스킬 전용 애니메이션 키
        public string SoundKey => "SFX_" + id; // 스킬 전용 효과음 키
        public SkillEffectKind EffectKind => effectKind; // 주효과 읽기
        public SkillDamageType DamageType => damageType; // 피해 유형 읽기
        public SkillTargetType TargetType => targetType; // 대상 범위 읽기
        public float PowerMultiplier => powerMultiplier; // 효과 배율 읽기
        public int Cooldown => cooldown; // 기본 쿨타임 읽기
        public SkillStatusEffect StatusEffect => statusEffect; // 상태 효과 읽기
        public int StatusTurns => statusTurns; // 상태 효과 지속 턴 읽기
        public int FixedAmount => fixedAmount; // 정수 효과량 읽기
        public int GemCount => gemCount; // 적용할 보석 개수 읽기
        public GemType SourceGem => sourceGem; // 변환 대상 보석 읽기
        public GemType ResultGem => resultGem; // 결과 보석 종류 읽기

        public string EffectPreviewName => effectKind switch // 현지화 연결 전 공통 스킬 효과 안내
        { // 대표 효과 안내 시작
            SkillEffectKind.Damage => damageType == SkillDamageType.Physical ? "물리 공격" : "마법 공격", // 공격 유형 안내
            SkillEffectKind.Heal => "회복", // 메인 체력 회복
            SkillEffectKind.Shield => "보호막", // 메인 보호막
            SkillEffectKind.GrantActionPoints => "행동력 증가", // 다음 턴 행동력
            SkillEffectKind.CreateGems => "보석 생성", // 지정 일반 보석 생성
            SkillEffectKind.ConvertGems or SkillEffectKind.RandomizeGems => "보석 변환", // 일반 보석 변환
            _ => "상태 효과" // 방어력·저항력 등 상태 효과
        }; // 대표 효과 안내 끝
    } // 스킬 정의 끝
} // 데이터 영역 끝
