using System;
using System.Linq;
using NUnit.Framework;
using ProjectP.Data;
using ProjectP.Gameplay.Puzzle;

namespace ProjectP.Tests.EditMode
{
    /// <summary>같은 종류의 일반·강화 보석 연속 및 강화 보석 생성 규칙 검증.</summary>
    public class ChainBonusTests
    {
        private const float Step = 0.2f;

        private static PathGem[] Path(params GemType[] types) => types.Select(type => new PathGem(type)).ToArray();

        private static PathGem Special(GemType type) => new PathGem(type, isSpecial: true);

        [Test]
        public void Runs_SplitWhenTypeChanges()
        {
            var runs = ChainBonus.FindRuns(Path(GemType.Physical, GemType.Physical, GemType.Magic, GemType.Physical));

            CollectionAssert.AreEqual(
                new[] { (GemType.Physical, 0, 2), (GemType.Magic, 2, 1), (GemType.Physical, 3, 1) },
                runs.Select(run => (run.Type, run.Start, run.Length)).ToArray());
            Assert.AreEqual(1, runs[0].End);
        }

        [Test]
        public void Multipliers_StackFromSecondGem()
        {
            CollectionAssert.AreEqual(new[] { 1f, 1.2f, 1.4f },
                ChainBonus.Multipliers(Path(GemType.Heal, GemType.Heal, GemType.Heal), Step));
        }

        [Test]
        public void Multipliers_ResetAfterBreak()
        {
            CollectionAssert.AreEqual(new[] { 1f, 1.2f, 1f, 1f, 1.2f },
                ChainBonus.Multipliers(Path(GemType.Physical, GemType.Physical, GemType.Magic, GemType.Physical, GemType.Physical), Step));
        }

        [Test]
        public void Multipliers_HaveNoCap()
        {
            var multipliers = ChainBonus.Multipliers(Path(Enumerable.Repeat(GemType.Magic, 9).ToArray()), Step);
            Assert.AreEqual(2.6f, multipliers[8], 1e-5f, "9연속이면 260% — 길이는 행동력이 막는다");
        }

        [Test]
        public void SpecialGem_OfSameType_ContinuesRunAndGetsBonus() // 같은 종류 강화 보석의 연속 검증
        {
            var gems = new[] { new PathGem(GemType.Physical), Special(GemType.Physical), new PathGem(GemType.Physical) };

            Assert.AreEqual(3, ChainBonus.FindRuns(gems).Single().Length); // 한 구간에 세 보석 포함
            CollectionAssert.AreEqual(new[] { 1f, 1.2f, 1.4f }, ChainBonus.Multipliers(gems, Step)); // 두 번째와 세 번째 보석 배율
        }

        [Test]
        public void SpecialToCreate_NeedsFiveInARow()
        {
            Assert.IsNull(ChainBonus.SpecialToCreate(Path(Enumerable.Repeat(GemType.Chaos, 4).ToArray()), 5));
            Assert.AreEqual(GemType.Chaos, ChainBonus.SpecialToCreate(Path(Enumerable.Repeat(GemType.Chaos, 5).ToArray()), 5));
            Assert.IsNull(ChainBonus.SpecialToCreate(Path(GemType.Chaos, GemType.Chaos, GemType.Chaos, GemType.Magic, GemType.Chaos, GemType.Chaos), 5),
                "합쳐서 5개여도 끊기면 안 된다");
        }

        [Test]
        public void SpecialToCreate_OnlyOnePerConnection_LastQualifyingRun()
        {
            var gems = Path(Enumerable.Repeat(GemType.Physical, 5).Concat(Enumerable.Repeat(GemType.Magic, 5)).ToArray());
            Assert.AreEqual(GemType.Magic, ChainBonus.SpecialToCreate(gems, 5));
        }

        [Test] // 보상 우선순위와 같은 속성 일곱 개 검증
        public void SpecialToCreate_SevenConsecutiveGemsProduceOneRainbow() // 강화와 무지개의 생성 경계
        { // 무지개 생성 규칙 검사 시작
            var six = Enumerable.Repeat(GemType.Heal, 6); // 기존 강화 보석만 생기는 구간
            var seven = six.Append(GemType.Heal); // 무지개 보석을 생성할 구간
            Assert.AreEqual(GemType.Heal, ChainBonus.SpecialToCreate(Path(six.ToArray()), 5)); // 여섯 개까지 기존 강화 유지
            Assert.AreEqual(GemType.Rainbow, ChainBonus.SpecialToCreate(Path(seven.ToArray()), 5)); // 일곱 개부터 무지개 생성
            Assert.AreEqual(GemType.Heal, ChainBonus.SpecialToCreate(Path(six.Append(GemType.Magic).Append(GemType.Heal).ToArray()), 5)); // 다른 속성이 끊은 구간의 합산 방지
            Assert.AreEqual(GemType.Rainbow, ChainBonus.SpecialToCreate(Path(seven.Concat(Enumerable.Repeat(GemType.Magic, 5)).ToArray()), 5)); // 이후 강화 구간이 무지개를 덮지 않는 순서
            Assert.IsNull(ChainBonus.SpecialToCreate(Path(Enumerable.Repeat(GemType.Rainbow, 7).ToArray()), 5)); // 무지개 속성으로 새 보석을 만들 수 없는 조건
        } // 무지개 생성 규칙 검사 끝

        [Test]
        public void InvalidInput_IsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => ChainBonus.FindRuns(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => ChainBonus.Multipliers(Path(GemType.Physical), -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainSettings(comboLength: 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ChainSettings(bonusPerGem: -1f));
        }
    }
}
