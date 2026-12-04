using System;
using System.Collections.Generic;
using System.Linq;
using ProjectP.Data;

namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// 보석 효과 계산. 기획서 5.2 / 5.5 / 5.6 — 순수 C#.
    ///
    /// - 경로의 보석을 연결 순서대로 하나씩 계산해 결과표(EffectSummary)로 돌려준다. 대상에 적용하지 않는다.
    /// - 피해·회복 = 메인 스탯 × 보석 계수 × 연속 배율 × 피버 배율. 체력을 확정하기 전에는 소수점을 유지한다.
    /// - 일반 혼돈은 경로에 두 개가 쌓이는 순서에 지연을 요청한다. 대상별 상한은 실제 적용 단계에서 계산한다.
    /// - 균형: 1개당 ActionPointsPerGem, 다음 턴 보너스는 최대 MaxNextTurnActionPoints. 상한을 넘은 몫은 0.
    /// - 4연속 이상 구간이 끝나는 자리에 연속 강화 효과를 한 건 더 넣는다:
    ///   물리·마법 = 강공격(구간 피해 합 × 비율), 회복 = 추가 회복(구간 회복 합 × 비율),
    ///   혼돈 = 지연 강화, 균형 = 다음 턴 행동력 +ComboActionPoints(보너스 상한 적용).
    /// - 강화 혼돈의 전체 지연에도 대상별 누적 상한을 적용한다. 강화 균형은 일반 균형과 다음 턴 상한을 공유한다.
    /// - 5연속 이상 구간이 있으면 결과표에 만들 특수 보석 종류를 적는다. 실제 생성은 PuzzleManager가 한다.
    /// </summary>
    public static class GemEffectResolver
    {
        public static EffectSummary Resolve(IReadOnlyList<GemType> gems, CombatStats stats, GemEffectSettings settings,
            Func<int, float> multiplier = null)
        {
            if (gems == null) throw new ArgumentNullException(nameof(gems));
            return Resolve(gems.Select(gem => new PathGem(gem)).ToList(), stats, settings, multiplier);
        }

        public static EffectSummary Resolve(IReadOnlyList<PathGem> gems, CombatStats stats, GemEffectSettings settings,
            Func<int, float> multiplier = null)
        {
            if (gems == null) throw new ArgumentNullException(nameof(gems));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (gems.Count == 0) throw new ArgumentException("효과를 계산할 보석이 없습니다.", nameof(gems));

            var chain = settings.Chain;
            var chainMultipliers = ChainBonus.Multipliers(gems, chain.BonusPerGem);
            var combos = new Dictionary<int, ChainRun>();
            foreach (var run in ChainBonus.FindRuns(gems))
            {
                if (run.Length >= chain.ComboLength) combos[run.End] = run;
            }

            var events = new List<GemEffectEvent>(gems.Count + combos.Count);
            var normalChaosCount = 0; // 경로 중 일반 혼돈 보석 수
            var actionPoints = 0;

            int AddActionPoints(int amount)
            {
                var added = Math.Max(0, Math.Min(amount, settings.MaxNextTurnActionPoints - actionPoints));
                actionPoints += added;
                return added;
            }

            for (var i = 0; i < gems.Count; i++)
            {
                var gem = gems[i];
                var extra = multiplier?.Invoke(i) ?? 1f;
                if (extra < 0f) throw new ArgumentOutOfRangeException(nameof(multiplier), extra, "배율은 0 이상이어야 합니다.");

                if (gem.IsSpecial)
                {
                    events.Add(SpecialEffect(i, gem.Type, stats, settings, chainMultipliers[i], extra, AddActionPoints)); // 강화 보석에 연속과 피버 배율 전달
                }
                else
                {
                    var scale = chainMultipliers[i] * extra;
                    switch (gem.Type)
                    {
                        case GemType.Physical:
                            events.Add(new GemEffectEvent(i, gem.Type, GemEffectKind.PhysicalDamage, Scaled(stats.PhysicalAttack, settings.Coefficient(gem.Type), chainMultipliers[i], extra), scale)); // 물리 피해 소수점 계산
                            break;

                        case GemType.Magic:
                            events.Add(new GemEffectEvent(i, gem.Type, GemEffectKind.MagicDamage, Scaled(stats.MagicAttack, settings.Coefficient(gem.Type), chainMultipliers[i], extra), scale)); // 마법 피해 소수점 계산
                            break;

                        case GemType.Heal:
                            events.Add(new GemEffectEvent(i, gem.Type, GemEffectKind.Heal, Scaled(stats.MaxHealth, settings.Coefficient(gem.Type), chainMultipliers[i], extra), scale)); // 최대 체력 기준 회복
                            break;

                        case GemType.Chaos:
                            normalChaosCount++; // 일반 혼돈 보석 누적
                            var delay = normalChaosCount % 2 == 0 ? settings.DelayPerGem : 0; // 두 개마다 정수 지연 요청
                            events.Add(new GemEffectEvent(i, gem.Type, GemEffectKind.Delay, delay, 1f)); // 피버 배율을 제외한 혼돈 효과
                            break;

                        case GemType.Balance:
                            events.Add(new GemEffectEvent(i, gem.Type, GemEffectKind.NextTurnActionPoints, AddActionPoints(settings.ActionPointsPerGem), 1f)); // 피버 배율을 제외한 균형 효과
                            break;

                        default:
                            events.Add(new GemEffectEvent(i, gem.Type, GemEffectKind.None, 0, scale));
                            break;
                    }
                }

                if (combos.TryGetValue(i, out var combo)) events.Add(ComboEffect(combo, events, chain, AddActionPoints));
            }

            return new EffectSummary(events, chainMultipliers, ChainBonus.SpecialToCreate(gems, chain.SpecialLength));
        }

        public static decimal Scaled(int stat, float coefficient, float multiplier, float extra = 1f) => // 체력 적용 전 소수점 효과 계산
            stat * (decimal)coefficient * (decimal)multiplier * (decimal)extra; // 계수와 각 배율을 소수점 상태로 적용

        /// <summary>연속 강화 한 건. 해당 구간에서 산출한 피해·회복에 임시 콤보 비율을 적용한다.</summary>
        private static GemEffectEvent ComboEffect(ChainRun run, List<GemEffectEvent> events, ChainSettings chain, Func<int, int> addActionPoints)
        {
            var runTotal = events
                .Where(effect => effect.Source != EffectSource.Combo && effect.Index >= run.Start && effect.Index <= run.End) // 구간 안 일반·강화 보석의 효과 합산
                .Sum(effect => effect.Amount);

            switch (run.Type)
            {
                case GemType.Physical:
                    return new GemEffectEvent(run.End, run.Type, GemEffectKind.PhysicalDamage, runTotal * (decimal)chain.ComboDamageRatio, chain.ComboDamageRatio, EffectSource.Combo); // 강공격의 소수점 피해

                case GemType.Magic:
                    return new GemEffectEvent(run.End, run.Type, GemEffectKind.MagicDamage, runTotal * (decimal)chain.ComboDamageRatio, chain.ComboDamageRatio, EffectSource.Combo); // 강한 마법의 소수점 피해

                case GemType.Heal:
                    return new GemEffectEvent(run.End, run.Type, GemEffectKind.Heal, runTotal * (decimal)chain.ComboHealRatio, chain.ComboHealRatio, EffectSource.Combo); // 추가 회복의 소수점 효과

                case GemType.Chaos:
                    return new GemEffectEvent(run.End, run.Type, GemEffectKind.Delay, chain.ComboDelay, 1f, EffectSource.Combo);

                case GemType.Balance:
                    return new GemEffectEvent(run.End, run.Type, GemEffectKind.NextTurnActionPoints, addActionPoints(chain.ComboActionPoints), 1f, EffectSource.Combo);

                default:
                    return new GemEffectEvent(run.End, run.Type, GemEffectKind.None, 0, 1f, EffectSource.Combo);
            }
        }

        private static GemEffectEvent SpecialEffect(int index, GemType type, CombatStats stats, GemEffectSettings settings, float chainMultiplier, float extra, Func<int, int> addActionPoints) // 강화 보석 효과 계산
        {
            var power = settings.Chain.SpecialPower(type); // 강화 보석의 임시 고유 계수
            var scale = chainMultiplier * extra; // 연속과 피버를 포함하는 표시 배율
            switch (type)
            {
                case GemType.Physical:
                    return new GemEffectEvent(index, type, GemEffectKind.PhysicalDamage, Scaled(stats.PhysicalAttack, power, chainMultiplier, extra), scale, EffectSource.Special); // 강화 물리 단일 피해

                case GemType.Magic:
                    return new GemEffectEvent(index, type, GemEffectKind.MagicDamage, Scaled(stats.MagicAttack, power, chainMultiplier, extra), scale, EffectSource.Special, EffectTarget.AllEnemies); // 강화 마법 전체 피해

                case GemType.Heal:
                    var heal = Scaled(stats.MaxHealth, settings.Coefficient(type), chainMultiplier, extra) * (decimal)power; // 일반 회복량을 기준으로 강화 회복 계산
                    return new GemEffectEvent(index, type, GemEffectKind.Heal, heal, scale, EffectSource.Special); // 강화 회복 효과

                case GemType.Chaos:
                    return new GemEffectEvent(index, type, GemEffectKind.Delay, Round(power), 1f, EffectSource.Special, EffectTarget.AllEnemies);

                case GemType.Balance:
                    return new GemEffectEvent(index, type, GemEffectKind.NextTurnActionPoints, addActionPoints(Round(power)), 1f, EffectSource.Special);

                default:
                    return new GemEffectEvent(index, type, GemEffectKind.None, 0, 1f, EffectSource.Special);
            }
        }

        private static int Round(float value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
