using Random = System.Random; // 랜덤 스트림 비교
using System.Collections; // Unity 세션 직렬화 테스트의 반환값
using System.Collections.Generic; // 테스트 맵과 상점 슬롯
using NUnit.Framework; // 세션 기록과 난수 검증
using ProjectP.Data; // 세션의 실제 진행 데이터
using ProjectP.Gameplay.Battle; // 전투 승패 상태
using ProjectP.Gameplay.Room; // 맵·재등장·보드의 분리된 난수
using ProjectP.Gameplay.Stage; // 단계별 기록과 전투 재도전
using UnityEngine; // 실제 저장과 같은 세션 직렬화기
using UnityEngine.TestTools; // Unity 전용 테스트 구분

namespace ProjectP.Tests.EditMode // 스테이지 세션 테스트 영역
{ // 세션 검증 시작
    public sealed class SessionProgressTests // 전투 이력·보드 재도전·상점 세션 검증
    { // 검증 클래스 시작
        [Test] // 승리 및 다음 전투에서 서로 다른 보상 식별자 유지
        public void BattleHistory_RetryUsesSameRecordButRespawnUsesNewRecord() // 전투 재시도와 재등장 전투 구분
        { // 전투 기록 검증 시작
            var session = TestSession(); // 적이 다시 등장하는 두 방 세션
            var stage = new StageManager(session); // 세션의 현재 방 상태 관리
            Assert.IsTrue(stage.TryMoveTo(1)); // 처음 적이 있는 방으로 이동
            var firstBattle = stage.CurrentBattle; // 첫 보상에 연결될 전투 기록
            Assert.IsNotNull(firstBattle); // 직전 체력과 전투 번호 생성 확인
            Assert.IsFalse(stage.TryEnterBattle()); // 중복 진입에서 두 번째 기록 생성 방지
            Assert.IsTrue(stage.TryBeginBoardAttempt(out var initialSeed)); // 첫 시도용 새 보드 시드
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 체력 0으로 첫 시도 실패
            Assert.IsTrue(stage.TryRetryBattle()); // 같은 전투를 재시도
            Assert.AreSame(firstBattle, stage.CurrentBattle); // 재도전이 새 보상 기록을 만들지 않음
            Assert.IsTrue(stage.TryBeginBoardAttempt(out var retrySeed)); // 재도전 전용 다른 보드 시드
            Assert.AreNotEqual(initialSeed, retrySeed); // 같은 방의 보드는 새로 생성
            Assert.AreEqual(87, stage.CurrentBattle.entryPlayerHp); // 이전 턴 체력이 아닌 진입 직전 체력
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 44)); // 현재 전투 승리 저장
            Assert.IsTrue(firstBattle.cleared); // 방 전투 기록이 완료 상태
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.Victory, 50)); // 중복 완료 신호 무시
            Assert.AreEqual(44, session.mainCurrentHp); // 처음 성공 결과를 덮어쓰지 않음
            Assert.IsTrue(stage.TryContinueExploration()); // 완료 후 방 이동 가능
            Assert.IsTrue(stage.TryMoveTo(0)); // 입구로 되돌아가기
            Assert.IsTrue(stage.TryMoveTo(1)); // 빈 방 재입장으로 새 적 등장
            Assert.AreEqual(2, session.battleRecords.Count); // 독립된 두 전투 기록
            Assert.AreEqual(2, stage.CurrentBattle.number); // 방 내에서 증가한 새 전투 번호
            Assert.IsTrue(stage.CurrentBattle.respawned); // 재등장 보상에 쓰는 식별자
            Assert.IsTrue(firstBattle.cleared); // 새 전투가 첫 완료 기록을 유지
            Assert.AreEqual(44, stage.CurrentBattle.entryPlayerHp); // 새 조우 당시 HP 기록
        } // 전투 기록 검증 끝

        [Test] // 다음 방의 생성과 재등장이 보드 사용량과 독립인지 검사
        public void RunRandom_SeparatesMapRespawnAndUniqueBoardAttempts() // 같은 도전의 세 가지 난수 흐름
        { // 분리 난수 검증 시작
            const int seed = 71; // 같은 도전을 재현하는 기본 시드
            var layout = RunRandom.MapSeed(seed); // 맵 배치에 쓰는 파생 시드
            var respawn = RunRandom.RespawnSeed(seed, 2, 3); // 같은 방의 세 번째 재입장 판정 시드
            var attempts = new HashSet<int>(); // 여러 차례 재도전의 보드 시드 저장
            for (var i = 1; i <= 100; i++) attempts.Add(RunRandom.BoardSeed(seed, 2, 1, i)); // 한 전투의 재시도를 여러 번 수행
            Assert.AreEqual(100, attempts.Count); // 같은 전투의 재시도마다 보드 시드 구분
            Assert.AreEqual(layout, RunRandom.MapSeed(seed)); // 보드 재시도 수와 맵 배치 독립
            Assert.AreEqual(respawn, RunRandom.RespawnSeed(seed, 2, 3)); // 보드 재시도 수와 적 재등장 독립
            Assert.AreNotEqual(RunRandom.BoardSeed(seed, 2, 1, 1), RunRandom.BoardSeed(seed, 2, 2, 1)); // 같은 방의 다른 적 조우 구분
            Assert.AreNotEqual(new Random(layout).Next(), new Random(respawn).Next()); // 맵과 재등장의 다른 난수 초기값
        } // 분리 난수 검증 끝

        [UnityTest] // 실제 JsonUtility의 저장 형태 검사
        public IEnumerator SaveSnapshot_PreservesSessionDataWithoutReplayingRoomEntry() // 상점·맵·체력과 현재 전투 준비 상태 복원
        { // 세션 직렬화 검증 시작
            var session = TestSession(); // 미리 생성한 방과 영구 세션 데이터
            session.tempBuffs.Add(new TempBuff { buffId = "BUFF_A", value = 5, remainingBattles = 2 }); // 이어갈 스테이지 임시 강화
            session.shopStates.Add(new RoomShopProgress // 구매한 방 상점의 상태
            { // 상점 기록 시작
                roomId = 0, // 이 상점의 방 번호
                refreshUsed = true, // 같은 방에서 1회 갱신 사용
                offers = new List<RoomShopOffer> { new RoomShopOffer { itemId = "ITEM_A", price = 100, purchased = true } } // 구매된 상품 가격과 판매 상태
            }); // 상점 기록 끝
            var stage = new StageManager(session); // 실제 방 입장 전 세션 상태
            Assert.IsTrue(stage.TryMoveTo(1)); // 전투가 있는 현재 방에 들어감
            Assert.IsTrue(stage.TryBeginBoardAttempt(out var seed)); // 저장 직전 첫 전투 시도의 보드
            var original = new SaveData { hasSuspendedSession = true, suspendedSession = session }; // 실제 저장 형식의 중단 세션
            var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(original)).suspendedSession; // 메모리에서 Unity 저장 데이터를 다시 읽음
            var resumed = new StageManager(restored); // 같은 방 복원과 세션 상태 유지
            Assert.AreEqual(71, restored.runSeed); // 원본 도전 시드 보관
            CollectionAssert.AreEqual(new[] { 0, 1 }, restored.visitedPath); // 되살아난 이전 방문 경로
            CollectionAssert.AreEqual(new[] { "EN001" }, resumed.Rooms.Current.enemyIds); // 확정한 같은 방의 적 배치
            Assert.AreEqual(0, resumed.Rooms.Current.respawnRollCount); // 이어하기에서 재등장 판정을 다시 하지 않음
            Assert.AreEqual(87, restored.mainCurrentHp); // 전투 진입 직전의 메인 체력
            Assert.AreEqual("CH001", restored.party.main.characterId); // 실제 편성 사본 보관
            Assert.AreEqual(35, restored.tempCurrency); // 세션 임시 재화 유지
            Assert.AreEqual(2, restored.tempBuffs[0].remainingBattles); // 임시 강화와 남은 전투 유지
            Assert.IsTrue(restored.shopStates[0].refreshUsed); // 상점 갱신 결과 유지
            Assert.IsTrue(restored.shopStates[0].offers[0].purchased); // 판매된 상품 상태 유지
            Assert.IsTrue(resumed.TryBeginBoardAttempt(out var resumedSeed)); // 이어한 전투에는 새 보드 시드
            Assert.AreNotEqual(seed, resumedSeed); // 이어하기에서 사용 중이던 보드 재사용 방지
            Assert.AreEqual(1, restored.battleRecords.Count); // 같은 조우의 기록을 추가 생성하지 않음
            Assert.AreEqual(2, resumed.CurrentBattle.boardAttempts); // 이어하기가 새 보드 시도임을 기록
            yield break; // 저장 파일을 건드리지 않는 직렬화 검증 종료
        } // 세션 직렬화 검증 끝

        private static SessionData TestSession() // 재등장과 재도전 테스트에 공통인 두 방 세션
        { // 테스트 세션 만들기 시작
            return new SessionData // 방과 플레이어 값 사본
            { // 세션 초기값 시작
                stageId = "STAGE_TEST", // 테스트 스테이지 이름
                runSeed = 71, // 맵과 보드 난수 파생 시드
                mainCurrentHp = 87, // 입장 직전 메인 체력
                tempCurrency = 35, // 보존할 임시 재화
                party = new PartySnapshot { main = new CharacterSnapshot { characterId = "CH001", maxHp = 100 } }, // 보존할 편성 사본
                map = new StageMap // 입구와 연결 전투 방
                { // 지도 기본값 시작
                    respawnChance = 1f, // 테스트에서 확정 재등장
                    rooms = new List<RoomData> // 입구 0과 적의 방 1
                    { // 방 배열 시작
                        new RoomData { roomId = 0, roomType = RoomType.Empty, connectedRoomIds = new List<int> { 1 } }, // 돌아갈 수 있는 입구
                        new RoomData { roomId = 1, roomType = RoomType.Battle, enemyIds = new List<string> { "EN001" }, connectedRoomIds = new List<int> { 0 } } // 기록할 전투 발생 방
                    } // 방 배열 끝
                } // 지도 기본값 끝
            }; // 세션 초기값 끝
        } // 테스트 세션 만들기 끝
    } // 검증 클래스 끝
} // 세션 검증 끝
