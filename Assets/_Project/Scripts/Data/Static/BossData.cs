using System.Collections.Generic; // 페이즈마다 순서가 있는 보스 행동
using UnityEngine; // 인스펙터에서 편집하는 보스 기믹

namespace ProjectP.Data // 챕터 보스의 기믹 데이터 영역
{ // 보스 데이터 영역 시작
    [CreateAssetMenu(fileName = "Boss", menuName = "Project P/Boss Data")] // 보스 전투 규칙 원본 생성
    public sealed class BossData : ScriptableObject // 기존 적 능력치에 추가하는 두 페이즈의 기믹
    { // 보스 규칙 에셋 시작
        [SerializeField, Range(1, 99)] private int secondPhaseHpPercent = 50; // 두 번째 패턴의 체력 경계
        [SerializeField] private List<EnemySkillData> firstPhase = new List<EnemySkillData>(); // 첫 공격과 기본 보드 방해 순서
        [SerializeField] private List<EnemySkillData> secondPhase = new List<EnemySkillData>(); // 강화 방해와 특수 공격 순서

        public int SecondPhaseHpPercent => secondPhaseHpPercent; // 해당 비율 미만일 때 패턴 전환
        public IReadOnlyList<EnemySkillData> FirstPhase => firstPhase; // 기본 변환 규칙과 피해 패턴
        public IReadOnlyList<EnemySkillData> SecondPhase => secondPhase; // 강화 변환 규칙과 피해 패턴
    } // 보스 규칙 에셋 끝
} // 보스 데이터 영역 끝
