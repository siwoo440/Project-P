using System.Collections.Generic; // 캐릭터 목록과 보유 ID 조회
using System.Linq; // 기존 캐릭터와 스킬 검색

namespace ProjectP.Data // 캐릭터 저장 데이터 영역
{ // 데이터 영역 시작
    public static class CharacterRoster // 시작 보유와 진행 보상 캐릭터 등록
    { // 보유 목록 처리 시작
        public static void AddStartingCharacters(SaveData save, IReadOnlyList<CharacterData> characters) // 새 게임과 이전 저장의 공통 시작 목록 보완
        { // 초기 보유 등록 시작
            foreach (var character in characters) // 등록된 캐릭터 순회
            { // 캐릭터 확인 시작
                if (character?.StartsUnlocked == true) TryUnlock(save, character); // 시작 보유 대상의 해금과 기본 성장 보완
            } // 캐릭터 확인 끝
        } // 초기 보유 등록 끝

        public static bool TryUnlock(SaveData save, CharacterData character) // 새 보유 기록과 실제 사용 가능한 성장 항목 등록
        { // 캐릭터 해금 시작
            if (character == null || character.DefaultSkill == null) return false; // 편성에 쓸 수 없는 캐릭터 제외
            save.characters ??= new List<CharacterProgress>(); // 이전 저장의 누락된 성장 목록 보완
            save.unlockedCharacterIds ??= new List<string>(); // 이전 저장의 누락된 해금 목록 보완
            var isNew = !save.unlockedCharacterIds.Contains(character.Id); // 새 캐릭터인지 확인
            if (isNew) save.unlockedCharacterIds.Add(character.Id); // 이전 해금 상태와 중복 없이 보유 목록 등록
            var progress = save.characters.FirstOrDefault(entry => entry != null && entry.characterId == character.Id); // 기존 성장 기록 확인
            if (progress == null) // 아직 성장 데이터가 없을 때
            { // 새 성장 데이터 생성 시작
                progress = new CharacterProgress { characterId = character.Id, level = 1 }; // 해금 시 레벨 1
                save.characters.Add(progress); // 새 캐릭터 성장 기록 등록
            } // 새 성장 데이터 생성 끝
            if (string.IsNullOrWhiteSpace(progress.selectedSkillId)) progress.selectedSkillId = character.DefaultSkill.Id; // 대표 스킬이 비어 있으면 기본 스킬 지정
            progress.skills ??= new List<SkillProgress>(); // 과거 저장의 스킬 성장 목록 보완
            foreach (var skill in character.Skills) // 캐릭터가 보유한 초기 스킬 조회
            { // 초기 스킬 확인 시작
                if (skill == null || progress.skills.Any(entry => entry != null && entry.skillId == skill.Id)) continue; // 등록된 성장 단계 유지
                progress.skills.Add(new SkillProgress { skillId = skill.Id, enhanceLevel = 1 }); // 초기 스킬 강화 레벨 1
            } // 초기 스킬 확인 끝
            return isNew; // 결과 화면의 신규 해금 표시
        } // 캐릭터 해금 끝
    } // 보유 목록 처리 끝
} // 데이터 영역 끝
