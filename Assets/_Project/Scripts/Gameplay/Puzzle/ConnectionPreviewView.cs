using System.Collections.Generic;
using ProjectP.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// 연결 효과 실시간 표시(9일차, 사용자 요청). 드래그하는 동안 지금 경로를 놓으면 받을 효과를 한 칸에 모아 보여준다.
    ///
    /// - 마지막으로 이은 보석과 그 보석이 받는 연속 배율(×1.0 / ×1.2 …), "물리 3연속"
    /// - 다음 한 개를 더 이으면: 다음 배율, 연속 강화·특수 보석까지 남은 개수
    /// - 지금까지의 합계: 피해 · 회복 · 지연 · 다음 턴 행동력, 발동한 연속 강화·만들어질 특수 보석
    /// 계산은 PuzzleManager.PreviewEffects(= 실제 확정과 같은 GemEffectResolver)를 읽기만 한다.
    /// </summary>
    public class ConnectionPreviewView : MonoBehaviour
    {
        [SerializeField] private PuzzleManager puzzle;
        [SerializeField] private GameObject idleGroup;
        [SerializeField] private GameObject activeGroup;

        [Header("마지막 보석")]
        [SerializeField] private Image gemTile;
        [SerializeField] private Image gemIcon;
        [SerializeField] private GameObject gemSpecialRing;
        [SerializeField] private TMP_Text multiplierText;
        [SerializeField] private TMP_Text chainText;
        [SerializeField] private TMP_Text nextText;

        [Header("합계")]
        [SerializeField] private TMP_Text damageText;
        [SerializeField] private TMP_Text healText;
        [SerializeField] private TMP_Text delayText;
        [SerializeField] private TMP_Text actionPointText;
        [SerializeField] private TMP_Text bonusText;

        [Header("색")]
        [SerializeField] private Color baseColor = new Color32(168, 175, 199, 255);
        [SerializeField] private Color bonusColor = new Color32(242, 193, 78, 255);
        [SerializeField] private Color comboColor = new Color32(79, 195, 247, 255);

        private void OnEnable()
        {
            puzzle.ConnectionChanged += OnChanged;
            puzzle.ConnectionConfirmed += OnEnded;
            puzzle.ConnectionCanceled += ShowIdle;
            puzzle.BoardChanged += OnBoardChanged;
            ShowIdle();
        }

        private void OnDisable()
        {
            puzzle.ConnectionChanged -= OnChanged;
            puzzle.ConnectionConfirmed -= OnEnded;
            puzzle.ConnectionCanceled -= ShowIdle;
            puzzle.BoardChanged -= OnBoardChanged;
        }

        private void OnEnded(IReadOnlyList<BoardPosition> positions) => ShowIdle();

        private void OnBoardChanged(Board board) => ShowIdle();

        private void ShowIdle()
        {
            idleGroup.SetActive(true);
            activeGroup.SetActive(false);
        }

        private void OnChanged(IReadOnlyList<BoardPosition> positions)
        {
            var preview = puzzle.PreviewEffects();
            var chain = puzzle.Chain;
            if (preview == null || chain == null || positions.Count == 0)
            {
                ShowIdle();
                return;
            }

            idleGroup.SetActive(false);
            activeGroup.SetActive(true);

            var last = positions[positions.Count - 1];
            var gem = puzzle.GetGem(last);
            var type = puzzle.Board[last];
            var isSpecial = puzzle.Board.IsSpecial(last);
            var name = gem != null ? gem.DisplayName : type.ToString();

            ShowGem(gem, isSpecial);

            var run = RunLengthAtEnd(positions); // 강화 보석을 포함한 현재 연속 수
            var multiplier = preview.ChainMultipliers[positions.Count - 1]; // 마지막 보석의 연속 배율
            SetText(multiplierText, $"×{multiplier:0.0}", run >= chain.ComboLength ? comboColor : isSpecial || multiplier > 1.001f ? bonusColor : baseColor); // 마지막 보석 배율과 강조색
            chainText.text = $"{name}{(isSpecial ? " 강화" : "")} {(run >= 2 ? $"{run}연속" : "1개")}"; // 마지막 보석 유형과 연속 수
            nextText.text = type == GemType.Rainbow // 무지개 사용 조건 우선 표시
                ? RainbowHint(positions.Count) // 클릭과 세 개 연결의 사용 방법
                : preview.CreatedSpecial == GemType.Rainbow // 앞선 구간을 포함한 무지개 생성 여부
                    ? "<b>무지개 보석 생성!</b> (경로 마지막 칸)" // 강화 대신 생기는 보석 안내
                    : isSpecial && run == 1 ? SpecialDescription(type, chain) : NextHint(name, type, run, chain, positions.Count >= puzzle.ActionPointLimit); // 일반 속성의 강화 효과와 다음 연결 안내

            damageText.text = preview.TotalDamage.ToString("0.##"); // 합산 피해의 소수점 표시
            healText.text = preview.Heal.ToString("0.##"); // 합산 회복의 소수점 표시
            delayText.text = $"+{preview.Delay}";
            actionPointText.text = $"+{preview.NextTurnActionPoints}";
            bonusText.text = BonusLine(preview);
        }

        private void ShowGem(GemData gem, bool isSpecial)
        {
            gemTile.color = gem != null ? gem.Color : Color.magenta;
            gemIcon.sprite = gem != null ? gem.Icon : null;
            gemIcon.color = gem != null ? gem.IconColor : Color.white;
            gemIcon.enabled = gemIcon.sprite != null;
            gemSpecialRing.SetActive(isSpecial);
        }

        private static void SetText(TMP_Text text, string value, Color color)
        {
            text.text = value;
            text.color = color;
        }

        private static string RainbowHint(int count) // 선택 개수에 따라 달라지는 무지개 보석 안내
        { // 무지개 안내 선택 시작
            if (count == ConnectionPath.RainbowUltimateLength) return "<b>필살기 발동!</b>"; // 세 개 경로 확정 안내
            return count == 1 ? "클릭 스킬 사용 · 3개 연결로 필살기" : "무지개 보석을 하나 더 연결하세요"; // 한 개 사용과 두 개의 미완성 안내
        } // 무지개 안내 선택 끝

        /// <summary>경로 끝부터 연결된 같은 종류 보석 수.</summary>
        private int RunLengthAtEnd(IReadOnlyList<BoardPosition> positions)
        {
            var board = puzzle.Board;
            var last = positions[positions.Count - 1];
            var run = 0;
            for (var i = positions.Count - 1; i >= 0; i--)
            {
                if (board[positions[i]] != board[last]) break; // 보석 종류가 바뀔 때 연속 종료
                run++;
            }

            return run;
        }

        private static string NextHint(string name, GemType type, int run, ChainSettings chain, bool full)
        {
            if (run >= chain.SpecialLength) return "<b>특수 보석 생성!</b> (경로 마지막 칸)";

            var combo = ComboName(type);
            if (run >= chain.ComboLength)
            {
                return full
                    ? $"<b>{combo} 발동!</b>"
                    : $"<b>{combo} 발동!</b> · 특수 보석까지 {chain.SpecialLength - run}개";
            }

            if (full) return "행동력을 모두 썼습니다";

            var next = 1f + chain.BonusPerGem * run;
            return $"다음 {name} ×{next:0.0} · {combo}까지 {chain.ComboLength - run}개";
        }

        private static string BonusLine(EffectSummary preview)
        {
            var parts = new List<string>();
            foreach (var effect in preview.Events)
            {
                if (effect.Source == EffectSource.Combo) parts.Add(ComboName(effect.Gem));
            }

            if (preview.CreatedSpecial.HasValue) parts.Add(preview.CreatedSpecial == GemType.Rainbow ? "무지개 보석 생성" : "강화 보석 생성"); // 생성 우선순위를 반영한 문구
            return parts.Count > 0 ? string.Join(" · ", parts) : "연속 보너스 없음";
        }

        /// <summary>4연속 연속 강화 이름. 기획서 5.6</summary>
        public static string ComboName(GemType type)
        {
            switch (type)
            {
                case GemType.Physical:
                case GemType.Magic: return "강공격";
                case GemType.Heal: return "추가 회복";
                case GemType.Chaos: return "지연 강화";
                case GemType.Balance: return "행동력 +1";
                default: return "연속 강화";
            }
        }

        /// <summary>특수 보석 효과 설명. 기획서 5.6</summary>
        public static string SpecialDescription(GemType type, ChainSettings chain)
        {
            var power = chain.SpecialPower(type);
            switch (type)
            {
                case GemType.Physical: return $"한 적에게 물리 ×{power:0.#}";
                case GemType.Magic: return $"모든 적에게 마법 ×{power:0.#}";
                case GemType.Heal: return $"기본 회복 ×{power:0.#}"; // 강화 회복 기준 안내
                case GemType.Chaos: return $"모든 적 행동 +{power:0}";
                case GemType.Balance: return $"다음 턴 행동력 +{power:0}";
                default: return "효과 없음";
            }
        }
    }
}
