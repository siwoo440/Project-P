using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectP.Data;
using ProjectP.Gameplay.Puzzle;

namespace ProjectP.Tests.EditMode
{
    /// <summary>
    /// 연결의 순서, 소수점 피해와 회복, 강화, 정수 보너스, 피버 배율을 검증한다.
    /// 계산을 비교하기 위한 고정 계수와 기획서 4.1의 실제 계수를 각각 사용한다.
    /// </summary>
    public class GemEffectResolverTests
    {
        private static readonly CombatStats Stats = new CombatStats(physicalAttack: 10, magicAttack: 12, maxHealth: 8); // 계수 비교용 고정 스탯

        private static GemEffectSettings Settings(float physical = 1f, float magic = 1f, float heal = 1f, int maxNextTurn = 3) =>
            new GemEffectSettings(
                new Dictionary<GemType, float> { { GemType.Physical, physical }, { GemType.Magic, magic }, { GemType.Heal, heal } },
                delayPerGem: 1, maxDelay: 2, actionPointsPerGem: 1, maxNextTurnActionPoints: maxNextTurn);

        private static EffectSummary Resolve(params GemType[] gems) => GemEffectResolver.Resolve(gems, Stats, Settings());

        private static EffectSummary Resolve(params PathGem[] gems) => GemEffectResolver.Resolve(gems, Stats, Settings());

        private static PathGem Special(GemType type) => new PathGem(type, isSpecial: true);

        private static decimal[] Amounts(EffectSummary summary) => summary.Events.Select(effect => effect.Amount).ToArray(); // 소수점 결과 목록

        // ---------------------------------------------------------------- 기본 효과 (8일차)

        [Test]
        public void EachGem_UsesMatchingStatTimesCoefficient()
        {
            var summary = GemEffectResolver.Resolve(new[] { GemType.Physical, GemType.Magic, GemType.Heal }, Stats,
                Settings(physical: 1f, magic: 1.5f, heal: 2f));

            Assert.AreEqual(10, summary.PhysicalDamage, "물리 10 × 1.0");
            Assert.AreEqual(18, summary.MagicDamage, "마법 12 × 1.5");
            Assert.AreEqual(16, summary.Heal, "회복력 8 × 2.0");
            Assert.AreEqual(28, summary.TotalDamage);
        }

        [Test]
        public void Events_FollowConnectionOrder()
        {
            var summary = Resolve(GemType.Heal, GemType.Physical, GemType.Chaos, GemType.Physical, GemType.Balance);

            CollectionAssert.AreEqual(
                new[] { GemEffectKind.Heal, GemEffectKind.PhysicalDamage, GemEffectKind.Delay, GemEffectKind.PhysicalDamage, GemEffectKind.NextTurnActionPoints },
                summary.Events.Select(effect => effect.Kind).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, summary.Events.Select(effect => effect.Index).ToArray());
        }

        [Test]
        public void MixedPath_TotalsPerKind()
        {
            var summary = Resolve(GemType.Physical, GemType.Physical, GemType.Magic, GemType.Heal, GemType.Chaos, GemType.Balance);

            Assert.AreEqual(22, summary.PhysicalDamage, "10 + 10×1.2 (2연속)");
            Assert.AreEqual(12, summary.MagicDamage);
            Assert.AreEqual(8, summary.Heal);
            Assert.AreEqual(0, summary.Delay); // 혼돈 한 개로는 지연 없음
            Assert.AreEqual(1, summary.NextTurnActionPoints);
        }

        [Test]
        public void Chaos_RequestsDelayOnEverySecondNormalGem() // 혼합 연결에서도 혼돈 두 개마다 지연 요청
        {
            var summary = Resolve(GemType.Chaos, GemType.Balance, GemType.Chaos, GemType.Chaos); // 혼합 경로의 일반 혼돈 세 개

            Assert.AreEqual(1, summary.Delay); // 일반 혼돈 한 쌍의 지연 요청
            CollectionAssert.AreEqual(new[] { 0m, 1m, 1m, 0m }, Amounts(summary)); // 효과의 연결 순서 확인
        }

        [Test]
        public void Balance_StopsAtMaxNextTurnBonus()
        {
            var summary = Resolve(GemType.Balance, GemType.Balance, GemType.Balance, GemType.Balance, GemType.Balance, GemType.Balance);
            Assert.AreEqual(3, summary.NextTurnActionPoints, "균형 6개(4연속 +1 포함)라도 최대 +3");
        }

        [Test]
        public void DamageAndHealing_KeepFractionsAndZero() // 스탯 계산값 보존 검증
        {
            Assert.AreEqual(12.5m, GemEffectResolver.Scaled(10, 1f, 1.25f)); // 소수점 피해 보존
            Assert.AreEqual(0.1m, GemEffectResolver.Scaled(1, 0.1f, 1f)); // 1 미만 효과 보존
            Assert.AreEqual(0m, GemEffectResolver.Scaled(0, 1f, 1f)); // 스탯 0의 효과 없음
        }

        [Test]
        public void ExternalMultiplier_IsAppliedPerGem_AndStacksWithChain()
        {
            // 10일차 피버 자리. 끊긴 경로는 외부 배율만, 이어진 경로는 연속 배율 × 외부 배율.
            var extra = new[] { 1f, 1.5f, 2f };
            var mixed = GemEffectResolver.Resolve(new[] { GemType.Physical, GemType.Magic, GemType.Physical }, Stats, Settings(), i => extra[i]);
            CollectionAssert.AreEqual(new[] { 10, 18, 20 }, Amounts(mixed));

            var chained = GemEffectResolver.Resolve(new[] { GemType.Physical, GemType.Physical }, Stats, Settings(), _ => 1.5f);
            CollectionAssert.AreEqual(new[] { 15, 18 }, Amounts(chained), "10×1.5 / 10×1.2×1.5");
            Assert.AreEqual(1.8f, chained.Events[1].Multiplier, 1e-4f, "적용 배율 = 연속 1.2 × 외부 1.5");
        }

        [Test]
        public void UndefinedGem_HasNoEffect()
        {
            var summary = Resolve(GemType.Special, GemType.Physical);
            Assert.AreEqual(GemEffectKind.None, summary.Events[0].Kind);
            Assert.AreEqual(10, summary.TotalDamage);
        }

        [Test]
        public void InvalidInput_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => GemEffectResolver.Resolve(Array.Empty<GemType>(), Stats, Settings()));
            Assert.Throws<ArgumentNullException>(() => GemEffectResolver.Resolve((IReadOnlyList<GemType>)null, Stats, Settings()));
            Assert.Throws<ArgumentNullException>(() => GemEffectResolver.Resolve((IReadOnlyList<PathGem>)null, Stats, Settings()));
            Assert.Throws<ArgumentNullException>(() => GemEffectResolver.Resolve(new[] { GemType.Physical }, Stats, null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                GemEffectResolver.Resolve(new[] { GemType.Physical }, Stats, Settings(), _ => -1f));
        }

        // ---------------------------------------------------------------- 동일 종류 연속 (9일차)

        [Test]
        public void SameTypeChain_AddsTwentyPercentPerGem()
        {
            var summary = Resolve(GemType.Physical, GemType.Physical, GemType.Physical);

            CollectionAssert.AreEqual(new[] { 10, 12, 14 }, Amounts(summary), "기획서 5.5 — 100% / 120% / 140%");
            CollectionAssert.AreEqual(new[] { 1f, 1.2f, 1.4f }, summary.ChainMultipliers.ToArray());
            Assert.AreEqual(0, summary.ComboCount, "3연속은 연속 강화 없음");
        }

        [Test]
        public void FourChain_Physical_AddsStrongAttack()
        {
            var summary = Resolve(GemType.Physical, GemType.Physical, GemType.Physical, GemType.Physical);

            // 10 + 12 + 14 + 16 = 52 → 강공격 52 × 0.5 = 26
            Assert.AreEqual(5, summary.Events.Count);
            var combo = summary.Events[4];
            Assert.AreEqual(EffectSource.Combo, combo.Source);
            Assert.AreEqual(GemEffectKind.PhysicalDamage, combo.Kind);
            Assert.AreEqual(3, combo.Index, "구간 마지막 보석 바로 뒤에 처리");
            Assert.AreEqual(26, combo.Amount);
            Assert.AreEqual(78, summary.PhysicalDamage);
            Assert.AreEqual(1, summary.ComboCount);
            Assert.IsNull(summary.CreatedSpecial, "4연속은 특수 보석을 만들지 않는다");
        }

        [Test]
        public void FourChain_Heal_AddsBonusHeal()
        {
            var summary = Resolve(GemType.Heal, GemType.Heal, GemType.Heal, GemType.Heal);

            CollectionAssert.AreEqual(new[] { 8m, 9.6m, 11.2m, 12.8m, 20.8m }, Amounts(summary)); // 회복과 콤보의 소수점 보존
            Assert.AreEqual(62.4m, summary.Heal); // 소수점 전체 회복량
        }

        [Test]
        public void FourChain_Chaos_RequestsBonusWithinSharedTargetBudget() // 연속 강화와 일반 혼돈의 같은 적 상한
        {
            var summary = Resolve(GemType.Chaos, GemType.Chaos, GemType.Chaos, GemType.Chaos);

            CollectionAssert.AreEqual(new[] { 0m, 1m, 0m, 1m, 1m }, Amounts(summary)); // 일반 두 쌍과 연속 강화 지연 요청
            var budget = new GemDelayBudget(2); // 적마다 턴당 최대 지연 2
            Assert.AreEqual(2, summary.Events.Sum(e => budget.Apply(0, (int)e.Amount))); // 같은 적의 일반·콤보 지연 총량
            Assert.AreEqual(1, budget.Apply(1, 1)); // 다른 적에게 적용 가능한 강화 지연
            Assert.AreEqual(0, budget.Apply(0, 1)); // 강화 혼돈 전체 지연도 기존 대상에게는 상한 적용
        }

        [Test]
        public void FourChain_Balance_AddsOne_WithinNextTurnCap()
        {
            var roomy = GemEffectResolver.Resolve(Enumerable.Repeat(GemType.Balance, 4).ToArray(), Stats, Settings(maxNextTurn: 10));
            Assert.AreEqual(5, roomy.NextTurnActionPoints, "균형 4개 + 4연속 +1");

            var capped = Resolve(GemType.Balance, GemType.Balance, GemType.Balance, GemType.Balance);
            Assert.AreEqual(3, capped.NextTurnActionPoints, "다음 턴 보너스 상한 +3");
        }

        [Test]
        public void FiveChain_CreatesSpecialOfThatType()
        {
            var summary = Resolve(Enumerable.Repeat(GemType.Magic, 5).ToArray());

            Assert.AreEqual(GemType.Magic, summary.CreatedSpecial);
            Assert.AreEqual(1, summary.ComboCount, "5연속도 연속 강화는 한 번");
            Assert.AreEqual(126m, summary.MagicDamage); // 소수점 피해의 합과 강공격
        }

        [Test]
        public void BrokenChain_DoesNotTriggerCombo()
        {
            var summary = Resolve(GemType.Physical, GemType.Physical, GemType.Magic, GemType.Physical, GemType.Physical);

            Assert.AreEqual(0, summary.ComboCount);
            CollectionAssert.AreEqual(new[] { 10, 12, 12, 10, 12 }, Amounts(summary), "끊기면 다시 100%부터");
        }

        // ---------------------------------------------------------------- 특수 보석 (9일차)

        [Test]
        public void SpecialGems_HaveTheirOwnEffects()
        {
            var summary = Resolve(Special(GemType.Physical), Special(GemType.Magic), Special(GemType.Heal), Special(GemType.Chaos), Special(GemType.Balance));
            var events = summary.Events;

            Assert.IsTrue(events.All(effect => effect.Source == EffectSource.Special));
            Assert.AreEqual((GemEffectKind.PhysicalDamage, 30m, EffectTarget.Single), (events[0].Kind, events[0].Amount, events[0].Target)); // 강화 물리 단일 공격
            Assert.AreEqual((GemEffectKind.MagicDamage, 18m, EffectTarget.AllEnemies), (events[1].Kind, events[1].Amount, events[1].Target)); // 강화 마법 전체 공격
            Assert.AreEqual((GemEffectKind.Heal, 24m), (events[2].Kind, events[2].Amount)); // 설정된 기본 회복량의 세 배
            Assert.AreEqual((GemEffectKind.Delay, 1m, EffectTarget.AllEnemies), (events[3].Kind, events[3].Amount, events[3].Target)); // 강화 혼돈 전체 지연
            Assert.AreEqual((GemEffectKind.NextTurnActionPoints, 2m), (events[4].Kind, events[4].Amount)); // 강화 균형 다음 턴 보너스
        }

        [Test]
        public void SpecialGem_ContinuesSameTypeChainAndUsesItsMultiplier() // 강화 보석의 연속 처리 검증
        {
            var summary = Resolve(GemType.Physical, Special(GemType.Physical), GemType.Physical);

            CollectionAssert.AreEqual(new[] { 10m, 36m, 14m }, Amounts(summary)); // 두 번째 강화 물리의 연속 배율과 세 번째 일반 배율
            CollectionAssert.AreEqual(new[] { 1f, 1.2f, 1.4f }, summary.ChainMultipliers.ToArray()); // 경로의 실제 연속 배율
        }

        [Test]
        public void SpecialGem_GetsExternalMultiplier()
        {
            var summary = GemEffectResolver.Resolve(new[] { Special(GemType.Physical) }, Stats, Settings(), _ => 1.5f);
            Assert.AreEqual(45, summary.PhysicalDamage, "10 × 3 × 1.5 (피버 자리)");
        }

        [Test]
        public void Fever_ScalesOnlyDamageAndRecoveryIncludingSpecials() // 피버 영향 종류 검증
        { // 피버 배율 테스트 시작
            var path = new[] { new PathGem(GemType.Physical), Special(GemType.Magic), Special(GemType.Heal), Special(GemType.Chaos), Special(GemType.Balance) }; // 다섯 종류의 혼합 경로
            var fever = GemEffectResolver.Resolve(path, new CombatStats(80, 100, 100), Settings(0.25f, 0.25f, 0.05f), _ => 1.5f); // 10일차 기획 수치와 피버 배율
            CollectionAssert.AreEqual(new[] { 30m, 225m, 22.5m, 1m, 2m }, Amounts(fever)); // 피해·회복만 1.5배, 지연과 행동력 유지
            Assert.AreEqual(1f, fever.Events[3].Multiplier); // 강화 혼돈의 정수 효과 배율
            Assert.AreEqual(1f, fever.Events[4].Multiplier); // 강화 균형의 정수 효과 배율
        } // 피버 배율 테스트 끝

        [Test] // 정수 효과 상한 테스트
        public void SpecialChaos_RequestsAllEnemies_SpecialBalanceRespectsNextTurnCap() // 강화 혼돈과 균형 결과표 확인
        {
            var chaos = Resolve(GemType.Chaos, GemType.Chaos, Special(GemType.Chaos));
            Assert.AreEqual(2, chaos.Delay); // 일반 혼돈 두 개의 단일 지연과 강화 혼돈의 전체 지연

            var balance = Resolve(GemType.Balance, GemType.Balance, Special(GemType.Balance));
            Assert.AreEqual(3, balance.NextTurnActionPoints, "1 + 1 + (2 중 상한까지 1)");
        }
    }
}
