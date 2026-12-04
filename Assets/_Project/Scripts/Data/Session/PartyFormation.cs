using System; // 문자열과 입력 인수 검증
using System.Collections.Generic; // 편성 슬롯과 중복 검사
using System.Linq; // 저장된 성장과 소유 스킬 검색

namespace ProjectP.Data // 파티 세션 데이터 영역
{ // 데이터 영역 시작
    public enum PartyFormationError // 편성 검증 결과
    { // 편성 결과 목록 시작
        None, // 편성 성공
        WrongPartySize, // 패시브 슬롯 개수 불일치
        DuplicateCharacter, // 메인과 패시브에서 동일 캐릭터 중복
        CharacterUnavailable, // 미등록 또는 미해금 캐릭터
        InvalidProgress, // 누락되거나 범위를 벗어난 성장 데이터
        InvalidRepresentativeSkill // 캐릭터가 보유하지 않은 대표 스킬
    } // 편성 결과 목록 끝

    public static class PartyFormation // 파티 편성 검증과 스테이지 사본 생성
    { // 편성 처리 시작
        public const int PassiveSlotCount = 3; // 스테이지 진입에 필요한 패시브 자리 수

        public static bool TryCreateSnapshot( // 메인 한 명과 순서가 있는 패시브 편성 확정
            GameDatabase database, SaveData save, string mainId, IReadOnlyList<string> passiveIds, // 원본 정의·저장과 선택한 캐릭터
            out PartySnapshot snapshot, out PartyFormationError error) // 검증된 사본 또는 실패 원인
        { // 편성 검증 시작
            if (database == null) throw new ArgumentNullException(nameof(database)); // 데이터베이스 필수 확인
            if (save == null) throw new ArgumentNullException(nameof(save)); // 진행 데이터 필수 확인
            snapshot = null; // 검증 실패 시 부분 사본 미반환
            if (passiveIds == null || passiveIds.Count != PassiveSlotCount) // 패시브 세 자리 확인
            { // 자리 수 오류 처리 시작
                error = PartyFormationError.WrongPartySize; // 부족하거나 초과한 슬롯 수
                return false; // 유효하지 않은 편성 종료
            } // 자리 수 오류 처리 끝

            var usedIds = new HashSet<string>(StringComparer.Ordinal) { mainId }; // 메인 캐릭터도 중복 검사에 포함
            foreach (var passiveId in passiveIds) // 패시브 캐릭터 중복 검사
            { // 패시브 ID 비교 시작
                if (usedIds.Add(passiveId)) continue; // 처음 선택한 캐릭터 허용
                error = PartyFormationError.DuplicateCharacter; // 동일 캐릭터 중복 선택
                return false; // 중복 편성 거부
            } // 패시브 ID 비교 끝

            error = BuildSlot(database, save, mainId, PartyRole.Main, out var main); // 메인 캐릭터 스탯과 대표 스킬 사본
            if (error != PartyFormationError.None) return false; // 메인 자리에서 발생한 오류 반환
            var party = new PartySnapshot { main = main }; // 유효한 메인 자리로 편성 시작
            foreach (var passiveId in passiveIds) // 패시브 순서대로 슬롯 확인
            { // 패시브 사본 처리 시작
                error = BuildSlot(database, save, passiveId, PartyRole.Passive, out var passive); // 전투에 넘기는 패시브 슬롯 사본
                if (error != PartyFormationError.None) return false; // 패시브 자리에서 발생한 오류 반환
                party.passives.Add(passive); // 사용자가 선택한 슬롯 순서 반영
            } // 패시브 사본 처리 끝

            snapshot = party; // 네 자리 검증을 마친 편성 사본 반환
            return true; // 정상 편성 확정
        } // 편성 검증 끝

        private static PartyFormationError BuildSlot(GameDatabase database, SaveData save, string id, PartyRole role, out CharacterSnapshot slot) // 캐릭터 한 명의 유효성 검증
        { // 슬롯 검사 시작
            slot = null; // 실패 시 슬롯 사본 미반환
            var character = database.GetCharacter(id); // 읽기 전용 캐릭터 정의
            if (character == null || save.unlockedCharacterIds?.Contains(id) != true) return PartyFormationError.CharacterUnavailable; // 보유 가능한 캐릭터인지 확인
            var progress = save.characters?.FirstOrDefault(entry => entry != null && entry.characterId == id); // 저장된 캐릭터 성장 조회
            if (progress == null || progress.level < 1 || progress.level > CharacterStats.MaxLevel) return PartyFormationError.InvalidProgress; // 레벨이 유효한지 확인

            var skill = string.IsNullOrWhiteSpace(progress.selectedSkillId) ? character.DefaultSkill // 이전 저장의 기본 대표 스킬 복구
                : character.Skills.FirstOrDefault(entry => entry != null && entry.Id == progress.selectedSkillId); // 실제로 소유한 대표 스킬 조회
            if (skill == null) return PartyFormationError.InvalidRepresentativeSkill; // 소유하지 않은 대표 스킬 차단
            var skillProgress = progress.skills?.FirstOrDefault(entry => entry != null && entry.skillId == skill.Id); // 선택 스킬의 강화 정보 조회
            var skillLevel = skillProgress?.enhanceLevel ?? 1; // 강화 정보가 없는 이전 저장의 기본 레벨
            if (skillLevel < 1 || skillLevel > SkillData.MaxEnhanceLevel) return PartyFormationError.InvalidProgress; // 스킬 강화 단계 검증
            var stats = character.BaseStats.AtLevel(character.GrowthPerLevel, progress.level); // 개인 레벨을 적용한 능력치 사본

            slot = new CharacterSnapshot // 저장과 에셋으로부터 독립된 캐릭터 값
            { // 슬롯 값 구성 시작
                characterId = id, // 캐릭터 식별자 사본
                skillId = skill.Id, // 대표 스킬 식별자 사본
                skillLevel = skillLevel, // 대표 스킬 강화 레벨 사본
                passiveId = role == PartyRole.Passive ? character.Passive.Id : null, // 패시브 역할에서만 고유 패시브 활성
                level = progress.level, // 캐릭터 레벨 사본
                maxHp = stats.MaxHp, // 최대 체력 사본
                physicalAttack = stats.PhysicalAttack, // 물리 공격력 사본
                magicAttack = stats.MagicAttack, // 마법 공격력 사본
                defense = stats.Defense, // 방어력 사본
                resistance = stats.Resistance // 저항력 사본
            }; // 슬롯 값 구성 끝
            return PartyFormationError.None; // 슬롯 검증 성공
        } // 슬롯 검사 끝
    } // 편성 처리 끝
} // 데이터 영역 끝
