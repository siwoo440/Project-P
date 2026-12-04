using System.Collections.Generic; // 적 행동 순서 목록
using UnityEngine; // 적 정의 에셋과 초상

namespace ProjectP.Data // 적 데이터 영역
{ // 데이터 영역 시작
    public enum EnemyRank // 적의 전투 등급
    { // 등급 목록 시작
        Normal, // 일반 적
        Elite, // 정예 적
        Boss // 보스
    } // 등급 목록 끝

    public enum EnemyRole // 적의 전투 배치 역할
    { // 역할 목록 시작
        Attacker, // 물리 공격형
        Mage, // 마법 공격형
        BoardDisruptor, // 퍼즐 보드 방해형
        Defender, // 방어형
        Support, // 지원형
        Healer // 회복형
    } // 역할 목록 끝

    [CreateAssetMenu(fileName = "Enemy", menuName = "Project P/Enemy Data")] // 적 정의 에셋 생성 메뉴
    public sealed class EnemyData : ScriptableObject // 적 한 종류의 원본 정의
    { // 적 정의 시작
        [SerializeField] private string id; // 적 정의 식별자
        [SerializeField] private string previewName; // 개발 화면에 표시하는 임시 이름
        [SerializeField] private EnemyRank rank; // 적의 분류
        [SerializeField] private EnemyRole role; // 전투 역할
        [SerializeField] private CharacterStats baseStats; // 공용 형식의 5종 기본 능력치
        [SerializeField, Min(1)] private int baseActionCount = 2; // 행동 간격 기본값
        [SerializeField] private List<EnemySkillData> actionPattern = new List<EnemySkillData>(); // 반복하는 행동의 고정 순서
        [SerializeField] private Sprite portrait; // 적의 임시 초상

        public string Id => id; // 적 ID 읽기
        public string NameTextKey => "ENEMY_" + id + "_NAME"; // 추후 Localization에서 읽을 이름 키
        public string PreviewName => previewName; // 개발 화면 이름 읽기
        public EnemyRank Rank => rank; // 전투 등급 읽기
        public EnemyRole Role => role; // 역할 읽기
        public CharacterStats BaseStats => baseStats; // 5종 기본 능력치 사본
        public int BaseActionCount => baseActionCount; // 행동 간격 읽기
        public IReadOnlyList<EnemySkillData> ActionPattern => actionPattern; // 행동 순서 읽기 전용 목록
        public Sprite Portrait => portrait; // 적 초상 읽기
    } // 적 정의 끝
} // 데이터 영역 끝
