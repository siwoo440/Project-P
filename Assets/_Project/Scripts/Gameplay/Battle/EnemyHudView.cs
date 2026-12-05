using System; // 체력과 생존 표시 계산
using ProjectP.Data; // 적 기본 정보와 행동 정의
using TMPro; // 적 카드의 체력과 예고 글자
using UnityEngine; // UI 좌표와 색
using UnityEngine.UI; // 적 초상과 행동 아이콘

namespace ProjectP.Gameplay.Battle // 적 전투 HUD 영역
{ // HUD 영역 시작
    public sealed class EnemyHudView : MonoBehaviour // 적 한 명의 상태 읽기 전용 화면
    { // 적 카드 시작
        [SerializeField] private Image portrait; // 적의 초상
        [SerializeField] private TMP_Text nameLabel; // 적 이름과 식별자
        [SerializeField] private TMP_Text hpLabel; // 현재·최대 체력
        [SerializeField] private RectTransform hpFill; // 체력 게이지 채움
        [SerializeField] private TMP_Text countLabel; // 남은 행동 카운트
        [SerializeField] private RectTransform actionFill; // 행동 게이지 채움
        [SerializeField] private Image actionIcon; // 다음 행동 아이콘
        [SerializeField] private TMP_Text actionLabel; // 다음 행동 이름
        [SerializeField] private TMP_Text targetLabel; // 다음 행동의 적용 대상
        [SerializeField] private TMP_Text detailLabel; // 예상 피해 또는 상태와 방해 효과
        [SerializeField] private Image border; // 현재 공격 대상을 표시하는 테두리
        [SerializeField] private Color countdownColor = new Color32(168, 175, 199, 255); // 일반 카운트 글자 색
        [SerializeField] private Color readyColor = new Color32(242, 193, 78, 255); // 행동 가능 강조 색
        [SerializeField] private Color normalBorderColor = new Color32(66, 76, 115, 255); // 대상이 아닌 적의 외곽선

        public void Show(EnemyData enemy, decimal currentHp, EnemyActionState state, CharacterStats targetStats) // 현재 적 상태를 화면에 반영
        { // 적 카드 표시 시작
            var stats = enemy.BaseStats; // 적의 5종 기본 스탯
            var action = enemy.PatternForPhase(state.Phase)[state.PatternIndex]; // 실제로 실행할 페이즈와 패턴의 행동
            portrait.sprite = enemy.Portrait; // 정의된 적 초상 적용
            portrait.enabled = portrait.sprite != null; // 없는 초상의 빈 영역 숨김
            nameLabel.text = enemy.Rank == EnemyRank.Boss ? $"{enemy.PreviewName} · 페이즈 {state.Phase}" : $"{enemy.PreviewName} · {enemy.Id}"; // 보스 페이즈 또는 일반 적 식별 표시
            var visibleHp = currentHp > 0m ? Math.Max(1m, Math.Floor(currentHp)) : 0m; // 생존한 적은 화면에 최소 체력 1 표시
            hpLabel.text = $"HP {visibleHp} / {stats.MaxHp}"; // 화면의 현재 체력과 최대 체력
            hpFill.anchorMax = new Vector2(Mathf.Clamp01((float)currentHp / stats.MaxHp), 1f); // 최대 체력 대비 현재 체력 비율
            if (currentHp <= 0m) // 처치한 적의 예고 제거
            { // 처치 표시 시작
                countLabel.text = "처치됨"; // 더 이상 행동하지 않는 적
                countLabel.color = countdownColor; // 행동 가능 강조 해제
                actionFill.anchorMax = new Vector2(0f, 1f); // 행동 게이지 비움
                actionIcon.enabled = false; // 다음 행동 아이콘 숨김
                actionLabel.text = ""; // 다음 행동 표시 제거
                targetLabel.text = ""; // 목표 표시 제거
                detailLabel.text = ""; // 피해 예고 제거
                return; // 생존 적 예고 처리 종료
            } // 처치 표시 끝
            countLabel.text = state.IsReady ? "행동 가능 · 0턴" : $"행동까지 {state.RemainingTurns}턴"; // 준비 여부와 남은 카운트
            countLabel.color = state.IsReady ? readyColor : countdownColor; // 준비가 끝난 적 강조
            actionFill.anchorMax = new Vector2(state.GaugeProgress, 1f); // 행동까지 채운 게이지 비율
            actionIcon.sprite = action.Icon; // 행동 정의의 예고 아이콘
            actionIcon.enabled = actionIcon.sprite != null; // 아이콘 미연결 시 텍스트만 표시
            actionLabel.text = action.PreviewName; // 다음 행동 이름
            targetLabel.text = action.Target == EnemyActionTarget.PuzzleBoard ? "대상 · 퍼즐 보드" : "대상 · 메인 캐릭터"; // 적 행동의 적용 대상
            detailLabel.text = DescribeAction(action, stats, targetStats); // 이 행동의 예상 수치 표시
        } // 적 카드 표시 끝

        public void ShowSelection(bool selected) => border.color = selected ? readyColor : normalBorderColor; // 현재 공격 대상의 테두리 강조

        private static string DescribeAction(EnemySkillData action, CharacterStats enemy, CharacterStats target) // 행동의 수치 미리보기 문구
        { // 수치 미리보기 시작
            return action.Kind switch // 공격 또는 상태·보드 효과 확인
            { // 효과 유형 비교 시작
                EnemyActionKind.Damage => $"예상 피해 {EnemyDamagePreview.Calculate(enemy, target, action.DamageType, action.PowerMultiplier):0.##}", // 방어·저항까지 적용한 피해
                EnemyActionKind.Status => $"지속 피해 {action.StatusAmount} / 턴 · {action.DurationTurns}턴", // 지속 상태 효과량과 시간
                EnemyActionKind.Board => $"일반 보석 {action.BoardCellCount}칸 잠금 · {action.DurationTurns}턴\n대상 칸 무작위", // 대상 규칙과 개수·지속 시간
                _ => action.PreviewName // 데이터에 지정한 이름 표시
            }; // 효과 유형 비교 끝
        } // 수치 미리보기 끝
    } // 적 카드 끝
} // HUD 영역 끝
