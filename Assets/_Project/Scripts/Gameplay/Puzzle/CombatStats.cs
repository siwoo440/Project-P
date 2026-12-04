namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// 보석 효과 계산에 쓰는 스탯. 기획서 6.1 — 전투 판정은 메인 캐릭터 스탯 기준이다.
    /// 캐릭터 데이터(11일차) 전까지는 퍼즐 테스트가 임시값을 넣는다.
    /// </summary>
    public readonly struct CombatStats
    {
        public CombatStats(int physicalAttack, int magicAttack, int maxHealth) // 피해와 최대 체력 기준 정의
        {
            PhysicalAttack = physicalAttack;
            MagicAttack = magicAttack;
            MaxHealth = maxHealth; // 기본 회복에 사용할 최대 체력
        }

        public int PhysicalAttack { get; }
        public int MagicAttack { get; }
        public int MaxHealth { get; } // 메인 캐릭터 최대 체력

        public override string ToString() => $"물리 {PhysicalAttack} · 마법 {MagicAttack} · 최대 HP {MaxHealth}"; // 테스트 스탯 표시
    }
}
