using System; // 수명 관리와 전투 화면 갱신 알림
using System.Collections.Generic; // 전투에 참가하는 적과 보석 경로
using ProjectP.Core; // 실제 피해와 스킬에 연결할 효과음
using ProjectP.Data; // 확정 편성과 적 데이터
using ProjectP.Gameplay.Puzzle; // 보드에서 발생한 전투 입력
using ProjectP.Gameplay.Stage; // 임시 강화의 실제 상품 효과

namespace ProjectP.Gameplay.Battle // 퍼즐과 전투 상태를 연결하는 영역
{ // 전투 운영 영역 시작
    public sealed class BattleManager : IDisposable // 개발 씬과 실제 게임의 공통 전투 진행
    { // 전투 관리자 시작
        private const int BoardSeedCount = 1_000_000; // 새 보드에 사용하는 난수 범위
        private readonly PuzzleManager puzzle; // 실제 퍼즐 입력과 보석 처리
        private readonly GameDatabase database; // 파티 대표 스킬 원본
        private readonly bool autoEnemyPhase; // 낙하 이후 적 단계의 자동 진행 여부
        private BattleEnemySeed[] pendingEnemies; // 보드 준비 후 생성할 적 배치
        private decimal? entryHp; // 전투 진입 당시 메인 체력
        private int pendingSeed; // 새 전투에서 생성할 보드 시드
        private IReadOnlyList<TempBuff> openingBuffs; // 이번 시도의 도전 내 임시 효과

        public BattleManager(PuzzleManager puzzle, GameDatabase database, bool autoEnemyPhase = false) // 퍼즐 이벤트를 공통 전투에 연결
        { // 전투 입력 구독 시작
            this.puzzle = puzzle; // 실제 전투 보드 참조
            this.database = database; // 대표 스킬의 게임 데이터
            this.autoEnemyPhase = autoEnemyPhase; // Gameplay와 개발 씬에 맞는 적 단계 진행
            puzzle.BoardChanged += OnBoardChanged; // 전투 진입용 새 보드 생성 알림
            puzzle.ConnectionConfirmed += OnConnectionConfirmed; // 보석 경로 확정으로 버튼 잠금
            puzzle.ConnectionChanged += OnConnectionChanged; // 드래그 중 대표 스킬 잠금
            puzzle.ConnectionCanceled += NotifyChanged; // 보석 연결 취소 후 입력 상태 갱신
            puzzle.TurnPassed += BeginPlayerAction; // 보드 변경 없이 플레이어 턴 소비
            puzzle.EffectsResolved += OnEffectsResolved; // 보석 경로 효과를 공격 대상으로 전달
            puzzle.RainbowSkillActivated += OnRainbowSkillActivated; // 무지개 클릭과 연결에 선택 스킬 실행
            puzzle.PlayerActionCompleted += FinishPlayerAction; // 낙하·보충 후 적 단계로 진입
        } // 전투 입력 구독 끝

        public BattleEncounter Encounter { get; private set; } // 현재 전투의 실제 상태
        public BattleParty Party { get; private set; } // 현재 스킬 쿨타임과 패시브
        public int RainbowClickSkillIndex { get; private set; } // 현재 선택한 무지개 클릭 스킬 순번
        public int RainbowUltimateSkillIndex { get; private set; } // 현재 선택한 무지개 궁극기 순번
        public bool CanSelectRainbowSkills => !puzzle.IsResolving && (Encounter == null // 탐험에서 스킬 선택 허용
            || Encounter.Turns.Phase == BattleTurnPhase.PlayerInput && puzzle.CanAct && puzzle.Connection.Count == 0); // 경로 입력 전 플레이어 턴 확인
        public event Action Changed; // 전투의 입력·턴 상태가 바뀌었음을 화면에 알림
        public event Action<GemEffectKind> GemEffectApplied; // 실제 전투에 적용된 보석 속성 알림

        public void StartBattle(PartySnapshot formation, IReadOnlyList<EnemyData> enemies, decimal? initialHp = null, int? seed = null, IReadOnlyList<TempBuff> buffs = null, bool practice = false) // 새 전투 편성과 첫 연습 보드 설정
        { // 새 전투 준비 시작
            if (puzzle.IsResolving) throw new InvalidOperationException("보드 정리가 끝난 뒤 전투를 시작할 수 있습니다."); // 진행 중인 낙하 보호
            if (enemies == null || enemies.Count < 1 || enemies.Count > BattleEncounter.MaxEnemyCount) throw new ArgumentOutOfRangeException(nameof(enemies)); // 지원하는 1~5명 전투 범위
            var seeds = new BattleEnemySeed[enemies.Count]; // 새 전투의 실제 적 배치
            for (var i = 0; i < seeds.Length; i++) seeds[i] = new BattleEnemySeed(enemies[i]); // 적 스탯과 고정 행동 패턴 구성
            var party = new BattleParty(database, formation); // 새 시도의 스킬 상태 계산
            var nextSeed = seed ?? FreshBoardSeed(); // 명시한 시드 또는 새 난수
            Encounter = null; // 이전 전투 상태 종료
            Party = party; // 보드 준비 후 사용할 새 편성
            entryHp = initialHp; // 방 진입 체력 보존
            pendingEnemies = seeds; // 새 보드 생성 후 사용할 적 배치
            pendingSeed = nextSeed; // 보드 초기화 전에 선택한 난수
            openingBuffs = buffs; // 입장 체크포인트의 임시 강화 보존
            puzzle.Regenerate(nextSeed, practice); // 실제 조우의 시드와 첫 시범 경로 적용
        } // 새 전투 준비 끝

        public void StopBattle() // 개발 예고 보기 또는 다른 화면으로 전환
        { // 전투 정리 시작
            pendingEnemies = null; // 대기 중이던 보드 시작 무효화
            openingBuffs = null; // 닫힌 전투의 효과 참조 해제
            Encounter = null; // 현재 전투 입력 해제
            Party = null; // 스킬 사용 상태 해제
            puzzle.LockTurnInput(); // 외부로 전환한 동안 보드 입력 잠금
            NotifyChanged(); // 화면에 전투 종료 상태 알림
        } // 전투 정리 끝

        public bool TryAdvance() // 턴 넘기기 또는 준비된 적 행동을 한 단계 진행
        { // 턴 진행 시작
            if (Encounter == null) return false; // 활성 전투가 없는 경우 종료
            if (Encounter.Turns.Phase == BattleTurnPhase.PlayerInput && puzzle.CanAct) // 플레이어가 넘길 수 있는 턴인지 확인
            { // 플레이어 입력 종료 시작
                puzzle.PassTurn(); // 보석을 쓰지 않고 실제 턴 소비
                return true; // 적 차례로 전환
            } // 플레이어 입력 종료 끝

            var active = Encounter; // 다음 턴에서 전투가 끝나도 비교할 조우
            var previousHp = active.PlayerHp + active.Player.Shield; // 피해를 받기 전의 체력과 보호막
            if (!active.ExecuteEnemyPhase(puzzle.ApplyEnemyBoardEffect)) return false; // 보드 정리 완료 후에만 실제 적 행동 실행
            var enemyHit = active.PlayerHp + active.Player.Shield < previousHp; // 적 행동에서 적용된 실제 피격 여부
            var beforeStatus = active.PlayerHp; // 다음 턴의 지속 피해 전 메인 체력
            StartPlayerTurn(); // 다음 턴 또는 패배 화면 상태 적용
            if (enemyHit || active.PlayerHp < beforeStatus) GameServices.Audio?.PlayCue(GameSound.Hit); // 체력 또는 보호막을 실제로 잃은 적 행동
            return true; // 적 단계 진행
        } // 턴 진행 끝

        public bool TrySelectTarget(int index) // 현재 턴의 대상 변경
        { // 대상 변경 시작
            if (Encounter == null || !Encounter.TrySelectTarget(index)) return false; // 생존 대상과 현재 단계 검사
            NotifyChanged(); // 선택된 대상 표시 갱신
            return true; // 대상 선택 완료
        } // 대상 변경 끝

        public bool TryUseSkill(int slot) // 현재 파티 대표 스킬 사용
        { // 스킬 입력 연결 시작
            if (Party == null || !Party.TryUse(slot, Encounter, puzzle)) return false; // 사용 제한과 스킬 효과 검증
            GameServices.Audio?.PlayCue(GameSound.Skill); // 성공적으로 발동한 대표 스킬
            NotifyChanged(); // 피해와 쿨타임·승리 화면 갱신
            return true; // 스킬 사용 성공
        } // 스킬 입력 연결 끝

        public bool TrySelectRainbowSkill(bool ultimate, int index) // 클릭 스킬과 궁극기 선택 변경
        { // 무지개 스킬 선택 시작
            var skills = ultimate ? RainbowGemSkills.UltimateSkills : RainbowGemSkills.ClickSkills; // 변경할 종류의 스킬 목록
            if (!CanSelectRainbowSkills || index < 0 || index >= skills.Count) return false; // 입력 상태와 스킬 범위 확인
            if (index == (ultimate ? RainbowUltimateSkillIndex : RainbowClickSkillIndex)) return true; // 같은 선택의 중복 알림 생략
            if (ultimate) RainbowUltimateSkillIndex = index; // 궁극기 선택 저장
            else RainbowClickSkillIndex = index; // 클릭 스킬 선택 저장
            NotifyChanged(); // 화면의 현재 선택과 효과 설명 갱신
            return true; // 스킬 선택 승인
        } // 무지개 스킬 선택 끝

        internal void FinishDebugEdit() // 개발 조정 후 실제 승패와 보드 입력 동기화
        { // 검증 변경 반영 시작
            if (Encounter == null) return; // 이전 전투 입력 제외
            Encounter.FinishImmediateEffects(); // 수정한 체력으로 동일한 즉시 승패 판정
            if (Encounter.Outcome != BattleOutcome.InProgress) puzzle.LockTurnInput(); // 승리·패배가 난 보드 잠금
            NotifyChanged(); // 변경한 실제 수치 표시
        } // 검증 변경 반영 끝

        public void Dispose() // 입력 대상이 사라질 때 이벤트 참조 제거
        { // 전투 입력 구독 해제 시작
            puzzle.BoardChanged -= OnBoardChanged; // 보드 초기화 구독 해제
            puzzle.ConnectionConfirmed -= OnConnectionConfirmed; // 경로 확정 구독 해제
            puzzle.ConnectionChanged -= OnConnectionChanged; // 경로 편집 구독 해제
            puzzle.ConnectionCanceled -= NotifyChanged; // 경로 취소 구독 해제
            puzzle.TurnPassed -= BeginPlayerAction; // 턴 넘기기 구독 해제
            puzzle.EffectsResolved -= OnEffectsResolved; // 경로 효과 구독 해제
            puzzle.RainbowSkillActivated -= OnRainbowSkillActivated; // 무지개 스킬 발동 구독 해제
            puzzle.PlayerActionCompleted -= FinishPlayerAction; // 보드 처리 완료 구독 해제
        } // 전투 입력 구독 해제 끝

        private void OnBoardChanged(Board board) // 보드 생성이 끝난 새 전투의 진입점
        { // 실제 전투 생성 시작
            if (pendingEnemies == null) return; // 기존 전투의 보석 보충과 방해 갱신 제외
            if (puzzle.Seed != pendingSeed) // 퍼즐 초기화가 먼저 만든 기본 시드 확인
            { // 전투 보드 시드 적용 시작
                puzzle.Regenerate(pendingSeed); // 새 전투에 선택한 시드로 보드 교체
                return; // 예약 시드의 보드 생성 알림에서 전투 시작
            } // 전투 보드 시드 적용 끝

            var stats = Party.MainStats; // 편성 패시브를 반영한 메인 능력치
            puzzle.Stats = new CombatStats(stats.PhysicalAttack, stats.MagicAttack, stats.MaxHp); // 실제 연결의 보석 계산 능력치
            Encounter = new BattleEncounter(stats, pendingEnemies, puzzle.MaxGemDelay, new Random(puzzle.Seed), Party.RecoveryMultiplier, entryHp); // 진입 체력과 보드 시드의 전투 상태
            pendingEnemies = null; // 동일 전투의 중복 초기화 방지
            ApplyShopBuffs(); // 첫 턴 시작 보호막과 행동력을 제외한 시도 효과 적용
            StartPlayerTurn(); // 첫 플레이어 턴 시작
        } // 실제 전투 생성 끝

        private void StartPlayerTurn() // 다음 턴의 상태·스킬·보석 입력 준비
        { // 플레이어 턴 열기 시작
            Encounter.StartPlayerTurn(OpenPuzzleInput); // 상태 효과 처리 뒤 보석 입력 열기
            NotifyChanged(); // 턴 또는 시작 단계에서 확정한 승패 표시
        } // 플레이어 턴 열기 끝

        private void OpenPuzzleInput(TurnStartStep step) // 공통 순서의 파티와 퍼즐 처리
        { // 시작 단계 처리 시작
            Party.OnPlayerTurnStart(step); // 모든 대표 스킬 쿨타임 차감
            if (step == TurnStartStep.ApplyPassives && Encounter.Turns.Number == 1) // 첫 턴의 시작 효과만 적용
            { // 시작 효과 적용 시작
                Party.ApplyOpeningPassives(Encounter, puzzle); // 편성의 고유 시작 효과
                ApplyShopBuffs(firstTurn: true); // 패시브 단계에서 더해지는 구매 효과
            } // 시작 효과 적용 끝
            if (step == TurnStartStep.PrepareFever) puzzle.StartTurn(); // 피버·행동력 갱신과 입력 허용
        } // 시작 단계 처리 끝

        private void ApplyShopBuffs(bool firstTurn = false) // 이번 전투의 유효한 임시 강화 적용
        { // 상품 효과 적용 시작
            if (openingBuffs == null) return; // 임시 효과 없는 전투 제외
            var skill = 0; // 같은 종류의 스킬 보너스 합산
            foreach (var buff in openingBuffs) // 이번 도전에 기록된 효과 조회
            { // 개별 상품 효과 시작
                if (buff == null || buff.remainingBattles == 0) continue; // 비었거나 만료한 기록 제외
                var product = ShopRules.GetProduct(buff.buffId); // 저장된 구매 효과에 해당하는 상품
                if (product.Id == null) continue; // 다른 시스템이 정의한 효과 건너뜀
                if (!firstTurn && product.Effect == ShopEffect.Special) puzzle.PlaceOpeningSpecial((GemType)buff.value); // 첫 보드에 해당 보석 추가
                if (!firstTurn && product.Effect == ShopEffect.Skill) skill += buff.value; // 메인 스킬 강화량 모음
                if (firstTurn && product.Effect == ShopEffect.Action) puzzle.ReserveActionPoints(buff.value); // 첫 턴 행동력 추가
                if (firstTurn && product.Effect == ShopEffect.Shield) Encounter.Player.AddShield(Party.MainStats.MaxHp * buff.value / 100m); // 첫 턴 시작 보호막 추가
            } // 개별 상품 효과 끝
            if (skill > 0) Party.BoostMainSkill(skill); // 메인 대표 스킬에 합산 비율 적용
        } // 상품 효과 적용 끝

        private void OnConnectionConfirmed(IReadOnlyList<BoardPosition> path) => BeginPlayerAction(); // 확정 경로로 플레이어 행동 시작

        private void OnConnectionChanged(IReadOnlyList<BoardPosition> path) => NotifyChanged(); // 드래그 중 대표 스킬 가능 여부 갱신

        private void BeginPlayerAction() // 턴을 소비하는 행동의 공통 시작
        { // 플레이어 행동 시작 처리
            if (Encounter != null && Encounter.Turns.BeginPlayerAction()) NotifyChanged(); // 보드 효과와 낙하 중 추가 입력 금지
        } // 플레이어 행동 시작 처리 끝

        private void OnEffectsResolved(EffectSummary summary) // 보석 경로 효과를 전투 대상으로 전달
        { // 보석 효과 적용 시작
            if (Encounter == null) return; // 단독 보드의 효과 건너뜀
            var active = Encounter; // 순차 피해를 받을 실제 조우
            var beforeHp = 0m; // 보석 효과 전 생존 적들의 총 체력
            for (var index = 0; index < active.EnemyCount; index++) beforeHp += active.EnemyHp(index); // 대상 전환을 포함하는 전체 피해 비교
            active.ApplyGemEffects(summary, GemEffectApplied); // 실제 피해와 회복, 지연의 적용 결과 전달
            var afterHp = 0m; // 보석 효과를 전달한 뒤 전체 체력
            for (var index = 0; index < active.EnemyCount; index++) afterHp += active.EnemyHp(index); // 보석 처리 뒤 남아 있는 적 체력
            if (afterHp < beforeHp) GameServices.Audio?.PlayCue(GameSound.Attack); // 적이 실제 피해를 받은 경로 확정의 공격음
            NotifyChanged(); // 즉시 처치와 대상 전환 표시
        } // 보석 효과 적용 끝

        private void OnRainbowSkillActivated(bool ultimate) // 확정된 무지개 보석의 전투 효과 처리
        { // 무지개 스킬 실행 시작
            var active = Encounter; // 효과를 받을 현재 조우
            if (active?.Turns.Phase != BattleTurnPhase.ResolvingPlayer) return; // 확정된 플레이어 행동 단계 확인
            var skill = ultimate ? RainbowGemSkills.UltimateSkills[RainbowUltimateSkillIndex] // 세 보석 연결의 궁극기 선택
                : RainbowGemSkills.ClickSkills[RainbowClickSkillIndex]; // 한 보석 클릭의 일반 스킬 선택
            skill.ApplyTo(active, Party.MainStats); // 메인의 능력치와 선택한 부가 효과 적용
            GameServices.Audio?.PlayCue(GameSound.Skill); // 무지개 스킬 발동 효과음
            NotifyChanged(); // 공격과 부가 효과를 현재 화면에 반영
        } // 무지개 스킬 실행 끝

        private void FinishPlayerAction() // 낙하·보충과 턴 넘기기가 끝난 시점
        { // 플레이어 행동 종료 처리
            var active = Encounter; // 행동을 완료할 현재 전투 상태
            if (active == null || !active.FinishPlayerAction()) return; // 중복 또는 이미 종료한 행동 제외
            NotifyChanged(); // 살아 있는 적 카운트와 다음 단계 갱신
            if (autoEnemyPhase && Encounter == active && active.Turns.Phase == BattleTurnPhase.Enemy) TryAdvance(); // 현재 전투가 계속된다면 적 행동 자동 실행
        } // 플레이어 행동 종료 처리 끝

        private void NotifyChanged() => Changed?.Invoke(); // 전투 상태를 표시하는 화면에 현재 값 알림

        private int FreshBoardSeed() // 직전 보드 시드를 제외한 새 난수 선택
        { // 새 난수 선택 시작
            var seed = UnityEngine.Random.Range(0, BoardSeedCount); // 명시하지 않은 새 보드 시드
            return seed == puzzle.Seed ? (seed + 1) % BoardSeedCount : seed; // 직전 보드와 다른 시드 보장
        } // 새 난수 선택 끝
    } // 전투 관리자 끝
} // 전투 운영 영역 끝
