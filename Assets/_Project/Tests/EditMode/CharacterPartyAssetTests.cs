using System.Collections; // Unity 테스트 반복자
using System.IO; // 메인 저장과 백업의 복원 확인
using System.Linq; // 보유 캐릭터와 능력치 검사
using NUnit.Framework; // 데이터 검증
using ProjectP.Core; // 실제 메인 저장과 백업 서비스
using ProjectP.Data; // 캐릭터·스킬·저장 데이터
using ProjectP.Gameplay.Stage; // 실제 스테이지 입장 준비
using UnityEditor; // 실제 에셋 불러오기
using UnityEngine; // 세션 직렬화 도구
using UnityEngine.TestTools; // Unity 에디터 전용 검증

namespace ProjectP.Tests.EditMode // 캐릭터·파티 에셋 테스트
{ // 테스트 영역 시작
    public class CharacterPartyAssetTests // 프로젝트 에셋을 사용하는 편성 검증
    { // 에셋 테스트 시작
        private const string DatabasePath = "Assets/_Project/Data/GameDatabase.asset"; // Boot에서 읽는 데이터베이스 경로

        [UnityTest] // 실제 Unity 에셋 연결 검증
        public IEnumerator Database_ContainsSixteenPlayableStarters() // 16명과 효과 정의 확인
        { // 카탈로그 검증 시작
            var database = LoadDatabase(); // 실제 개발 데이터베이스 읽기
            var starters = database.Characters.Where(character => character.StartsUnlocked).ToArray(); // 시작 보유 캐릭터 조회

            Assert.AreEqual(16, starters.Length); // 시작 캐릭터 수
            CollectionAssert.AreEqual(new[] { 4, 4, 4, 4 }, starters.GroupBy(character => character.Archetype).Select(group => group.Count()).ToArray()); // 4개 유형의 인원수
            Assert.AreEqual(16, starters.Select(character => character.Passive.Id).Distinct().Count()); // 고유 패시브의 중복 방지
            Assert.AreEqual(16, starters.Select(character => character.DefaultSkill.Id).Distinct().Count()); // 대표 스킬의 중복 방지
            foreach (var character in starters) // 보유 캐릭터별 필수 데이터 확인
            { // 필수 데이터 순회 시작
                Assert.AreSame(character, database.GetCharacter(character.Id)); // ID 조회와 실제 에셋 일치
                Assert.AreEqual(1, character.Skills.Count); // 11일차 대표 스킬 하나
                Assert.AreEqual($"SKILL_{character.Id}_01", character.DefaultSkill.Id); // 대표 스킬 ID 기준
                Assert.AreEqual($"ANIM_SKILL_{character.Id}_01", character.DefaultSkill.AnimationKey); // 애니메이션 키 기준
                Assert.AreEqual($"SFX_SKILL_{character.Id}_01", character.DefaultSkill.SoundKey); // 효과음 키 기준
                Assert.IsNotEmpty(character.NameTextKey); // 캐릭터 이름의 Localization 키
                Assert.That(character.BaseStats.MaxHp, Is.GreaterThan(0)); // 실제 배치 가능한 최대 체력
                if (character.Archetype == CharacterArchetype.Physical) Assert.That(character.BaseStats.PhysicalAttack, Is.InRange(80, 120)); // 물리 공격형의 주 공격력
                if (character.Archetype == CharacterArchetype.Magic) Assert.That(character.BaseStats.MagicAttack, Is.InRange(80, 120)); // 마법 공격형의 주 공격력
            } // 필수 데이터 순회 끝

            yield break; // 에셋 검증 완료
        } // 카탈로그 검증 끝

        [UnityTest] // 시작 캐릭터와 기존 저장 호환 검증
        public IEnumerator StartingRoster_RepairsOldSaveWithoutResettingProgress() // 보유 목록 추가와 기존 진행 보존
        { // 호환 테스트 시작
            var database = LoadDatabase(); // 실제 시작 캐릭터 목록
            var save = JsonUtility.FromJson<SaveData>("{\"saveVersion\":1,\"permanentCurrency\":250,\"characters\":[{\"characterId\":\"CH001\",\"level\":7,\"exp\":42}],\"unlockedCharacterIds\":[\"CH001\",\"LEGACY_UNLOCK\"]}"); // 이전 저장 예시
            CharacterRoster.AddStartingCharacters(save, database.Characters); // 시작 캐릭터 보완
            CharacterRoster.AddStartingCharacters(save, database.Characters); // 불러오기를 반복해 중복 확인

            Assert.AreEqual(16, save.characters.Count); // 기존 성장 한 명과 보완된 열다섯 명
            Assert.AreEqual(17, save.unlockedCharacterIds.Count); // 기존 해금과 시작 캐릭터 보존
            Assert.Contains("LEGACY_UNLOCK", save.unlockedCharacterIds); // 기존 해금 기록 유지
            Assert.AreEqual(250, save.permanentCurrency); // 기존 성장 재화 유지
            Assert.AreEqual((7, 42), (save.characters[0].level, save.characters[0].exp)); // 기존 레벨과 경험치 유지
            Assert.AreEqual(1, save.characters.Single(progress => progress.characterId == "CH016").level); // 누락된 시작 캐릭터의 기본 레벨
            Assert.AreEqual("SKILL_CH016_01", save.characters.Single(progress => progress.characterId == "CH016").selectedSkillId); // 시작 대표 스킬 등록
            Assert.AreEqual(1, save.characters.Single(progress => progress.characterId == "CH016").skills.Single().enhanceLevel); // 기본 강화 단계
            yield break; // 저장 호환 검증 완료
        } // 호환 테스트 끝

        [UnityTest] // 파티와 세션 직렬화 검증
        public IEnumerator PartySnapshot_CopiesStatsAndEnablesOnlyPassiveSlots() // 능력치 사본과 역할 확인
        { // 편성 사본 테스트 시작
            var database = LoadDatabase(); // 실제 캐릭터 목록
            var save = NewSave(database); // 보유 작동이 적용된 새 시작 데이터
            var progress = save.characters.Single(character => character.characterId == "CH005"); // 마법형 메인 성장 데이터
            progress.level = 4; // 기본보다 높은 레벨의 검증 설정
            progress.skills[0].enhanceLevel = 3; // 강화된 대표 스킬 검증

            Assert.IsTrue(PartyFormation.TryCreateSnapshot(database, save, "CH005", new[] { "CH001", "CH013", "CH009" }, out var party, out var error), error.ToString()); // 마법형 메인과 3종 패시브
            Assert.AreEqual("SKILL_CH005_01", party.main.skillId); // 메인 대표 스킬
            Assert.AreEqual(3, party.main.skillLevel); // 대표 스킬 강화 단계
            Assert.AreEqual(4, party.main.level); // 메인 캐릭터 레벨
            Assert.AreEqual((972, 67, 122, 32, 46), (party.main.maxHp, party.main.physicalAttack, party.main.magicAttack, party.main.defense, party.main.resistance)); // CH005 레벨 4 검증용 수치
            Assert.IsNull(party.main.passiveId); // 메인 고유 패시브 비활성
            CollectionAssert.AreEqual(new[] { "CH001", "CH013", "CH009" }, party.passives.Select(slot => slot.characterId)); // 사용자가 고른 패시브 순서 유지
            Assert.IsTrue(party.passives.All(slot => !string.IsNullOrEmpty(slot.passiveId) && !string.IsNullOrEmpty(slot.skillId))); // 패시브 3명의 스킬과 고유 패시브 제공

            progress.level = 1; // 편성 후 저장 원본 수정
            progress.skills[0].enhanceLevel = 1; // 편성 후 스킬 강화 원본 수정
            var session = JsonUtility.FromJson<SessionData>(JsonUtility.ToJson(new SessionData { party = party, mainCurrentHp = party.main.maxHp })); // 실제 세션 저장 방식으로 사본 왕복
            Assert.AreEqual(4, session.party.main.level); // 저장 성장 원본과 사본 분리
            Assert.AreEqual(3, session.party.main.skillLevel); // 스킬 강화 원본과 사본 분리
            Assert.AreEqual(972, session.mainCurrentHp); // 메인 최대 체력으로 초기화 가능한 세션
            Assert.AreEqual(party.passives[2].passiveId, session.party.passives[2].passiveId); // 패시브 활성 키의 세션 보존
            yield break; // 편성 사본 검증 완료
        } // 편성 사본 테스트 끝

        [UnityTest] // 잘못된 편성 거부 검증
        public IEnumerator PartySnapshot_RejectsDuplicateUnownedAndOtherCharactersSkills() // 유효하지 않은 편성 차단
        { // 무효 편성 테스트 시작
            var database = LoadDatabase(); // 실제 캐릭터 목록
            var save = NewSave(database); // 정상 시작 보유 상태
            var passives = new[] { "CH005", "CH009", "CH013" }; // 기본 패시브 구성
            Assert.IsFalse(PartyFormation.TryCreateSnapshot(database, save, "CH001", new[] { "CH005" }, out var partial, out var incomplete)); // 세 자리를 채우지 않은 편성 거부
            Assert.IsNull(partial); // 부분 편성 사본 미반환
            Assert.AreEqual(PartyFormationError.WrongPartySize, incomplete); // 슬롯 수 오류
            Assert.IsFalse(PartyFormation.TryCreateSnapshot(database, save, "CH001", new[] { "CH001", "CH009", "CH013" }, out _, out var duplicate)); // 메인과 패시브에 같은 캐릭터 불가
            Assert.AreEqual(PartyFormationError.DuplicateCharacter, duplicate); // 중복 오류
            save.unlockedCharacterIds.Remove("CH013"); // 미해금 상태 구성
            Assert.IsFalse(PartyFormation.TryCreateSnapshot(database, save, "CH001", passives, out _, out var locked)); // 미해금 캐릭터 사용 거부
            Assert.AreEqual(PartyFormationError.CharacterUnavailable, locked); // 보유 여부 오류
            save.unlockedCharacterIds.Add("CH013"); // 정상 해금 상태 복원
            save.characters.Single(progress => progress.characterId == "CH001").selectedSkillId = "SKILL_CH005_01"; // 다른 캐릭터의 대표 스킬 설정
            Assert.IsFalse(PartyFormation.TryCreateSnapshot(database, save, "CH001", passives, out _, out var foreignSkill)); // 타인의 스킬 선택 거부
            Assert.AreEqual(PartyFormationError.InvalidRepresentativeSkill, foreignSkill); // 대표 스킬 소유권 오류
            yield break; // 무효 편성 검증 완료
        } // 무효 편성 테스트 끝

        [UnityTest] // 원본을 수정하지 않는 대표 스킬 선택 검증
        public IEnumerator CharacterProfile_PersistsOnlyOwnedSkillsIntoTheNextParty() // 캐릭터 변경 서비스와 편성 통합
        { // 캐릭터 대표 스킬 검증 시작
            var database = Object.Instantiate(LoadDatabase()); // 실제 카탈로그를 테스트용으로 복사
            var original = database.GetCharacter("CH001"); // 저장 후보의 실제 대상 캐릭터
            var character = Object.Instantiate(original); // 수정 대상에서 프로젝트 에셋 보호
            var additional = Object.Instantiate(original.DefaultSkill); // 두 번째 보유 스킬을 테스트에서만 구성
            try // 저장 검증 중 실패하더라도 복제본 정리
            { // 복수 스킬의 소유 검증 시작
                using var skillAsset = new SerializedObject(additional); // Unity에서 읽는 임시 스킬 정의
                skillAsset.FindProperty("id").stringValue = "SKILL_CH001_TEST_02"; // 다른 스킬과 구분할 테스트 식별자
                skillAsset.ApplyModifiedPropertiesWithoutUndo(); // 원본 이력 없이 복제본 적용
                using var characterAsset = new SerializedObject(character); // 복사한 캐릭터의 보유 스킬 목록
                var skills = characterAsset.FindProperty("skills"); // 실제 캐릭터의 스킬 배열
                skills.arraySize = 2; // 두 개 중 하나를 선택하는 상황 준비
                skills.GetArrayElementAtIndex(1).objectReferenceValue = additional; // 후보 스킬 연결
                characterAsset.ApplyModifiedPropertiesWithoutUndo(); // 복사한 캐릭터의 스킬 등록
                using var catalogAsset = new SerializedObject(database); // 실제 편성 경로를 위한 테스트 카탈로그
                var index = Enumerable.Range(0, database.Characters.Count).Single(position => database.Characters[position] == original); // 복사본으로 바꿀 캐릭터 위치
                catalogAsset.FindProperty("characters").GetArrayElementAtIndex(index).objectReferenceValue = character; // 편성에 같은 캐릭터 정의 제공
                catalogAsset.ApplyModifiedPropertiesWithoutUndo(); // 원본과 독립된 카탈로그 확정
                var save = NewSave(database); // 실제 규칙의 시작 캐릭터 진행 데이터
                save.unlockedCharacterIds.Remove(character.Id); // 미보유 캐릭터 선택 상황
                Assert.IsFalse(CharacterProfileService.TrySetRepresentative(save, character, additional.Id)); // 잠긴 캐릭터 변경 거부
                save.unlockedCharacterIds.Add(character.Id); // 시작 캐릭터 보유 상태 복구
                Assert.IsFalse(CharacterProfileService.TrySetRepresentative(save, character, "SKILL_CH005_01")); // 다른 캐릭터 스킬 등록 차단
                var progress = CharacterProfileService.FindProgress(save, character.Id); // 원래 선택과 후보 검증
                Assert.AreEqual(original.DefaultSkill.Id, progress.selectedSkillId); // 거부 후 대표 스킬 값 보존
                Assert.IsTrue(CharacterProfileService.TrySetRepresentative(save, character, additional.Id)); // 실제 보유 스킬로 변경 허용
                Assert.IsFalse(CharacterProfileService.TrySetRepresentative(save, character, additional.Id)); // 같은 스킬 재저장 차단
                progress.skills.Single(skill => skill.skillId == additional.Id).enhanceLevel = 3; // 보유 기술의 성장 정보 반영
                var restored = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save)); // Unity 저장 파일과 같은 형식으로 왕복
                Assert.IsTrue(PartyFormation.TryCreateSnapshot(database, restored, character.Id, new[] { "CH005", "CH009", "CH013" }, out var party, out var error), error.ToString()); // 새로운 대표 스킬을 포함한 파티 스냅샷
                Assert.AreEqual((additional.Id, 3), (party.main.skillId, party.main.skillLevel)); // 변경한 스킬과 강화 단계를 새 전투에 전달
                Assert.AreEqual(1, original.Skills.Count); // 실제 원본 캐릭터의 보유 스킬 유지
            } // 복수 스킬의 소유 검증 끝
            finally // 테스트에서 사용한 복제본만 정리
            { // 테스트용 정의 해제 시작
                Object.DestroyImmediate(database); // 테스트 카탈로그 제거
                Object.DestroyImmediate(character); // 테스트 캐릭터 제거
                Object.DestroyImmediate(additional); // 테스트 스킬 제거
            } // 테스트용 정의 해제 끝
            yield break; // 대표 스킬 검증 완료
        } // 캐릭터 대표 스킬 검증 끝

        [UnityTest] // 잠금 상태와 클리어 스테이지의 새 도전 확인
        public IEnumerator StageEntry_LockedStageCannotEnterAndReplayCreatesIndependentMap() // 공식 입장 규칙 및 세션 분리
        { // 새 스테이지 도전 검사 시작
            var database = Object.Instantiate(LoadDatabase()); // 원본을 보호하는 테스트용 카탈로그
            var original = database.GetStage("STAGE_PROTO_01"); // 실제 게임이 사용하는 스테이지
            var stage = Object.Instantiate(original); // 챕터를 바꿔 잠금 상태를 재현할 복사본
            try // 실패하더라도 카탈로그와 스테이지의 복사본 정리
            { // 카탈로그 교체와 스테이지 검증 시작
                using var stageAsset = new SerializedObject(stage); // 복제한 스테이지의 소속 챕터
                stageAsset.FindProperty("chapterId").stringValue = "CHAPTER_02"; // 초기 진행이 접근할 수 없는 챕터
                stageAsset.ApplyModifiedPropertiesWithoutUndo(); // 테스트용 챕터 정의 적용
                using var catalog = new SerializedObject(database); // 잠긴 스테이지의 실제 입장 검증용 카탈로그
                var index = Enumerable.Range(0, database.Stages.Count).Single(position => database.Stages[position] == original); // 원본 스테이지의 목록 위치
                catalog.FindProperty("stages").GetArrayElementAtIndex(index).objectReferenceValue = stage; // 테스트용 스테이지 연결
                catalog.ApplyModifiedPropertiesWithoutUndo(); // 등록 원본과 독립된 복제 데이터 적용
                var save = NewSave(database); // 초기 진행과 기본 네 명 편성
                Assert.IsFalse(StageEntry.TryCreate(database, save, stage.Id, out var locked, out _)); // 아직 열지 않은 챕터 입장 제한
                Assert.IsNull(locked); // 잠긴 스테이지가 임시 세션을 만들지 않는지 확인
                save.clearedStageIds.Add(stage.Id); // 기존에 클리어한 도전 기록 추가
                Assert.IsTrue(StageEntry.TryCreate(database, save, stage.Id, out var first, out var error), error); // 완료한 도전의 재입장 허용
                Assert.IsTrue(StageEntry.TryCreate(database, save, stage.Id, out var next, out error), error); // 같은 스테이지의 또 다른 새 도전
                Assert.AreNotSame(first.map, next.map); // 서로 독립적으로 생성한 맵
                Assert.AreNotSame(first.party.main, next.party.main); // 서로 독립적인 확정 편성 사본
                Assert.That(next.map.rooms.Count, Is.InRange(stage.MinRoomCount, stage.MaxRoomCount)); // 실제 StageData 범위의 전체 방 수
            } // 카탈로그 교체와 스테이지 검증 끝
            finally // 테스트가 소유한 Unity 오브젝트 해제
            { // 복제본 정리 시작
                Object.DestroyImmediate(database); // 장 검증용 카탈로그 해제
                Object.DestroyImmediate(stage); // 테스트용 스테이지 해제
            } // 복제본 정리 끝
            yield break; // 입장 규칙과 맵 검증 완료
        } // 새 스테이지 도전 검사 끝

        [UnityTest] // 대표 스킬의 비용·상한·공용 재화 확인
        public IEnumerator SkillGrowth_UsesConfiguredCostsAndStopsAtLevelFive() // 실제 보유 대표 스킬 성장 검증
        { // 강화 규칙 검사 시작
            var database = LoadDatabase(); // 실제 기본 캐릭터와 대표 스킬
            var save = NewSave(database); // 성장에 사용할 캐릭터 진행
            var character = database.GetCharacter("CH001"); // 대표 스킬을 강화할 시작 캐릭터
            var progress = CharacterProfileService.FindProgress(save, character.Id); // 실제 저장의 스킬 강화 위치
            CollectionAssert.AreEqual(new[] { 100, 200, 400, 800, 0 }, Enumerable.Range(1, 5).Select(SkillEnhancement.Cost).ToArray()); // 기획서의 비용 계단과 상한
            save.permanentCurrency = 1499; // 앞의 세 번을 올린 뒤 마지막 비용에 1 부족한 조건
            for (var i = 0; i < 3; i++) Assert.IsTrue(SkillEnhancement.TryEnhanceRepresentative(save, character)); // Lv.1부터 Lv.4까지 정상 강화
            Assert.IsFalse(SkillEnhancement.TryEnhanceRepresentative(save, character)); // 800 미만의 잔액으로 최종 강화 거부
            Assert.AreEqual(799, save.permanentCurrency); // 강화 실패 후 공용 잔액 유지
            Assert.AreEqual(4, CharacterProfileService.SkillLevel(progress, character.DefaultSkill.Id)); // 실패한 스킬 레벨 유지
            save.permanentCurrency++; // 실제 최종 단계 비용 마련
            Assert.IsTrue(SkillEnhancement.TryEnhanceRepresentative(save, character)); // Lv.5 정상 강화
            Assert.AreEqual(0, save.permanentCurrency); // 비용 800 정확히 차감
            Assert.AreEqual(5, CharacterProfileService.SkillLevel(progress, character.DefaultSkill.Id)); // 대표 스킬 영구 강화 상한 확인
            save.permanentCurrency = 5000; // 충분한 재화가 있는 최고 단계 상태
            Assert.IsFalse(SkillEnhancement.TryEnhanceRepresentative(save, character)); // 재화와 무관한 최고 단계 제한
            yield break; // 대표 스킬 비용과 상한 검증 완료
        } // 강화 규칙 검사 끝

        [UnityTest] // 메인과 백업에 실제 쓰고 다시 읽는 파일 복구 검증
        public IEnumerator SaveBackup_RestoresLastValidProgressAndRejectsBrokenCopies() // 손상 저장의 복구 순서 확인
        { // 저장과 백업 검사 시작
            var root = Path.Combine(Path.GetTempPath(), $"project-p-backup-{System.Guid.NewGuid():N}"); // 사용자와 분리한 자동 저장 테스트 위치
            var main = Path.Combine(root, "save.json"); // 테스트의 실제 메인 저장
            var backup = main + ".bak"; // 테스트의 직전 정상 진행
            var owner = new GameObject("SaveBackupTest"); // 테스트에서만 존재하는 저장 서비스 객체
            try // 검사 결과에 관계없이 임시 프로필 정리
            { // 백업 복구 시나리오 시작
                var database = LoadDatabase(); // 시작 캐릭터가 포함된 실제 카탈로그
                var manager = owner.AddComponent<SaveManager>(); // 실제 프로필 읽기와 쓰기 실행
                manager.Initialize(database, root); // 격리한 기본 설정과 진행 초기화
                Assert.IsFalse(manager.HasSaveFile); // 저장이 없는 프로필에서 새 게임 가능
                manager.CreateNewSave(); // 첫 정상 저장 생성
                var previous = manager.CopyForUpdate(); // 메인과 백업을 구분할 직전 진행
                previous.permanentCurrency = 99; // 복구할 직전 정상 저장의 잔액
                manager.Commit(previous); // 진행 99로 정상 메인 확정
                var current = manager.CopyForUpdate(); // 자동 저장으로 바꿀 최신 진행
                current.permanentCurrency = 200; // 이번에 기록할 최신 잔액
                manager.Commit(current); // 기존 정상 메인은 백업으로 보존
                Assert.AreEqual(99, JsonUtility.FromJson<SaveData>(File.ReadAllText(backup)).permanentCurrency); // 백업이 자동 저장 직전 값인지 검사
                File.WriteAllText(main, "{불완전한 진행"); // 최신 파일 손상 재현
                manager.Initialize(database, root); // 실제 초기화에서 정상 백업 복원
                Assert.IsTrue(manager.HasSaveFile); // 이어하기 버튼이 사용할 복구한 정상 저장
                Assert.AreEqual(99, manager.Data.permanentCurrency); // 직전 정상 잔액으로 복원
                Assert.AreEqual(99, JsonUtility.FromJson<SaveData>(File.ReadAllText(main)).permanentCurrency); // 메인 파일도 정상 백업 값으로 복구
                Assert.AreEqual(99, JsonUtility.FromJson<SaveData>(File.ReadAllText(backup)).permanentCurrency); // 메인 복구 뒤에도 백업 유지
                File.WriteAllText(main, "{}"); // 저장 버전이 없는 기존 데이터
                File.WriteAllText(backup, "손상된 백업"); // 두 사본 모두 사용할 수 없는 상황
                manager.Initialize(database, root); // 기본 데이터로 새 게임을 선택할 수 있는 흐름
                Assert.IsFalse(manager.HasSaveFile); // 실제 타이틀 이어하기 비활성 판정
                Assert.AreEqual(16, manager.Data.characters.Count); // 새 게임 시작용 캐릭터 초기화
                Assert.AreEqual(0, manager.Data.permanentCurrency); // 손상된 데이터에서 성장 재화 지급 방지
            } // 백업 복구 시나리오 끝
            finally // 테스트 오브젝트와 지정 파일 정리
            { // 임시 파일 정리 시작
                Object.DestroyImmediate(owner); // 테스트 실행 중 만든 저장 서비스 삭제
                foreach (var file in new[] { main, backup, main + ".tmp", Path.Combine(root, "settings.json"), Path.Combine(root, "settings.json.tmp") }) File.Delete(file); // 이 테스트의 파일만 삭제
                if (Directory.Exists(root)) Directory.Delete(root); // 비어 있는 테스트 전용 폴더 삭제
            } // 임시 파일 정리 끝
            yield break; // 저장·백업 검증 완료
        } // 저장과 백업 검사 끝

        private static GameDatabase LoadDatabase() // 실제 에셋 조회 도우미
        { // 에셋 조회 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath); // Unity 에셋 파일 읽기
            Assert.IsNotNull(database); // 실제 프로젝트 에셋 존재 확인
            return database; // 검사할 데이터베이스 반환
        } // 에셋 조회 끝

        private static SaveData NewSave(GameDatabase database) // 파일 쓰기 없는 시작 저장 데이터 준비
        { // 테스트 저장 준비 시작
            var save = new SaveData(); // 빈 저장 데이터 생성
            CharacterRoster.AddStartingCharacters(save, database.Characters); // 실제 시작 캐릭터 초기화
            return save; // 편성에 사용할 데이터 반환
        } // 테스트 저장 준비 끝
    } // 에셋 테스트 끝
} // 테스트 영역 끝
