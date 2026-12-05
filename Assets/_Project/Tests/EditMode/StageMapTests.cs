using System; // 시드 재현과 독립 난수 검증
using System.Collections.Generic; // 맵 방문과 노드 후보 순회
using System.Linq; // 방 그래프의 구조 비교
using NUnit.Framework; // 탐험 규칙 검증
using ProjectP.Data; // 스테이지 룸 정의와 세션
using ProjectP.Gameplay.Battle; // 전투의 최종 결과
using ProjectP.Gameplay.Room; // 무작위 맵 생성
using ProjectP.Gameplay.Stage; // 이동과 전투 상태 연동

namespace ProjectP.Tests.EditMode // 랜덤 스테이지 규칙 검증
{ // 탐험 규칙 테스트 시작
    public sealed class StageMapTests // 전체 방 수, 연결, 재등장 검증
    { // 스테이지 맵 테스트 시작
        private static readonly StageRoomDefinition[] Pool = // 프로토타입 방 풀
        { // 방 후보 구성 시작
            new StageRoomDefinition(RoomType.Battle, 50, "GROUP_001", new[] { "EN001" }), // 일반 전투 후보
            new StageRoomDefinition(RoomType.Event, 20), // 이벤트 후보
            new StageRoomDefinition(RoomType.Shop, 15), // 상점 후보
            new StageRoomDefinition(RoomType.Recovery, 15) // 회복 후보
        }; // 방 후보 구성 끝

        [Test] // 무작위 그래프의 구조 검증
        public void GeneratedMap_AllRoomsConnectedVisibleAndBounded() // 미방문 방까지 포함한 6~8개와 최대 3연결
        { // 생성 구조 검사 시작
            for (var seed = 0; seed < 80; seed++) // 다양한 시드의 맵 검사
            { // 개별 맵 연결 검사 시작
                var map = StageMapGenerator.Generate(seed, 6, 8, Pool, 0.25f); // 유효한 실제 맵 생성
                Assert.That(map.rooms.Count, Is.InRange(6, 8)); // 입구와 전체 미방문 방 포함
                Assert.AreEqual(RoomType.Empty, map.rooms[0].VisibleType); // 안전한 첫 입구
                Assert.Contains(map.goalRoomId, Reachable(map)); // 입구부터 목표 후보까지 경로 존재
                Assert.AreEqual(map.rooms.Count, Reachable(map).Count); // 끊어진 방 없는 양방향 맵
                Assert.AreEqual(map.rooms.Count, map.rooms.Select(room => (room.x, room.y)).Distinct().Count()); // 같은 지도 좌표에 방 중복 없음
                Assert.IsTrue(map.rooms.Any(room => room.IsBattle)); // 진행할 수 있는 전투 방 최소 한 곳
                foreach (var room in map.rooms) // 방마다 연결 수와 좌표 검증
                { // 방별 링크 검사 시작
                    Assert.That(room.connectedRoomIds.Count, Is.InRange(1, 3)); // 방당 연결 3개 제한
                    foreach (var target in room.connectedRoomIds) // 연결된 각 방 조회
                    { // 왕복 연결 검사 시작
                        var neighbor = map.rooms[target]; // 바로 연결된 상대 방
                        Assert.Contains(room.roomId, neighbor.connectedRoomIds); // 뒤로 돌아갈 수 있는 링크
                        Assert.AreEqual(1, Math.Abs(room.x - neighbor.x) + Math.Abs(room.y - neighbor.y)); // 상하좌우로 인접한 링크
                    } // 왕복 연결 검사 끝
                } // 방별 링크 검사 끝
            } // 개별 맵 연결 검사 끝
        } // 생성 구조 검사 끝

        [Test] // 맵 시드와 챕터 보스 배치 검증
        public void BossAndRoomPlacement_RepeatsForSameSeedButChangesAcrossSeeds() // 재현할 수 있는 무작위 시작 및 보스 끝방
        { // 보스 배치 검사 시작
            var boss = new StageRoomDefinition(RoomType.Boss, 1, "GROUP_BOSS", new[] { "EN003" }); // 지정한 보스 방 후보
            var first = StageMapGenerator.Generate(18, 6, 8, Pool, 0.25f, boss); // 원본 보스 스테이지
            var same = StageMapGenerator.Generate(18, 6, 8, Pool, 0.25f, boss); // 같은 시드 재현
            var other = StageMapGenerator.Generate(19, 6, 8, Pool, 0.25f, boss); // 새 도전 시드의 다른 맵
            CollectionAssert.AreEqual(Signature(first), Signature(same)); // 시드별 연결과 방 종류 재현
            CollectionAssert.AreNotEqual(Signature(first), Signature(other)); // 다른 시드로 연결 또는 구성 변화
            Assert.AreEqual(1, first.rooms.Count(room => room.roomType == RoomType.Boss)); // 보스 방은 한 개
            Assert.AreEqual(RoomType.Boss, first.rooms[first.goalRoomId].roomType); // 보스를 실제 목표 후보에 배치
            Assert.AreEqual(1, first.rooms[first.goalRoomId].connectedRoomIds.Count); // 후보 중 막다른 끝방에 배치
        } // 보스 배치 검사 끝

        [TestCase(0f, false)] // 재등장 확률이 0인 방
        [TestCase(1f, true)] // 재등장 확률이 100%인 방
        public void ClearedRoom_ReturnsEmptyAndRollsOnlyWhenReentered(float chance, bool respawn) // 빈 방 재진입과 패배 재시도 구분
        { // 재등장 검사 시작
            var session = new SessionData { mainCurrentHp = 100, runSeed = 7, map = ConnectedFixture(chance) }; // 세 방의 고정 테스트 세션
            var stage = new StageManager(session); // 실제 탐험 진입점
            Assert.IsFalse(stage.TryMoveTo(2)); // 연결되지 않은 방 직접 이동 차단
            Assert.IsTrue(stage.TryMoveTo(1)); // 연결된 일반 전투 방에 입장
            Assert.AreEqual(GameplayStateType.Battle, stage.State); // 일반 전투 시작
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 80)); // 최초 방문 전투 클리어
            Assert.AreEqual(RoomType.Empty, session.map.rooms[1].VisibleType); // 클리어한 방이 빈 방으로 변경
            Assert.AreEqual(0, session.map.rooms[1].respawnRollCount); // 전투 직후 재등장 판정 없음
            Assert.IsTrue(stage.TryContinueExploration()); // 방 이동 다시 가능
            Assert.IsTrue(stage.TryMoveTo(0)); // 연결된 입구로 되돌아가기
            Assert.IsTrue(stage.TryMoveTo(1)); // 빈 전투 방에 다시 입장
            Assert.AreEqual(1, session.map.rooms[1].respawnRollCount); // 빈 방 재입장당 판정 한 번
            Assert.AreEqual(respawn, session.map.rooms[1].isRespawnedBattle); // 판정 결과를 방 상태에 저장
            Assert.AreEqual(respawn ? GameplayStateType.Battle : GameplayStateType.Exploration, stage.State); // 재등장 결과에 맞는 상태 전환
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 1 }, session.visitedPath); // 유효한 이동만 방문 경로에 추가
            if (!respawn) return; // 빈 방 판정은 여기서 검증 완료
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 재등장 전투 중 패배
            Assert.IsTrue(stage.TryRetryBattle()); // 새 이동 없이 현재 전투 재도전
            Assert.AreEqual(1, session.map.rooms[1].respawnRollCount); // 재도전 시 기존 등장 그대로 유지
        } // 재등장 검사 끝

        [Test] // 재화와 무관한 상점 방문 및 첫 진열 검증
        public void Shop_OpensWithNoCurrencyAndCreatesFourDistinctOffers() // 일반 이동에서 네 상품이 있는 상점 진입
        { // 상점 진입 검증 시작
            var map = ConnectedFixture(0f); // 재현할 양방향 통로
            map.rooms[1].roomType = RoomType.Shop; // 입구 바로 다음 방에 상점 배치
            map.rooms[1].shopId = "PROTO_SHOP_01"; // 기획서의 프로토타입 상품 풀
            var session = new SessionData { map = map, runSeed = 7, tempCurrency = 0 }; // 재화가 없는 진행
            var stage = new StageManager(session); // 실제 씬과 같은 상태 관리자
            Assert.IsTrue(stage.TryMoveTo(1)); // 잔액 검사 없는 상점 입장
            Assert.AreEqual(GameplayStateType.Shop, stage.State); // 상점 UI 표시를 위한 상태 전환
            var offers = session.shopStates.Single().offers; // 이번 방에 보존된 상품
            Assert.AreEqual(4, offers.Select(offer => offer.itemId).Distinct().Count()); // 중복 없는 네 상품
            Assert.IsTrue(offers.All(offer => offer.price >= 80 && offer.price <= 150)); // 기획의 진열 가격 범위
            Assert.AreEqual(0, session.tempCurrency); // 조회에 따른 재화 차감 방지
        } // 상점 진입 검증 끝

        [Test] // 구입과 갱신의 정합성 및 실패 복원 검증
        public void Shop_FailedWritesRollBackAndSuccessfulSlotsStaySold() // 재화와 효과와 진열의 원자적 변경 확인
        { // 상점 거래 검사 시작
            var map = ConnectedFixture(0f); // 재현 가능한 방 배치
            map.rooms[1].roomType = RoomType.Shop; // 거래용 상점
            var session = new SessionData { map = map, runSeed = 7, mainCurrentHp = 50, tempCurrency = 350 }; // 구입과 갱신에 충분한 초기값
            var stage = new StageManager(session); // 실제 거래 진입점
            Assert.IsTrue(stage.TryMoveTo(1)); // 정식 탐험에서 상점 열기
            var offer = stage.CurrentShop.offers[0]; // 첫 상품의 기존 판매 상태
            Assert.Throws<InvalidOperationException>(() => stage.TryBuyShopOffer(0, 100, _ => throw new InvalidOperationException())); // 체크포인트 쓰기 실패 재현
            Assert.AreEqual((50, 350, 0, false), (session.mainCurrentHp, session.tempCurrency, session.tempBuffs.Count, offer.purchased)); // 실패 후 모든 거래 정보 원복
            Assert.AreEqual(GameplayStateType.Shop, stage.State); // 실패 뒤 계속 열린 상점
            Assert.IsTrue(stage.TryBuyShopOffer(0, 100, _ => Assert.IsTrue(offer.purchased))); // 판매 처리와 같은 저장 경계 확인
            Assert.IsTrue(stage.TryMoveTo(0)); // 구매 후 탐험으로 입구 복귀
            Assert.IsTrue(stage.TryMoveTo(1)); // 같은 방의 진열 재사용
            Assert.IsFalse(stage.TryBuyShopOffer(0, 100, _ => Assert.Fail())); // 구매 완료 슬롯의 가격 재차감 금지
            var previous = stage.CurrentShop.offers; // 갱신 전 목록
            Assert.Throws<InvalidOperationException>(() => stage.TryRefreshShop(_ => throw new InvalidOperationException())); // 갱신 저장 실패 재현
            Assert.AreSame(previous, stage.CurrentShop.offers); // 실패한 진열 원복
            Assert.AreEqual(350 - offer.price, session.tempCurrency); // 실패한 갱신 비용 미차감
            Assert.IsTrue(stage.TryRefreshShop(_ => Assert.IsTrue(stage.CurrentShop.refreshUsed))); // 갱신과 사용 여부를 같은 저장으로 확정
            Assert.AreEqual(350 - offer.price - 50, session.tempCurrency); // 첫 갱신 비용만 차감
            Assert.AreSame(offer, stage.CurrentShop.offers[0]); // 판매 완료 상품과 위치 유지
            Assert.IsFalse(stage.TryRefreshShop(_ => Assert.Fail())); // 두 번째 갱신과 저장 차단
        } // 상점 거래 검사 끝

        [Test] // 이벤트 방에 입장할 때 같은 씬의 상태 전환 검증
        public void EventRoom_UsesItsOwnGameplayState() // 연결된 사건 방을 이동 상태로 건너뛰지 않는지 확인
        { // 사건 방 진입 검사 시작
            var map = ConnectedFixture(0f); // 입구에서 이어진 고정 방
            map.rooms[1].roomType = RoomType.Event; // 실제 이동 가능한 사건 방
            map.rooms[1].eventId = "PROTO_EVENT_01"; // 카탈로그의 사건 식별자
            var stage = new StageManager(new SessionData { map = map }); // 게임을 실행하는 동일한 상태 모델
            Assert.IsTrue(stage.TryMoveTo(1)); // 실제 연결을 거친 방 이동
            Assert.AreEqual(GameplayStateType.Event, stage.State); // 같은 씬의 사건 선택 상태
        } // 사건 방 진입 검사 끝

        [Test] // 회복 방의 공통 패널 진입
        public void RecoveryRoom_OpensRecovery() => AssertRoomInteraction(RoomType.Recovery, GameplayStateType.Recovery); // 같은 씬의 회복 상태 확인

        [Test] // 스토리 방의 공통 패널 진입
        public void StoryRoom_OpensStory() => AssertRoomInteraction(RoomType.Story, GameplayStateType.Story); // 같은 씬의 스토리 상태 확인

        [Test] // 보스 방에서 Gameplay의 보스 전투 상태 진입
        public void BossRoom_OpensBossCombatAndRetriesInTheSameState() // 보스의 조우와 재도전 검증
        { // 보스 상태 검사 시작
            var map = ConnectedFixture(0f); // 연결이 고정된 검증 지도
            map.rooms[1].roomType = RoomType.Boss; // 입구 옆에 둔 보스 방
            var stage = new StageManager(new SessionData { map = map, mainCurrentHp = 120 }); // 현재 체력을 가진 도전
            Assert.IsTrue(stage.TryMoveTo(1)); // 실제 연결을 따라 보스 방 진입
            Assert.AreEqual(GameplayStateType.Boss, stage.State); // 별도 씬 없이 보스 전투 진행
            Assert.IsTrue(stage.TryBeginBoardAttempt(out var first)); // 보스 전투의 보드 시드 준비
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 현재 보스 조우에서 패배
            Assert.IsTrue(stage.TryRetryBattle()); // 같은 방의 전투를 다시 시작
            Assert.AreEqual(GameplayStateType.Boss, stage.State); // 재도전에서 보스 전투 종류 유지
            Assert.IsTrue(stage.TryBeginBoardAttempt(out var retry)); // 재도전의 새 보드 시드 준비
            Assert.AreNotEqual(first, retry); // 같은 조우에 새 보드 사용
            Assert.AreEqual(1, stage.CurrentBattle.number); // 같은 보스 조우로 재도전
        } // 보스 상태 검사 끝

        private static void AssertRoomInteraction(RoomType roomType, GameplayStateType state) // 탐험에서 방 상호작용 전환 검사
        { // 방 유형 검사 시작
            var map = ConnectedFixture(0f); // 연결이 확정된 스테이지 지도
            map.rooms[1].roomType = roomType; // 검증하려는 첫 방 유형
            var stage = new StageManager(new SessionData { map = map }); // 실제 도전과 같은 상태 관리
            Assert.IsTrue(stage.TryMoveTo(1)); // 연결된 방으로 실제 이동
            Assert.AreEqual(state, stage.State); // 공통 화면에서 기대한 방 상태
        } // 방 유형 검사 끝

        private static List<int> Reachable(StageMap map) // 입구에서 방문 가능한 모든 방 탐색
        { // 연결 범위 조회 시작
            var visited = new List<int> { 0 }; // 입구 방문 표시
            for (var i = 0; i < visited.Count; i++) // 연결된 방을 발견 순서대로 조회
            { // 다음 연결된 방 탐색 시작
                foreach (var room in map.rooms[visited[i]].connectedRoomIds) // 현재 방의 모든 길 확인
                { // 이웃 확인 시작
                    if (!visited.Contains(room)) visited.Add(room); // 새 방은 탐색 대기열에 추가
                } // 이웃 확인 끝
            } // 다음 연결된 방 탐색 끝
            return visited; // 입구에서 도달한 전체 방
        } // 연결 범위 조회 끝

        private static IEnumerable<string> Signature(StageMap map) => map.rooms.Select(room => $"{room.roomType},{room.x},{room.y}:{string.Join(",", room.connectedRoomIds)}"); // 좌표·종류·링크의 시드별 비교값

        private static StageMap ConnectedFixture(float chance) // 입구·전투·이벤트 순서의 연결 예제
        { // 이동 검증용 맵 조립 시작
            return new StageMap // 별도 에셋이 필요 없는 고정 결과
            { // 테스트 맵 값 시작
                respawnChance = chance, // 방 재방문 확률을 테스트에서 제어
                rooms = new List<RoomData> // 연결된 세 방
                { // 연결 방 값 시작
                    new RoomData { roomId = 0, roomType = RoomType.Empty, connectedRoomIds = new List<int> { 1 } }, // 연결 하나인 입구 방
                    new RoomData { roomId = 1, roomType = RoomType.Battle, connectedRoomIds = new List<int> { 0, 2 } }, // 양쪽으로 통하는 전투 방
                    new RoomData { roomId = 2, roomType = RoomType.Event, connectedRoomIds = new List<int> { 1 } } // 직접 입장할 수 없는 다음 방
                } // 연결 방 값 끝
            }; // 테스트 맵 값 끝
        } // 이동 검증용 맵 조립 끝
    } // 스테이지 맵 테스트 끝
} // 탐험 규칙 테스트 끝
