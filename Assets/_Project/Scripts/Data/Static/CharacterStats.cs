using System; // 능력치 직렬화와 레벨 범위 예외
using UnityEngine; // 인스펙터 필드 직렬화

namespace ProjectP.Data // 캐릭터 데이터 영역
{ // 데이터 영역 시작
    [Serializable] // Unity 에셋에 직접 저장하는 수치 묶음
    public struct CharacterStats // 5종 능력치와 성장치
    { // 능력치 구조 시작
        public const int MaxLevel = 30; // 기획서의 캐릭터 레벨 상한

        [SerializeField, Min(0)] private int maxHp; // 최대 체력
        [SerializeField, Min(0)] private int physicalAttack; // 물리 공격력
        [SerializeField, Min(0)] private int magicAttack; // 마법 공격력
        [SerializeField, Min(0)] private int defense; // 방어력
        [SerializeField, Min(0)] private int resistance; // 저항력

        public CharacterStats(int maxHp, int physicalAttack, int magicAttack, int defense, int resistance) // 5종 능력치 값 복사
        { // 값 복사 시작
            this.maxHp = maxHp; // 체력 저장
            this.physicalAttack = physicalAttack; // 물리 공격력 저장
            this.magicAttack = magicAttack; // 마법 공격력 저장
            this.defense = defense; // 방어력 저장
            this.resistance = resistance; // 저항력 저장
        } // 값 복사 끝

        public int MaxHp => maxHp; // 최대 체력 읽기
        public int PhysicalAttack => physicalAttack; // 물리 공격력 읽기
        public int MagicAttack => magicAttack; // 마법 공격력 읽기
        public int Defense => defense; // 방어력 읽기
        public int Resistance => resistance; // 저항력 읽기

        public CharacterStats AtLevel(CharacterStats growth, int level) // 기본 능력치와 레벨당 성장치 합산
        { // 성장 계산 시작
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level)); // 허용 레벨 범위 확인
            var steps = level - 1; // 시작 레벨을 뺀 성장 횟수
            return new CharacterStats( // 5종 최종 능력치 사본
                checked(maxHp + growth.MaxHp * steps), // 최대 체력 성장 반영
                checked(physicalAttack + growth.PhysicalAttack * steps), // 물리 공격 성장 반영
                checked(magicAttack + growth.MagicAttack * steps), // 마법 공격 성장 반영
                checked(defense + growth.Defense * steps), // 방어력 성장 반영
                checked(resistance + growth.Resistance * steps)); // 저항력 성장 반영
        } // 성장 계산 끝
    } // 능력치 구조 끝
} // 데이터 영역 끝
