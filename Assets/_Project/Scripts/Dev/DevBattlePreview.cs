using System.Collections.Generic; // 확정한 보석 경로
using ProjectP.Core; // Boot가 등록한 게임 데이터
using ProjectP.Data; // 적 원본과 메인 캐릭터 방어력
using ProjectP.Gameplay.Battle; // 턴 진행과 적의 체력·대상 상태
using ProjectP.Gameplay.Puzzle; // 실제 보석 보드의 입력과 효과
using TMPro; // 개발 씬의 버튼과 상태 정보
using UnityEngine; // 개발 씬 컴포넌트
using UnityEngine.UI; // 미리보기와 전투 제어 버튼

namespace ProjectP.Dev // 개발용 화면 영역
{ // 개발 화면 시작
    public sealed class DevBattlePreview : MonoBehaviour // 적 예고와 실제 플레이어 턴을 검사하는 개발 씬
    { // 전투 검증 화면 시작
        private static readonly string[] PrototypeEnemies = { "EN001", "EN002", "EN003" }; // 적 3종의 기본 배치 순서
        private static readonly string[] PrototypePassives = { "CH005", "CH009", "CH013" }; // 파티 스킬 검증에 쓸 패시브 슬롯

        [SerializeField] private EnemyHudView[] cards; // 화면에 준비한 적 카드
        [SerializeField] private PuzzleManager puzzle; // 실제 보석 연결과 낙하 보드
        [SerializeField] private Button previewThree; // 3명 배치 버튼
        [SerializeField] private Button previewFive; // 최대 5명 배치 버튼
        [SerializeField] private Button advance; // 예고 진행·턴 넘기기 버튼
        [SerializeField] private Button reset; // 현재 배치 초기화
        [SerializeField] private Button battleMode; // 전투 턴과 단독 예고 전환
        [SerializeField] private Button[] skillButtons; // 메인과 패시브 캐릭터의 대표 스킬
        [SerializeField] private TMP_Text advanceLabel; // 현재 진행 버튼 동작
        [SerializeField] private TMP_Text battleModeLabel; // 다음에 전환할 모드
        [SerializeField] private TMP_Text waveLabel; // 적 배치와 턴 상태
        [SerializeField] private TMP_Text targetStatsLabel; // 피해 예고 대상과 메인 체력
        [SerializeField, Min(0)] private int startingPlayerHp; // 개발용 방 진입 체력 설정

        private EnemyData[] prototypes; // 에셋에서 읽은 적 정의
        private EnemyActionState[] previewStates; // 단독 예고에서만 변경하는 적 행동 상태
        private BattleEncounter battle; // 실제 전투에서 변경되는 적과 메인 상태
        private PartySnapshot formation; // 새 전투를 만들 때 읽는 개발용 확정 편성
        private BattleParty party; // 전투마다 초기화하는 스킬 쿨타임과 패시브
        private TMP_Text[] skillLabels; // 실제 스킬 버튼의 표시 이름
        private TMP_Text resetLabel; // 패배 후 재도전으로 바뀌는 버튼 이름
        private CharacterStats targetStats; // 고정한 대표 메인 능력치
        private bool playing; // 실제 보드 전투 모드
        private bool initializeBattleOnBoard; // 보드 생성 완료 후 시작 예정인 전투

        private void OnEnable() // 보드 상태 및 입력 결과 구독
        { // 전투 입력 구독 시작
            puzzle.BoardChanged += OnBoardChanged; // 첫 보드 생성 시점과 낙하 완료 시점
            puzzle.ConnectionConfirmed += OnConnectionConfirmed; // 경로 확정 신호
            puzzle.ConnectionChanged += OnConnectionChanged; // 경로 중에 스킬 입력 잠금
            puzzle.ConnectionCanceled += RenderSkills; // 취소 후 스킬 입력 복구
            puzzle.TurnPassed += BeginPlayerAction; // 턴 넘기기 확정 신호
            puzzle.EffectsResolved += OnEffectsResolved; // 순서가 있는 보석 효과
            puzzle.PlayerActionCompleted += FinishPlayerAction; // 낙하·보충과 턴 소비 완료
        } // 전투 입력 구독 끝

        private void OnDisable() // 화면이 종료될 때 보드 구독 정리
        { // 전투 입력 구독 해제 시작
            puzzle.BoardChanged -= OnBoardChanged; // 보드 갱신 구독 해제
            puzzle.ConnectionConfirmed -= OnConnectionConfirmed; // 경로 확정 구독 해제
            puzzle.ConnectionChanged -= OnConnectionChanged; // 경로 편집 구독 해제
            puzzle.ConnectionCanceled -= RenderSkills; // 경로 취소 구독 해제
            puzzle.TurnPassed -= BeginPlayerAction; // 턴 넘기기 구독 해제
            puzzle.EffectsResolved -= OnEffectsResolved; // 경로 효과 구독 해제
            puzzle.PlayerActionCompleted -= FinishPlayerAction; // 보드 처리 완료 구독 해제
        } // 전투 입력 구독 해제 끝

        private void Start() // Boot를 거친 뒤 개발 씬 초기화
        { // 미리보기 초기화 시작
            var database = GameServices.Data.Database; // 실제 전투에서 사용할 에셋 데이터베이스
            prototypes = new EnemyData[PrototypeEnemies.Length]; // 검증용 적 정의 배열
            for (var i = 0; i < prototypes.Length; i++) prototypes[i] = database.GetEnemy(PrototypeEnemies[i]); // ID 순서대로 적 정의 조회
            targetStats = database.GetCharacter("CH001").BaseStats; // 레벨 1 대표 메인 캐릭터 스탯
            var testSave = new SaveData(); // 실제 저장 파일과 별개인 개발용 편성 데이터
            CharacterRoster.AddStartingCharacters(testSave, database.Characters); // 게임 기본 시작 보유 목록 복사
            if (!PartyFormation.TryCreateSnapshot(database, testSave, "CH001", PrototypePassives, out formation, out var error)) // 유효한 검증용 편성 구성
            { // 개발 편성이 잘못된 상태 처리 시작
                Debug.LogError($"[DevBattlePreview] 검증용 편성 구성 실패 {error}"); // 편성 실패 유형 안내
                enabled = false; // 불완전한 화면 실행 중지
                return; // 유효한 파티가 없는 전투 시작 방지
            } // 개발 편성이 잘못된 상태 처리 끝

            puzzle.Stats = new CombatStats(targetStats.PhysicalAttack, targetStats.MagicAttack, targetStats.MaxHp); // 기존 퍼즐의 보석 스탯 설정
            previewThree.onClick.AddListener(() => SetWave(3)); // 세 가지 적 유형 미리보기
            previewFive.onClick.AddListener(() => SetWave(BattleEncounter.MaxEnemyCount)); // 최대 배치 레이아웃 확인
            advance.onClick.AddListener(Advance); // 현재 모드의 다음 동작
            reset.onClick.AddListener(() => SetWave(previewStates.Length)); // 현재 배치 초기화
            resetLabel = reset.GetComponentInChildren<TMP_Text>(); // 초기화와 재도전 문구 표시
            battleMode.onClick.AddListener(ToggleBattleMode); // 예고 보기와 실제 전투 턴 전환
            skillLabels = new TMP_Text[skillButtons.Length]; // 버튼마다 글자 참조 저장
            for (var i = 0; i < skillButtons.Length; i++) // 대표 스킬 선택 동작 등록
            { // 스킬 버튼 연결 시작
                var slot = i; // 선택할 캐릭터 슬롯
                skillLabels[i] = skillButtons[i].GetComponentInChildren<TMP_Text>(); // 스킬 이름과 쿨타임 표시
                skillButtons[i].onClick.AddListener(() => UseSkill(slot)); // 연결 시작 전 스킬 사용
            } // 스킬 버튼 연결 끝

            for (var i = 0; i < cards.Length; i++) // 각 적 카드에 선택 동작 연결
            { // 적 선택 버튼 등록 시작
                var index = i; // 카드의 전투 배치 순번
                cards[i].GetComponent<Button>().onClick.AddListener(() => SelectTarget(index)); // 클릭한 적을 현재 공격 대상으로 지정
            } // 적 선택 버튼 등록 끝

            SetWave(3); // 일반 전투 규모 표시
        } // 미리보기 초기화 끝

        private void SetWave(int count) // 배치한 적과 보드의 개발 상태 초기화
        { // 배치 갱신 시작
            var resetBoard = playing || battle != null; // 실제 전투 또는 전투에서 돌아가는 중
            battle = null; // 이전 전투 상태 종료
            party = null; // 이전 전투의 쿨타임 해제
            initializeBattleOnBoard = playing; // 전투 모드에서는 새 보드 초기화 대기
            previewStates = new EnemyActionState[count]; // 단독 예고의 개별 행동 상태
            for (var i = 0; i < cards.Length; i++) // 카드 표시 상태 결정
            { // 카드 배치 시작
                var visible = i < count; // 현재 위치의 활성 여부
                cards[i].gameObject.SetActive(visible); // 사용하지 않는 카드 공간 제거
                if (!visible) continue; // 숨겨진 카드의 데이터 생성 생략
                var data = PrototypeAt(i); // 왼쪽부터 사용하는 적 정의
                previewStates[i] = new EnemyActionState(data.BaseActionCount, data.ActionPattern.Count); // 이 적의 기본 카운트와 순서
            } // 카드 배치 끝

            if (resetBoard && puzzle.Board != null) RegenerateForAttempt(); // 이전 전투와 다른 시드로 새 보드 준비
            Render(); // 현재 상태 표시
        } // 배치 갱신 끝

        private void RegenerateForAttempt() // 재도전과 리셋에서 새 보드 보장
        { // 새 보드 시드 결정 시작
            const int seedCount = 1_000_000; // 실제 퍼즐 보드에서 쓰는 시드 범위
            var seed = Random.Range(0, seedCount); // 새 전투 시드 선택
            if (seed == puzzle.Seed) seed = (seed + 1) % seedCount; // 직전 전투의 보드 시드 제외
            puzzle.Regenerate(seed); // 선택한 시드로 보드와 피버 상태 초기화
        } // 새 보드 시드 결정 끝

        private void ToggleBattleMode() // 단독 예고와 실제 플레이어 턴 간 전환
        { // 모드 전환 시작
            playing = !playing; // 다음 모드 선택
            SetWave(previewStates.Length); // 같은 배치로 새 상태 초기화
        } // 모드 전환 끝

        private void OnBoardChanged(Board board) // 전투용 첫 보석 보드가 준비된 시점
        { // 보드 생성 처리 시작
            if (!initializeBattleOnBoard) return; // 전투 중 일반 보충과 단독 예고 보드 생략
            initializeBattleOnBoard = false; // 첫 턴 준비 중복 방지
            var enemies = new BattleEnemySeed[previewStates.Length]; // 실제 전투의 적 초기화 정보
            for (var i = 0; i < enemies.Length; i++) // 적의 체력과 행동 값 복사
            { // 적 초기값 구성 시작
                var data = PrototypeAt(i); // 실제 적 에셋
                enemies[i] = new BattleEnemySeed(data); // 실제 적 스킬 패턴을 포함한 시작 값
            } // 적 초기값 구성 끝

            party = new BattleParty(GameServices.Data.Database, formation); // 선택한 편성의 새로운 스킬 상태
            var stats = party.MainStats; // 합산한 편성 메인 능력치
            puzzle.Stats = new CombatStats(stats.PhysicalAttack, stats.MagicAttack, stats.MaxHp); // 보석 계산에 편성 능력치 적용
            var entryHp = startingPlayerHp > 0 ? startingPlayerHp : stats.MaxHp; // 방 진입 당시 최대 또는 지정 체력
            battle = new BattleEncounter(stats, enemies, puzzle.MaxGemDelay, new System.Random(puzzle.Seed), party.RecoveryMultiplier, entryHp); // 재도전은 같은 진입 체력에서 시작
            StartPlayerTurn(); // 새 전투에서 첫 플레이어 턴 시작
        } // 보드 생성 처리 끝

        private void StartPlayerTurn() // 전투 턴을 열고 보석 입력을 준비
        { // 새 플레이어 턴 시작
            battle.StartPlayerTurn(OpenPuzzleInput); // 시작 상태와 쿨타임 이후에 피버·입력 준비
            Render(); // 상태 피해 결과와 시작 단계 표시
        } // 새 플레이어 턴 끝

        private void OpenPuzzleInput(TurnStartStep step) // 턴 시작 처리 후 실제 보드 입력 개방
        { // 보드 입력 열기 시작
            party.OnPlayerTurnStart(step); // 쿨타임 갱신 시점 처리
            if (step == TurnStartStep.ApplyPassives && battle.Turns.Number == 1) party.ApplyOpeningPassives(battle, puzzle); // 시작 보호막과 첫 턴 행동력 적용
            if (step == TurnStartStep.PrepareFever) puzzle.StartTurn(); // 피버와 행동력을 준비한 뒤 보드 해제
        } // 보드 입력 열기 끝

        private void UseSkill(int slot) // 누른 버튼의 대표 스킬 사용
        { // 파티 스킬 처리 시작
            if (party != null && party.TryUse(slot, battle, puzzle)) Render(); // 성공한 효과와 승리·쿨타임 화면 반영
        } // 파티 스킬 처리 끝

        private void OnConnectionChanged(IReadOnlyList<BoardPosition> path) => RenderSkills(); // 보석 연결이 시작되면 스킬 버튼 갱신

        private void SelectTarget(int index) // 클릭한 생존 적을 공격 대상으로 변경
        { // 대상 클릭 시작
            if (battle != null && battle.TrySelectTarget(index)) Render(); // 현재 공격 대상 강조 다시 그리기
        } // 대상 클릭 끝

        private void OnConnectionConfirmed(IReadOnlyList<BoardPosition> path) => BeginPlayerAction(); // 확정 경로의 처리 단계 시작

        private void BeginPlayerAction() // 턴을 소비하는 행동이 시작된 시점
        { // 새 행동 처리 시작
            if (battle != null && battle.Turns.BeginPlayerAction()) Render(); // 경로 처리 중 중복 입력 잠금
        } // 새 행동 처리 끝

        private void OnEffectsResolved(EffectSummary summary) // 연결 순서대로 실제 대상에 보석 효과 적용
        { // 경로 효과 연결 시작
            if (battle == null) return; // 단독 예고에서 전투 효과 생략
            battle.ApplyGemEffects(summary); // 적의 체력·대상 변경과 메인 회복
            Render(); // 처치와 새 대상 표시
        } // 경로 효과 연결 끝

        private void FinishPlayerAction() // 적 카운트는 낙하·보충을 마친 뒤에만 차감
        { // 보드 처리 완료 시작
            if (battle != null && battle.FinishPlayerAction()) Render(); // 적의 차례 또는 전투 종료 표시
        } // 보드 처리 완료 끝

        private void Advance() // 단독 예고 진행 또는 전투 턴 진행
        { // 진행 버튼 처리 시작
            if (battle == null) // 단독 예고 화면의 진행
            { // 단독 예고 처리 시작
                var ready = HasReadyEnemy(); // 어떤 적의 카운트가 0인지 확인
                foreach (var state in previewStates) // 단독 예고 상태만 변경
                { // 예고 상태 갱신 시작
                    if (ready) state.TryCompleteAction(); // 준비가 된 행동의 다음 예고
                    else state.Tick(); // 모두 준비 중일 때 카운트만 감소
                } // 예고 상태 갱신 끝

                Render(); // 다음 행동 예고 표시
                return; // 전투 턴 처리 생략
            } // 단독 예고 처리 끝

            if (battle.Turns.Phase == BattleTurnPhase.PlayerInput) // 플레이어 턴 넘기기 여부
            { // 플레이어 턴 넘기기 시작
                puzzle.PassTurn(); // 보석 사용 없이 실제 턴 소비
                return; // 완료 이벤트에서 적 단계 시작
            } // 플레이어 턴 넘기기 끝

            if (battle.ExecuteEnemyPhase(puzzle.ApplyEnemyBoardEffect)) StartPlayerTurn(); // 실제 적 행동 처리 후 다음 플레이어 턴 또는 패배 표시
        } // 진행 버튼 처리 끝

        private void Render() // 현재 모드의 적 카드와 조작 상태 갱신
        { // 화면 다시 그리기 시작
            var phase = battle?.Turns.Phase; // 실제 전투의 현재 단계
            var outcome = battle?.Outcome; // 승리와 패배에 따라 갱신할 화면 상태
            var canChange = phase != BattleTurnPhase.ResolvingPlayer; // 보드 처리 중 배치 초기화 잠금
            previewThree.interactable = canChange; // 3명 배치 변경 가능 여부
            previewFive.interactable = canChange; // 5명 배치 변경 가능 여부
            reset.interactable = canChange; // 리셋 가능 여부
            resetLabel.text = outcome == BattleOutcome.Defeat ? "재도전" : "초기화"; // 패배 시 현재 전투의 새 시도
            battleMode.interactable = canChange; // 예고 모드 전환 가능 여부
            battleModeLabel.text = playing ? "예고 보기" : "전투 검증"; // 반대편 화면 모드 안내
            advance.interactable = !playing || phase == BattleTurnPhase.PlayerInput || phase == BattleTurnPhase.Enemy; // 진행 버튼 활성 조건

            for (var i = 0; i < previewStates.Length; i++) // 활성 적의 화면 정보 반영
            { // 개별 카드 표시 시작
                var data = PrototypeAt(i); // 배치 자리의 적 에셋
                cards[i].Show(data, battle?.EnemyHp(i) ?? data.BaseStats.MaxHp, battle?.EnemyAction(i) ?? previewStates[i], party?.MainStats ?? targetStats); // 모드에 맞는 체력·행동 표시
                cards[i].ShowSelection(battle != null && battle.TargetIndex == i); // 현재 대상 테두리 강조
                cards[i].GetComponent<Button>().interactable = phase == BattleTurnPhase.PlayerInput && battle.IsEnemyAlive(i); // 실제 입력 중 생존 적만 클릭 가능
            } // 개별 카드 표시 끝

            waveLabel.text = battle == null ? $"적 배치  {previewStates.Length} / {BattleEncounter.MaxEnemyCount}" : $"턴 {battle.Turns.Number} · {BattleLabel(battle)}"; // 배치 인원 또는 실제 진행 단계
            targetStatsLabel.text = battle == null ? $"예고 대상 · CH001 Lv.1   방어력 {targetStats.Defense}   저항력 {targetStats.Resistance}" // 단독 예고의 피해 계산 기준
                : $"메인 CH001 · HP {battle.PlayerHp:0.##} / {battle.PlayerMaxHp} · 보호막 {System.Math.Floor(battle.Player.Shield)}"; // 메인 체력과 정수 보호막 표시
            advanceLabel.text = battle == null ? (HasReadyEnemy() ? "다음 예고 보기" : "카운트 -1") // 단독 예고 조작 이름
                : phase == BattleTurnPhase.PlayerInput ? "턴 넘기기" : "적 단계 진행"; // 전투 모드 조작 이름
            RenderSkills(); // 연결 가능 상태와 쿨타임 표시
        } // 화면 다시 그리기 끝

        private void RenderSkills() // 대표 스킬 슬롯의 버튼과 대기 문구 갱신
        { // 대표 스킬 표시 시작
            if (skillLabels == null) return; // 씬 시작 전 보드 알림에서 처리 생략
            for (var i = 0; i < skillButtons.Length; i++) // 네 대표 스킬 슬롯 확인
            { // 대표 스킬 버튼 표시 시작
                skillButtons[i].gameObject.SetActive(party != null); // 실제 전투를 시작하면 스킬 버튼 표시
                if (party == null) continue; // 단독 예고의 빈 스킬 버튼 생략
                var skill = party.SkillAt(i); // 해당 슬롯에 편성한 스킬
                var remaining = party.RemainingTurns(i); // 현재 스킬의 대기 시간
                skillButtons[i].interactable = party.CanUse(i, battle, puzzle.Connection.Count > 0); // 플레이어 입력 중 스킬 사용 가능 여부
                var character = i == 0 ? formation.main.characterId : formation.passives[i - 1].characterId; // 효과를 쓰는 편성 캐릭터
                var name = skill.EffectKind switch // 개발 씬의 대표 스킬 설명
                { // 스킬 설명 선택 시작
                    SkillEffectKind.Damage => skill.DamageType == SkillDamageType.Physical ? "물리 공격" : "마법 공격", // 타입별 공격
                    SkillEffectKind.Heal => "회복", // 메인 체력 회복
                    SkillEffectKind.Shield => "보호막", // 메인 보호막
                    SkillEffectKind.GrantActionPoints => "행동력 증가", // 다음 턴 행동력
                    SkillEffectKind.CreateGems => "보석 생성", // 지정 일반 보석 생성
                    SkillEffectKind.ConvertGems or SkillEffectKind.RandomizeGems => "보석 변환", // 일반 보석 변환
                    _ => "상태 효과" // 방어력·저항력 등 상태 효과
                }; // 스킬 설명 선택 끝
                skillLabels[i].text = $"{character} · {name}" + (remaining > 0 ? $" · {remaining}턴" : ""); // 사용 캐릭터와 쿨타임 표시
            } // 대표 스킬 버튼 표시 끝
        } // 대표 스킬 표시 끝

        private static string BattleLabel(BattleEncounter encounter) // 전투 단계와 최종 승패 표시
        { // 전투 상태 문구 시작
            return encounter.Outcome switch // 승리·패배와 진행 중 상태 구분
            { // 전투 결과 비교 시작
                BattleOutcome.Victory => "승리", // 적 전멸 후 확정 승리
                BattleOutcome.Defeat => "패배", // 메인 체력 0으로 확정 패배
                _ => PhaseLabel(encounter.Turns.Phase) // 진행 중인 턴 단계
            }; // 전투 결과 비교 끝
        } // 전투 상태 문구 끝

        private static string PhaseLabel(BattleTurnPhase phase) => phase switch // 사용자에게 보여줄 전투 단계 이름
        { // 단계별 문구 시작
            BattleTurnPhase.PlayerInput => "플레이어 입력", // 대상 선택과 보석 연결 가능
            BattleTurnPhase.ResolvingPlayer => "보드 정리 중", // 낙하와 보충 처리
            BattleTurnPhase.Enemy => "적 단계", // 준비된 적의 실제 행동 실행
            BattleTurnPhase.Ended => "전투 종료", // 메인 처치 또는 적 전멸
            _ => "준비 중" // 시작 또는 턴 사이 대기
        }; // 단계별 문구 끝

        private EnemyData PrototypeAt(int index) => prototypes[index % prototypes.Length]; // 추가 자리에서 기존 적 유형 반복 배치

        private bool HasReadyEnemy() // 단독 예고에서 행동 준비가 끝난 적 확인
        { // 행동 가능 적 검사 시작
            foreach (var state in previewStates) // 현재 표시 중인 예고 상태 순회
            { // 행동 가능 비교 시작
                if (state.IsReady) return true; // 행동 가능한 적 발견
            } // 행동 가능 비교 끝

            return false; // 다음 카운트를 차감할 시점
        } // 행동 가능 적 검사 끝
    } // 전투 검증 화면 끝
} // 개발 화면 끝
