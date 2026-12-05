using System; // 고유 패시브 직렬화
using System.Collections.Generic; // 보유 스킬 목록
using UnityEngine; // 캐릭터 ScriptableObject

namespace ProjectP.Data // 캐릭터 데이터 영역
{ // 데이터 영역 시작
    public enum CharacterArchetype // 캐릭터의 설계 유형
    { // 캐릭터 유형 시작
        Physical, // 물리 공격형
        Magic, // 마법 공격형
        Survival, // 생존·보호막형
        BoardControl // 보드·행동력 조작형
    } // 캐릭터 유형 끝

    public enum PassiveTrigger // 고유 패시브의 발동 조건
    { // 조건 목록 시작
        WhileInParty, // 패시브 슬롯 편성 유지 중
        BattleStart // 전투 시작 시
    } // 조건 목록 끝

    public enum PassiveEffectKind // 패시브의 적용 항목
    { // 적용 항목 시작
        PhysicalAttackPercent, // 메인 물리 공격력 비율
        MagicAttackPercent, // 메인 마법 공격력 비율
        MaxHpPercent, // 메인 최대 체력 비율
        DefensePercent, // 메인 방어력 비율
        ResistancePercent, // 메인 저항력 비율
        RecoveryPercent, // 메인 회복량 비율
        Shield, // 메인에게 주는 보호막 수치
        ActionPoints // 지급할 행동력 수
    } // 적용 항목 끝

    [Serializable] // 소유 캐릭터 에셋 안에 저장하는 고유 패시브
    public sealed class PassiveData // 슬롯에 따라 활성화하는 패시브 정의
    { // 고유 패시브 시작
        [SerializeField] private string id; // 고유 패시브 식별자
        [SerializeField] private PassiveTrigger trigger; // 발동 조건
        [SerializeField] private PassiveEffectKind effectKind; // 적용 효과
        [SerializeField, Min(0f)] private float amount; // 비율 또는 고정 효과량

        public string Id => id; // 고유 패시브 ID 읽기
        public string NameTextKey => id + "_NAME"; // 표시 이름의 Localization 키
        public PassiveTrigger Trigger => trigger; // 발동 조건 읽기
        public PassiveEffectKind EffectKind => effectKind; // 효과 항목 읽기
        public float Amount => amount; // 비율 또는 고정량 읽기
    } // 고유 패시브 끝

    [CreateAssetMenu(fileName = "Character", menuName = "Project P/Character Data")] // 캐릭터 정의 생성 메뉴
    public sealed class CharacterData : ScriptableObject // 캐릭터 원본 정의
    { // 캐릭터 정의 시작
        [SerializeField] private string id; // 캐릭터 식별자
        [SerializeField] private Sprite portrait; // 전투 HUD의 캐릭터 초상화
        [SerializeField] private CharacterArchetype archetype; // 캐릭터 설계 유형
        [SerializeField] private bool startsUnlocked; // 새 게임 시작 보유 여부
        [SerializeField] private CharacterStats baseStats; // 레벨 1 기본 스탯
        [SerializeField] private CharacterStats growthPerLevel; // 레벨마다 더하는 스탯
        [SerializeField] private List<SkillData> skills = new List<SkillData>(); // 보유 스킬과 첫 번째 기본 대표 스킬
        [SerializeField] private PassiveData passive; // 캐릭터 고유 패시브

        public string Id => id; // 캐릭터 ID 읽기
        public Sprite Portrait => portrait; // 현재 편성에 표시할 캐릭터 초상화
        public string NameTextKey => "CHAR_" + id + "_NAME"; // 이름 Localization 키
        public CharacterArchetype Archetype => archetype; // 유형 읽기
        public bool StartsUnlocked => startsUnlocked; // 시작 보유 여부 읽기
        public CharacterStats BaseStats => baseStats; // 기본 스탯 사본
        public CharacterStats GrowthPerLevel => growthPerLevel; // 레벨당 성장치 사본
        public IReadOnlyList<SkillData> Skills => skills; // 소유 스킬 읽기 전용 목록
        public SkillData DefaultSkill => skills.Count > 0 ? skills[0] : null; // 첫 번째 대표 스킬
        public PassiveData Passive => passive; // 고유 패시브 정의 읽기
    } // 캐릭터 정의 끝
} // 데이터 영역 끝
