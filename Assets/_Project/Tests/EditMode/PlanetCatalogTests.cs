using System.Collections.Generic; // 배경 이미지 중복 검사
using System.Linq; // 캠페인과 행성의 스테이지 식별자 검사
using NUnit.Framework; // 스테이지 진입과 정산 결과 검사
using ProjectP.Data; // 행성·편성·저장 원본
using ProjectP.Gameplay.Battle; // 전투 승리 결과
using ProjectP.Gameplay.Stage; // 실제 맵 진입과 정산 흐름
using UnityEditor; // 저장된 데이터 에셋 조회
using UnityEngine; // 선택 카드와 스테이지의 스프라이트 참조

namespace ProjectP.Tests.EditMode // 행성 카탈로그 검사 영역
{ // 행성 카탈로그 검사 시작
    public sealed class PlanetCatalogTests // 캠페인 호환성과 행성 플레이 검증
    { // 행성 테스트 시작
        [Test] // 등록된 모든 행성 스테이지의 새 도전 검증
        public void Planets_RegisterEightyReachableStagesOutsideTheCampaign() // 식별자 고유성과 실제 목표 전투 확인
        { // 카탈로그 확인 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 빌드에서 쓰는 정식 카탈로그
            var save = CreateNewSave(database); // 첫 챕터의 시작 편성 데이터
            Assert.AreEqual(25, database.Stages.Count); // 기존 캠페인 스테이지 수
            Assert.AreEqual(8, database.Planets.Count); // 선택할 행성 수
            var ids = database.Stages.Select(stage => stage.Id).ToHashSet(); // 캠페인과 다른 스테이지 식별자 검사
            var planetIds = database.Planets.Select(planet => planet.Id).ToHashSet(); // 행성 간 고유 식별자 검사
            var sprites = new HashSet<Sprite>(); // 행성 초상과 전투 배경의 고유 이미지 검사
            Assert.AreEqual(database.Planets.Count, planetIds.Count); // 중복 없는 행성 등록 확인
            foreach (var planet in database.Planets) // 각 행성의 순서와 소속 확인
            { // 행성별 데이터 검사 시작
                Assert.IsNotEmpty(planet.DisplayName); // 선택 화면에 표시할 이름 확인
                Assert.IsTrue(planet.Portrait != null && sprites.Add(planet.Portrait), planet.Id); // 행성 대표 그림과 고유 참조 확인
                Assert.AreEqual(10, planet.Stages.Count, planet.Id); // 행성당 플레이 가능한 스테이지 수
                for (var index = 0; index < planet.Stages.Count; index++) // 모든 행성 스테이지 도전 준비
                { // 개별 행성 스테이지 검사 시작
                    var stage = planet.Stages[index]; // 행성 목록에서 고른 스테이지 정의
                    Assert.IsTrue(ids.Add(stage.Id), stage.Id); // 캠페인과 행성 간 고유 식별자 확인
                    Assert.AreEqual(planet.Id, stage.PlanetId); // 실제 소속 행성 확인
                    Assert.AreEqual(index + 1, stage.StageIndexInPlanet); // 표시 순서와 데이터 순번 일치
                    Assert.AreEqual(0, stage.ChapterNumber); // 기존 챕터 진행과 분리된 번호
                    Assert.IsNull(stage.BossRoom); // 일반 목표 전투 사용 확인
                    Assert.IsTrue(stage.BattleBackground != null && sprites.Add(stage.BattleBackground), stage.Id); // 스테이지 배경과 고유 참조 확인
                    Assert.AreSame(stage, database.GetStage(stage.Id)); // 새 도전과 저장 재개에서 같은 에셋 조회
                    Assert.IsTrue(StageEntry.TryCreate(database, save, stage.Id, out var session, out var error), error); // 첫 챕터에서 실제 새 도전 준비
                    var goal = session.map.rooms[session.map.goalRoomId]; // 생성 맵의 목표 방 조회
                    Assert.IsTrue(goal.IsBattle && goal.roomType != RoomType.Boss && goal.enemyIds.Count > 0, stage.Id); // 처치 후 종료 가능한 일반 목표 전투
                    Assert.IsTrue(goal.enemyIds.All(id => database.GetEnemy(id) != null), stage.Id); // 목표 방에 등록된 기존 적 데이터 확인
                } // 개별 행성 스테이지 검사 끝
            } // 행성별 데이터 검사 끝
            Assert.AreEqual(105, ids.Count); // 서로 다른 캠페인과 행성 스테이지 합계
            Assert.AreEqual(88, sprites.Count); // 행성 대표 이미지와 배경의 고유 참조 합계
            Assert.IsFalse(StageEntry.IsUnlocked(database.GetStage("STAGE_CH02_01"), save)); // 기존 캠페인의 챕터 잠금 유지
        } // 카탈로그 확인 끝

        [Test] // 목표 방 승리 이후 성장 보상과 저장 기록 검증
        public void PlanetClear_RecordsItsOwnStageAndKeepsCampaignProgress() // 일반 목표 전투 종료와 기존 진행도 유지
        { // 행성 완료 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실제 보상 데이터와 스테이지 목록
            var save = CreateNewSave(database); // 정산할 캐릭터 네 명과 캠페인 진행
            save.clearedStageIds.Add("STAGE_PROTO_01"); // 보존할 기존 캠페인 완료 기록
            var definition = database.Planets[0].Stages[4]; // 캠페인 보스 순번과 같은 행성 스테이지
            Assert.IsTrue(StageEntry.TryCreate(database, save, definition.Id, out var session, out var error), error); // 정상 편성으로 행성 도전 준비
            var goal = session.map.rooms[session.map.goalRoomId]; // 생성 맵에 기록한 목표 전투 방
            session.currentRoomIndex = goal.connectedRoomIds[0]; // 목표 방 직전의 저장 위치 예시
            save.hasSuspendedSession = true; // 실제 정산 전 이어하기 표시 예시
            save.suspendedSession = session; // 목표 방 직전 도전 저장 예시
            var stage = new StageManager(session, database.GetStage(session.stageId), id => database.GetReward(id)?.Values); // 저장 식별자를 재조회한 상태 관리자
            Assert.IsTrue(stage.TryMoveTo(goal.roomId)); // 정상 연결로 목표 방 진입
            Assert.AreEqual(GameplayStateType.Battle, stage.State); // 실제 일반 전투 패널 상태
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, session.mainCurrentHp)); // 목표 방 전투 승리 처리
            Assert.That(stage.CurrentBattle.grantedRunCurrency, Is.GreaterThan(0)); // 일반 조우의 임시 재화 보상 확인
            Assert.IsTrue(stage.CanCompleteStage); // 목표 방 승리의 완료 조건 확인
            Assert.IsTrue(stage.TrySettleStage(save, candidate => Assert.AreSame(save, candidate))); // 새 행성 완료와 영구 보상 확정
            Assert.AreEqual(GameplayStateType.Cleared, stage.State); // 행성 스테이지 완료 상태
            CollectionAssert.AreEquivalent(new[] { "STAGE_PROTO_01", definition.Id }, save.clearedStageIds); // 기존 캠페인과 행성의 완료 기록
            Assert.AreEqual(1, save.currentChapter); // 챕터 해금 상태 유지
            Assert.IsFalse(save.hasSuspendedSession); // 완료 후 이어하기 기록 해제
            Assert.That(save.permanentCurrency, Is.GreaterThan(0)); // 행성의 영구 성장 재화 확인
        } // 행성 완료 검사 끝

        private static SaveData CreateNewSave(GameDatabase database) // 게임과 같은 시작 편성 구성
        { // 시작 저장 데이터 준비
            var save = new SaveData { currentChapter = 1 }; // 첫 챕터 진행 값
            CharacterRoster.AddStartingCharacters(save, database.Characters); // 등록된 시작 캐릭터 성장 데이터
            save.hubPartyIds.AddRange(new[] { "CH001", "CH006", "CH009", "CH013" }); // 검증에 사용할 기본 편성
            return save; // 씬 로딩 없이 사용할 시작 진행 값
        } // 시작 저장 데이터 준비 끝
    } // 행성 테스트 끝
} // 행성 카탈로그 검사 끝
