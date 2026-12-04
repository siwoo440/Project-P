using System;
using System.Collections;
using ProjectP.Core; // Boot에서 읽은 캐릭터 데이터 접근
using ProjectP.Data;
using ProjectP.Gameplay.Battle;
using ProjectP.Gameplay.Puzzle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectP.Dev
{
    /// <summary>
    /// Dev_PuzzleTest 전용 보석 효과 확인 화면. 전투(11일차~)가 없는 동안 효과 결과표를 허수아비·메인 HP에 적용해 눈으로 확인한다.
    ///
    /// - 허수아비는 여러 마리다. 클릭한 허수아비가 공격 대상이 된다(기획서 6.3).
    /// - 대상이 쓰러지면 살아 있는 허수아비 중 무작위로 대상을 바꾼다(사용자 결정). 규칙은 TargetSelection이 맡는다.
    /// - 효과는 연결 순서대로 즉시 적용하고, 떠오르는 문자만 간격을 두고 보여준다.
    /// - 모든 적 대상 효과(마법·혼돈 특수 보석)는 살아 있는 허수아비 전원에게 준다. 연속 강화·특수 보석은 이름을 붙여 크게 띄운다.
    /// - 허수아비는 턴마다 행동 카운트가 1씩 줄고 0이 되면 "행동!" 후 기본값으로 돌아간다(기획서 6.4 흉내). 공격은 하지 않는다.
    /// - 이 컴포넌트가 가진 HP·카운트는 개발용 임시 상태다. 실제 게임에서는 BattleManager가 결과표를 적용한다.
    /// </summary>
    public class EffectTestPanel : MonoBehaviour
    {
        private const int StatStep = 1;
        private const int HurtAmount = 20;
        private const decimal StartHealthRatio = 0.60m; // 회복 효과 검증용 시작 체력 비율
        private const float NormalFloatSize = 34f;
        private const float BigFloatSize = 44f;
        private const string PrototypeMainId = "CH001"; // 검증용 메인 캐릭터
        private static readonly string[] PrototypePassiveIds = { "CH005", "CH009", "CH013" }; // 유형을 나눠 검증하는 패시브 세 명

        [SerializeField] private PuzzleManager puzzle;

        [Header("메인 캐릭터 — 편성 데이터와 테스트용 조절")] // 스탯 출처와 조절 대상 표시
        [SerializeField] private RectTransform mainHpFill;
        [SerializeField] private TMP_Text mainHpText;
        [SerializeField] private RectTransform mainFloatAnchor;
        [Tooltip("0 물리 공격 · 1 마법 공격 · 2 최대 체력")] // 임시 스탯 입력 순서
        [SerializeField] private TMP_Text[] statTexts;
        [SerializeField] private Button[] statMinusButtons;
        [SerializeField] private Button[] statPlusButtons;
        [SerializeField] private Button hurtButton;

        [Header("허수아비 — 순번 0이 화면 왼쪽")]
        [SerializeField] private int dummyMaxHp = 150;
        [SerializeField] private int[] dummyActionCounts = { 2, 3, 4 };
        [SerializeField] private Button[] dummyButtons;
        [SerializeField] private RectTransform[] dummyHpFills;
        [SerializeField] private TMP_Text[] dummyHpTexts;
        [SerializeField] private TMP_Text[] dummyCountTexts;
        [SerializeField] private Image[] dummyBorders;
        [SerializeField] private GameObject[] dummyTargetMarks;
        [SerializeField] private CanvasGroup[] dummyGroups;
        [SerializeField] private Button reviveButton;
        [SerializeField] private Color targetBorderColor = new Color32(242, 193, 78, 255);
        [SerializeField] private Color normalBorderColor = new Color32(66, 76, 115, 255);

        [Header("떠오르는 숫자")]
        [SerializeField] private RectTransform floatRoot;
        [SerializeField] private Color damageColor = new Color32(255, 110, 110, 255);
        [SerializeField] private Color healColor = new Color32(80, 220, 150, 255);
        [SerializeField] private Color delayColor = new Color32(180, 150, 255, 255);
        [SerializeField] private Color actionPointColor = new Color32(79, 195, 247, 255);
        [SerializeField] private float eventInterval = 0.12f;

        private int[] stats;
        private int mainMaxHp; // 편성 사본에서 읽은 메인 최대 체력
        private decimal mainHp; // 경로 중 소수점까지 유지하는 메인 HP
        private decimal[] dummyHp; // 처치 판정 전 소수점을 보존하는 적 HP
        private int[] dummyCount;
        private TargetSelection targets;
        private float popupDelay; // 이번 효과의 표시 지연

        private int DummyCount => dummyButtons.Length;

        private void OnEnable()
        {
            puzzle.EffectsResolved += OnEffectsResolved;
            puzzle.TurnStarted += OnTurnStarted;
        }

        private void OnDisable()
        {
            puzzle.EffectsResolved -= OnEffectsResolved;
            puzzle.TurnStarted -= OnTurnStarted;
        }

        private void Start()
        {
            var database = GameServices.Data.Database; // 실제 게임이 읽는 캐릭터 에셋
            var testSave = new SaveData(); // 사용자 진행 파일과 분리한 검증용 저장 값
            CharacterRoster.AddStartingCharacters(testSave, database.Characters); // 새 게임과 같은 시작 보유 초기화
            if (!PartyFormation.TryCreateSnapshot(database, testSave, PrototypeMainId, PrototypePassiveIds, out var party, out var error)) // 실제 편성 검증을 거친 대표 파티
            { // 편성 오류 처리 시작
                Debug.LogError($"[EffectTestPanel] 개발용 파티 편성 실패: {error}"); // 실패한 검증 항목 안내
                enabled = false; // 확인할 데이터가 없을 때 효과 패널 중단
                return; // 잘못된 능력치 초기화 방지
            } // 편성 오류 처리 끝

            var main = party.main; // 편성에서 복사된 메인 캐릭터 스탯
            stats = new[] { main.physicalAttack, main.magicAttack, main.maxHp }; // 보석 효과 계산에 메인 능력치 전달
            mainHp = Math.Max(1, Math.Floor(main.maxHp * StartHealthRatio)); // 회복 확인용 초기 현재 체력

            dummyHp = new decimal[DummyCount]; // 적 HP의 소수점 보존
            dummyCount = new int[DummyCount];
            targets = new TargetSelection(DummyCount, new System.Random(Environment.TickCount));
            for (var i = 0; i < DummyCount; i++)
            {
                var index = i;
                dummyButtons[i].onClick.AddListener(() => SelectTarget(index));
                dummyHp[i] = dummyMaxHp;
                dummyCount[i] = BaseCount(i);
            }

            for (var i = 0; i < stats.Length; i++)
            {
                var index = i;
                statMinusButtons[i].onClick.AddListener(() => ChangeStat(index, -StatStep));
                statPlusButtons[i].onClick.AddListener(() => ChangeStat(index, StatStep));
            }

            hurtButton.onClick.AddListener(() =>
            {
                mainHp = Math.Max(1, mainHp - HurtAmount); // 회복 확인용 메인 체력 감소
                Float(mainFloatAnchor, $"-{HurtAmount}", damageColor);
                Refresh();
            });
            reviveButton.onClick.AddListener(ReviveAll);

            PushStats();
        }

        private int BaseCount(int index) => dummyActionCounts.Length > 0 ? dummyActionCounts[index % dummyActionCounts.Length] : 3;

        private void SelectTarget(int index)
        {
            if (targets.Select(index)) Refresh();
        }

        private void ChangeStat(int index, int delta)
        {
            stats[index] = Mathf.Max(index == 2 ? 1 : 0, stats[index] + delta); // 최대 체력만 최소 1 유지
            PushStats();
        }

        private void PushStats()
        {
            mainMaxHp = stats[2]; // 임시 최대 체력 적용
            mainHp = Math.Min(mainHp, mainMaxHp); // 최대 체력을 넘는 현재 HP 제한
            puzzle.Stats = new CombatStats(stats[0], stats[1], stats[2]);
            for (var i = 0; i < statTexts.Length && i < stats.Length; i++) statTexts[i].text = stats[i].ToString();
            Refresh(); // 바뀐 임시 스탯을 화면에 표시
        }

        private void ReviveAll()
        {
            for (var i = 0; i < DummyCount; i++)
            {
                dummyHp[i] = dummyMaxHp;
                dummyCount[i] = BaseCount(i);
                targets.Revive(i);
            }

            Refresh();
        }

        private void OnTurnStarted(int turnNumber)
        {
            // 턴 1은 새 보드를 만들 때 시작된다. 플레이어가 한 번 행동한 뒤부터 센다.
            if (turnNumber <= 1) return;

            for (var i = 0; i < DummyCount; i++)
            {
                if (!targets.IsAlive(i)) continue;

                dummyCount[i]--;
                if (dummyCount[i] > 0) continue;

                Float(dummyHpFills[i], "행동!", delayColor);
                dummyCount[i] = BaseCount(i);
            }

            Refresh();
        }

        private void OnEffectsResolved(EffectSummary summary) // 보드 제거에 앞서 경로 전체 상태 적용
        {
            var delayBudget = new GemDelayBudget(puzzle.MaxGemDelay); // 플레이어 턴의 적별 지연 한도
            popupDelay = 0f; // 이번 연결의 표시 시작 시점
            foreach (var effect in summary.Events)
            {
                // 연속 강화·특수 보석은 이름을 붙여 크게 띄운다.
                var prefix = effect.Source == EffectSource.Combo
                    ? effect.Gem == GemType.Balance ? "4연속 " : $"{ConnectionPreviewView.ComboName(effect.Gem)} "
                    : effect.Source == EffectSource.Special ? "특수 "
                    : "";
                var size = effect.Source == EffectSource.Gem ? NormalFloatSize : BigFloatSize;

                switch (effect.Kind)
                {
                    case GemEffectKind.PhysicalDamage:
                    case GemEffectKind.MagicDamage:
                        if (effect.Target == EffectTarget.AllEnemies) HitAll(effect.Amount, prefix, size);
                        else HitTarget(effect.Amount, prefix, size);
                        break;

                    case GemEffectKind.Heal:
                        mainHp = Math.Min(mainMaxHp, mainHp + effect.Amount); // 소수점 회복과 최대 체력 적용
                        if (effect.Amount > 0) Float(mainFloatAnchor, $"{prefix}+{effect.Amount:0.##}", healColor, size); // 회복 결과 표시
                        break;

                    case GemEffectKind.Delay:
                        if (effect.Amount <= 0) break; // 두 번째 혼돈 이전의 지연은 생략
                        if (effect.Target == EffectTarget.AllEnemies) DelayAll((int)effect.Amount, prefix, size, delayBudget); // 살아 있는 적별 전체 지연
                        else if (targets.Current >= 0) Delay(targets.Current, (int)effect.Amount, prefix, size, delayBudget); // 현재 생존 대상에게 단일 지연
                        break;

                    case GemEffectKind.NextTurnActionPoints:
                        Float(mainFloatAnchor, effect.Amount > 0 ? $"{prefix}다음 턴 행동력 +{effect.Amount}" : "행동력 상한", actionPointColor, size);
                        break;
                }

                popupDelay += eventInterval; // 상태 처리와 분리된 효과 표시 간격
            }

            popupDelay = 0f; // 다음 자동 턴의 기본 표시 간격 복원
            mainHp = ConfirmHp(mainHp); // 메인 체력 확정
            for (var i = 0; i < DummyCount; i++) dummyHp[i] = ConfirmHp(dummyHp[i]); // 생존 적의 체력 확정
            Refresh(); // 전체 경로의 처리 결과 표시
        }

        private static decimal ConfirmHp(decimal hp) => hp <= 0 ? 0 : Math.Max(1, Math.Floor(hp)); // 0 이하 사망, 양수 최소 1, 소수점 버림

        /// <summary>현재 대상에게 피해. 쓰러뜨리면 대상이 무작위로 바뀌고, 남은 효과는 새 대상에게 간다.</summary>
        private void HitTarget(decimal amount, string prefix, float size) // 현재 대상에게 소수점 피해
        {
            var target = targets.Current;
            if (target >= 0) Hit(target, amount, prefix, size); // 대상 전멸 시 남은 공격 건너뛰기
        }

        /// <summary>살아 있는 모든 허수아비에게 피해(마법 특수 보석).</summary>
        private void HitAll(decimal amount, string prefix, float size) // 살아 있는 적 전체 피해
        {
            for (var i = 0; i < DummyCount; i++)
            {
                if (!targets.IsAlive(i)) continue;

                Hit(i, amount, prefix, size);
            }
        }

        private void Hit(int index, decimal amount, string prefix, float size) // 적 하나의 피해 계산
        {
            if (amount <= 0) return; // 피해 없는 공격 생략
            dummyHp[index] = Math.Max(0, dummyHp[index] - amount); // 누적 HP 소수점 유지
            Float(dummyHpFills[index], $"{prefix}{amount:0.##}", damageColor, size); // 피해량 표시

            if (dummyHp[index] > 0) return;

            Float(dummyHpFills[index], "처치!", damageColor);
            targets.MarkDefeated(index);
        }

        /// <summary>살아 있는 모든 허수아비 행동 지연(혼돈 특수 보석).</summary>
        private void DelayAll(int amount, string prefix, float size, GemDelayBudget budget) // 생존 적에게 개별 지연 한도 적용
        {
            for (var i = 0; i < DummyCount; i++)
            {
                if (targets.IsAlive(i)) Delay(i, amount, prefix, size, budget); // 살아 있는 적만 전체 지연 적용
            }
        }

        private void Delay(int index, int requested, string prefix, float size, GemDelayBudget budget) // 적 한 명의 지연 적용
        {
            var amount = budget.Apply(index, requested); // 기존 일반·콤보·강화 지연을 합친 한도
            if (amount > 0)
            {
                dummyCount[index] += amount;
                Float(dummyHpFills[index], $"{prefix}지연 +{amount}", delayColor, size);
            }
            else
            {
                Float(dummyHpFills[index], "지연 상한", delayColor);
            }
        }

        private void Refresh()
        {
            SetBar(mainHpFill, (float)mainHp / mainMaxHp);
            mainHpText.text = $"{mainHp} / {mainMaxHp}";

            for (var i = 0; i < DummyCount; i++)
            {
                var alive = targets.IsAlive(i);
                var isTarget = targets.Current == i;

                SetBar(dummyHpFills[i], (float)dummyHp[i] / dummyMaxHp);
                dummyHpTexts[i].text = $"{dummyHp[i]} / {dummyMaxHp}";
                dummyCountTexts[i].text = alive ? $"행동까지 {dummyCount[i]}턴" : "처치됨";
                dummyBorders[i].color = isTarget ? targetBorderColor : normalBorderColor;
                dummyTargetMarks[i].SetActive(isTarget);
                dummyGroups[i].alpha = alive ? 1f : 0.4f;
                dummyButtons[i].interactable = alive;
            }
        }

        private static void SetBar(RectTransform fill, float ratio) => fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);

        /// <summary>anchor 위치에서 글자가 떠오르며 사라진다.</summary>
        private void Float(RectTransform anchor, string text, Color color, float size = NormalFloatSize)
        {
            var go = new GameObject("FloatText", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(floatRoot, false);
            rect.sizeDelta = new Vector2(360f, 60f);
            rect.position = anchor.position;
            rect.anchoredPosition += new Vector2(UnityEngine.Random.Range(-40f, 40f), 20f);

            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            StartCoroutine(Rise(rect, label, popupDelay)); // 예약된 시각에 효과 문자 표시
        }

        private static IEnumerator Rise(RectTransform rect, TMP_Text label, float delay) // 효과 문자의 순차 상승 연출
        {
            if (delay > 0f) // 앞선 효과의 표시가 필요한 경우
            { // 효과 표시 대기 시작
                label.enabled = false; // 대기 중 문자 숨김
                yield return new WaitForSecondsRealtime(delay); // 보드 판정과 독립적인 연출 대기
                label.enabled = true; // 예약된 순서에 문자 표시
            } // 효과 표시 대기 끝

            const float duration = 0.9f;
            var start = rect.anchoredPosition;
            var color = label.color;

            for (var time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                var t = time / duration;
                rect.anchoredPosition = start + new Vector2(0f, 70f * (1f - (1f - t) * (1f - t)));
                label.color = new Color(color.r, color.g, color.b, t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f);
                yield return null;
            }

            Destroy(rect.gameObject);
        }
    }
}
