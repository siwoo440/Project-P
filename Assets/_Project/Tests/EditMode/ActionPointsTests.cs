using System;
using NUnit.Framework;
using ProjectP.Gameplay.Puzzle;

namespace ProjectP.Tests.EditMode
{
    /// <summary>행동력 규칙 자동 테스트. 기획서 5.4</summary>
    public class ActionPointsTests
    {
        [Test]
        public void StartTurn_UsesBaseOfSix()
        {
            var points = new ActionPoints(6);
            Assert.AreEqual(0, points.Current, "첫 턴 시작 전에는 0");

            points.StartTurn();
            Assert.AreEqual(6, points.Current);
        }

        [Test]
        public void NextTurnBonus_AppliesOnceThenClears()
        {
            var points = new ActionPoints(6);
            points.StartTurn();
            points.AddNextTurnBonus(2);

            Assert.AreEqual(6, points.Current, "보너스는 이번 턴에 적용되지 않는다");

            points.StartTurn();
            Assert.AreEqual(8, points.Current, "다음 턴에 적용");
            Assert.AreEqual(2, points.AppliedBonus, "이번 턴 보너스 몫을 알 수 있다");
            Assert.AreEqual(0, points.NextTurnBonus);

            points.StartTurn();
            Assert.AreEqual(6, points.Current, "그다음 턴에는 사라진다");
            Assert.AreEqual(0, points.AppliedBonus);
        }

        [Test]
        public void NextTurnBonus_Accumulates()
        {
            var points = new ActionPoints(6);
            points.AddNextTurnBonus(1);
            points.AddNextTurnBonus(2);
            points.StartTurn();
            Assert.AreEqual(9, points.Current);
        }

        [Test]
        public void NextTurnBonus_StopsAtMax()
        {
            var points = new ActionPoints(6, maxNextTurnBonus: 3);
            points.AddNextTurnBonus(2);
            points.AddNextTurnBonus(2);
            Assert.AreEqual(3, points.NextTurnBonus, "상한 +3을 넘지 않는다");

            points.StartTurn();
            Assert.AreEqual(9, points.Current);
        }

        [Test]
        public void UnusedPoints_DoNotCarryOver()
        {
            var points = new ActionPoints(6);
            points.StartTurn();
            // 이번 턴에 2개만 이었다고 해도 남은 4는 넘어가지 않는다.
            points.StartTurn();
            Assert.AreEqual(6, points.Current);
        }

        [Test] // 예약 및 피버 보너스를 더한 한 턴의 행동력 상한 검증
        public void StartTurn_CapsTotalIncludingFeverAndKeepsOnlyAppliedBonus() // 표시와 조작에 쓰는 실제 행동력 확인
        { // 최대 행동력 검사 시작
            var points = new ActionPoints(18, maxNextTurnBonus: 3); // 상한 가까이 설정한 기본 행동력
            points.AddNextTurnBonus(3); // 다음 턴에 넘길 일반 보너스
            points.StartTurn(3); // 피버 보너스를 적용한 새 턴
            Assert.AreEqual(20, points.Current); // 실제 보석 경로 상한
            Assert.AreEqual(2, points.AppliedBonus); // 칩 색상에 표시할 실제 증가분
            Assert.AreEqual(0, points.NextTurnBonus); // 넘긴 보너스의 한 번만 적용
            points.SetBase(25); // 개발 조정 등에서 들어올 상한 밖 기본값
            points.StartTurn(); // 새 기본값을 반영한 턴
            Assert.AreEqual(20, points.Base); // 기본 행동력의 동일한 상한
            Assert.AreEqual(20, points.Current); // 기본값만으로도 초과 보석 차단
        } // 최대 행동력 검사 끝

        [Test]
        public void SetBase_AppliesFromNextTurn()
        {
            var points = new ActionPoints(6);
            points.StartTurn();
            points.SetBase(8);

            Assert.AreEqual(6, points.Current, "이번 턴 도중에는 바뀌지 않는다");
            points.StartTurn();
            Assert.AreEqual(8, points.Current);
        }

        [Test]
        public void InvalidValues_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ActionPoints(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ActionPoints(6).SetBase(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ActionPoints(6).AddNextTurnBonus(-1));
        }
    }
}
