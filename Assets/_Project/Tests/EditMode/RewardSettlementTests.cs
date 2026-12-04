using System; // 저장 실패를 재현하는 예외
using System.Collections.Generic; // 조우 기록과 편성 검증용 목록
using NUnit.Framework; // 실제 정산 수치와 중복 처리 확인
using ProjectP.Data; // 보상과 영구 성장·스테이지 세션
using ProjectP.Gameplay.Battle; // 패배와 승리 결과
using ProjectP.Gameplay.Stage; // 전투 보상과 스테이지 정산 진입점

namespace ProjectP.Tests.EditMode // 보상 정산 테스트 영역
{ // 보상 검증 시작
    public sealed class RewardSettlementTests // 방 재등장과 최초 클리어 중복 방지 검증
    { // 정산 테스트 클래스 시작
        [TestCase(RoomType.Battle, false, 30)] // 최초 일반 전투
        [TestCase(RoomType.Battle, true, 15)] // 재등장 일반 전투
        [TestCase(RoomType.EliteBattle, false, 70)] // 최초 정예 전투
        [TestCase(RoomType.EliteBattle, true, 35)] // 재등장 정예 전투
        [TestCase(RoomType.Boss, false, 0)] // 보스는 스테이지 정산으로 지급
        public void BattleReward_PaysOnceForTheCurrentEncounter(RoomType type, bool respawned, int expected) // 방 결과와 수치 보상 확인
        { // 전투 보상 검증 시작
            var stage = PrepareStage(type, respawned); // 실제 기록을 만드는 전투 방 세션
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Defeat, 0)); // 먼저 실패한 시도
            Assert.AreEqual(5, stage.Session.tempCurrency); // 패배 보상 없음
            Assert.IsFalse(stage.CurrentBattle.rewardClaimed); // 이전 시도는 지급 기록 없음
            Assert.IsTrue(stage.TryRetryBattle()); // 같은 조우로 재도전
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 64)); // 실제 승리 후 보상 지급
            Assert.AreEqual(5 + expected, stage.Session.tempCurrency); // 기획서에 지정한 방별 수치 적용
            Assert.AreEqual(expected, stage.CurrentBattle.grantedRunCurrency); // 이번 조우의 화면 표시 지급량
            Assert.IsTrue(stage.CurrentBattle.rewardClaimed); // 같은 조우의 지급 확정
            Assert.IsFalse(stage.TryFinishBattle(BattleOutcome.Victory, 64)); // 같은 결과 반복 호출 차단
            Assert.AreEqual(5 + expected, stage.Session.tempCurrency); // 중복 적립 방지
        } // 전투 보상 검증 끝

        [Test] // 구성 에셋의 수치와 임시 강화 권한 검증
        public void CustomBattleReward_HalvesAllNumericAmountsAndKeepsIntegerDuration() // 재등장 보상의 수치와 지속 조건
        { // 사용자 지정 보상 검증 시작
            var reward = new RewardValues(31, 21, 9, 0, new TempBuff { buffId = "BUFF_TEST", value = 5, remainingBattles = 2 }); // 정수 수치와 지속 전투가 있는 지급 설정
            var stage = PrepareStage(RoomType.Battle, true, reward); // 재등장 전투의 실제 보상 정의
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 64)); // 확정 전투에서 설정 보상 수령
            Assert.AreEqual(20, stage.Session.tempCurrency); // 기존 재화 5와 RunCurrency 절반 15
            Assert.AreEqual(10, stage.Session.pendingExperience); // 경험치 절반과 스테이지 종료 전 대기
            Assert.AreEqual(4, stage.Session.pendingGrowthCurrency); // 영구 재화 절반과 스테이지 종료 전 대기
            Assert.AreEqual(2, stage.Session.tempBuffs[0].value); // 임시 강화 효과량의 정수 절반
            Assert.AreEqual(2, stage.Session.tempBuffs[0].remainingBattles); // 강화 지속 기간은 데이터대로 유지
            Assert.AreEqual(5, reward.Buff.value); // 원본 임시 강화 데이터 보존
        } // 사용자 지정 보상 검증 끝

        [Test] // 최초와 반복 클리어의 실제 영구 성장 검증
        public void StageClear_GrantsFullExperienceToFourAndFirstBonusOnce() // 동일 스테이지의 일회 최초 보상
        { // 클리어 정산 검증 시작
            var save = SaveFixture(); // 네 편성과 미편성 한 명의 영구 성장 정보
            var first = PrepareStage(RoomType.Boss, false); // 첫 클리어가 가능한 보스 전투
            Assert.IsTrue(first.TryFinishBattle(BattleOutcome.Victory, 70)); // 지급 전에 보스 결과 확정
            first.Session.pendingExperience = 25; // 스테이지에서 누적한 팀 EXP
            first.Session.pendingGrowthCurrency = 7; // 대기 중인 영구 재화
            var saved = 0; // 최종 저장 성공 횟수
            Assert.IsTrue(first.TrySettleStage(save, _ => saved++)); // 최초 클리어 정산 확정
            Assert.AreEqual(1, saved); // 전체 성장·클리어 기록을 한 번만 저장
            Assert.AreEqual(207, save.permanentCurrency); // 기본 100과 최초 100, 누적 7
            CollectionAssert.AreEqual(new[] { "STAGE_REWARD_TEST" }, save.clearedStageIds); // 최초 보상 식별자 기록
            Assert.AreEqual((3, 0), (save.characters[0].level, save.characters[0].exp)); // 누적 EXP 225로 레벨 3 달성
            Assert.AreEqual((30, 0), (save.characters[1].level, save.characters[1].exp)); // 최대 레벨의 초과 EXP 소멸
            Assert.AreEqual((3, 0), (save.characters[2].level, save.characters[2].exp)); // 동일한 경험치를 세 번째 멤버에게 지급
            Assert.AreEqual((3, 0), (save.characters[3].level, save.characters[3].exp)); // 동일한 경험치를 네 번째 멤버에게 지급
            Assert.AreEqual((1, 0), (save.characters[4].level, save.characters[4].exp)); // 미편성 멤버 제외
            Assert.IsFalse(first.TrySettleStage(save, _ => saved++)); // 같은 세션의 정산 중복 차단
            Assert.AreEqual(1, saved); // 중복 정산에서 저장 호출 없음

            var repeat = PrepareStage(RoomType.Boss, false); // 같은 스테이지의 독립 재도전
            Assert.IsTrue(repeat.TryFinishBattle(BattleOutcome.Victory, 70)); // 두 번째 세션의 완료 결과
            Assert.IsTrue(repeat.TrySettleStage(save, _ => saved++)); // 반복 클리어 보상 수령
            Assert.AreEqual(307, save.permanentCurrency); // 반복 시 기본 성장 재화만 100 추가
            Assert.AreEqual(1, save.clearedStageIds.Count); // 스테이지별 최초 완료 기록 중복 없음
        } // 클리어 정산 검증 끝

        [Test] // 영구 저장 실패 후 정산 재시도 검증
        public void StageClear_CommitFailureDoesNotConsumeTheSettlement() // 저장에 실패한 조우가 중복 처리되지 않는 경계
        { // 실패 후 회복 검증 시작
            var stage = PrepareStage(RoomType.Boss, false); // 스테이지를 정산할 수 있는 보스 전투
            Assert.IsTrue(stage.TryFinishBattle(BattleOutcome.Victory, 70)); // 실제 클리어 결과 확인
            Assert.Throws<InvalidOperationException>(() => stage.TrySettleStage(SaveFixture(), _ => throw new InvalidOperationException())); // 저장 호출이 실패하는 시도
            Assert.AreEqual(GameplayStateType.Reward, stage.State); // 실패하면 보상 단계 유지
            Assert.IsFalse(stage.Session.stageRewardSettled); // 저장 성공 전에 정산 완료를 기록하지 않음
            var candidate = SaveFixture(); // 현재 영구 데이터의 새 사본으로 시도
            Assert.IsTrue(stage.TrySettleStage(candidate, _ => { })); // 성공한 저장에서만 클리어 상태 전환
            Assert.IsTrue(stage.Session.stageRewardSettled); // 이전 실패와 분리된 성공 상태
            Assert.AreEqual(200, candidate.permanentCurrency); // 성공 시 한 번만 지급된 최초 정산 총액
        } // 실패 후 회복 검증 끝

        private static StageManager PrepareStage(RoomType roomType, bool respawned, RewardValues? reward = null) // 방별 보상 검증용 전투 상태 생성
        { // 보상 테스트 도전 준비 시작
            var session = new SessionData // 방과 편성·재화가 있는 진행 데이터
            { // 테스트 진행 세션 시작
                stageId = "STAGE_REWARD_TEST", // 최초 클리어 여부를 공유하는 스테이지
                mainCurrentHp = 87, // 방의 시작 체력
                tempCurrency = 5, // 이미 가지고 있던 재화
                party = new PartySnapshot // 실제 정산할 네 개의 캐릭터 자리
                { // 보상 수령자 목록 시작
                    main = new CharacterSnapshot { characterId = "CH001" }, // 메인 캐릭터 경험치
                    passives = new List<CharacterSnapshot> { new CharacterSnapshot { characterId = "CH002" }, new CharacterSnapshot { characterId = "CH003" }, new CharacterSnapshot { characterId = "CH004" } } // 편성한 패시브 캐릭터 셋
                }, // 보상 수령자 목록 끝
                map = new StageMap // 입구와 전투 목표가 있는 지도
                { // 테스트 지도 시작
                    goalRoomId = 1, // 정산 자격을 갖출 끝방
                    rooms = new List<RoomData> // 두 방의 왕복 연결
                    { // 방 구성 시작
                        new RoomData { roomId = 0, roomType = RoomType.Empty, connectedRoomIds = new List<int> { 1 } }, // 시작 방
                        new RoomData { roomId = 1, roomType = roomType, connectedRoomIds = new List<int> { 0 }, isRespawnedBattle = respawned, rewardId = "REWARD_CUSTOM" } // 실제 전투 대상 방
                    } // 방 구성 끝
                } // 테스트 지도 끝
            }; // 테스트 진행 세션 끝
            var stage = new StageManager(session, rewardLookup: _ => reward); // 기본 방 보상 또는 테스트 보상 공급
            Assert.IsTrue(stage.TryMoveTo(1)); // 연결된 방의 전투 시작
            return stage; // 결과를 받아 정산할 실제 스테이지
        } // 보상 테스트 도전 준비 끝

        private static SaveData SaveFixture() // 최초와 반복 정산용 영구 성장 데이터 사본
        { // 영구 데이터 구성 시작
            return new SaveData // 게임에 기록될 검증용 세이브
            { // 저장 데이터 초기화 시작
                characters = new List<CharacterProgress> // 편성 네 명과 미편성 한 명
                { // 경험치 수령자 확인 시작
                    new CharacterProgress { characterId = "CH001", level = 1 }, // 메인 캐릭터
                    new CharacterProgress { characterId = "CH002", level = 30 }, // 최대 레벨 패시브
                    new CharacterProgress { characterId = "CH003", level = 1 }, // 두 번째 패시브
                    new CharacterProgress { characterId = "CH004", level = 1 }, // 세 번째 패시브
                    new CharacterProgress { characterId = "CH005", level = 1 } // 편성 밖 캐릭터
                } // 경험치 수령자 확인 끝
            }; // 저장 데이터 초기화 끝
        } // 영구 데이터 구성 끝
    } // 정산 테스트 클래스 끝
} // 보상 검증 끝
