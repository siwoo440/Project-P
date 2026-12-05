using System.Linq; // 저장 진행과 캐릭터의 보유 스킬 검색

namespace ProjectP.Data // 캐릭터 정보와 대표 스킬 규칙
{ // 캐릭터 정보 영역 시작
    public static class CharacterProfileService // 원본 에셋과 저장 진행의 공통 조회
    { // 캐릭터 정보 서비스 시작
        public static bool IsOwned(SaveData save, CharacterData character) => character != null && save.unlockedCharacterIds?.Contains(character.Id) == true; // 실제 보유 캐릭터 확인

        public static CharacterProgress FindProgress(SaveData save, string characterId) => // 저장된 개인 진행 검색
            save.characters?.FirstOrDefault(progress => progress != null && progress.characterId == characterId); // 일치하는 캐릭터 기록

        public static SkillData RepresentativeSkill(CharacterData character, CharacterProgress progress) => // 편성과 상세 화면의 공통 대표 스킬
            string.IsNullOrWhiteSpace(progress?.selectedSkillId) ? character.DefaultSkill : FindSkill(character, progress.selectedSkillId); // 이전 저장의 기본 스킬 복구

        public static int SkillLevel(CharacterProgress progress, string skillId) => // 저장된 강화 단계 조회
            progress?.skills?.FirstOrDefault(skill => skill != null && skill.skillId == skillId)?.enhanceLevel ?? 1; // 강화 기록이 없는 스킬의 초기 단계

        public static bool TrySetRepresentative(SaveData candidate, CharacterData character, string skillId) // 저장 후보의 대표 스킬 변경
        { // 대표 스킬 검증 시작
            if (!IsOwned(candidate, character) || string.IsNullOrWhiteSpace(skillId)) return false; // 미해금 캐릭터와 빈 선택 거부
            var progress = FindProgress(candidate, character.Id); // 현재 캐릭터의 저장 기록
            if (progress == null || FindSkill(character, skillId) == null || progress.selectedSkillId == skillId) return false; // 없는 기록과 미보유·중복 선택 거부
            progress.selectedSkillId = skillId; // 검증된 대표 스킬만 저장 후보에 반영
            return true; // 진행 데이터 갱신 완료
        } // 대표 스킬 검증 끝

        internal static SkillData FindSkill(CharacterData character, string skillId) => // 캐릭터 정의가 보유한 스킬 검색
            character?.Skills.FirstOrDefault(skill => skill != null && skill.Id == skillId); // 등록한 스킬만 선택 허용
    } // 캐릭터 정보 서비스 끝
} // 캐릭터 정보 영역 끝
