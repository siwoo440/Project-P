using System.Collections.Generic; // 이전 저장의 스킬 진행 보완

namespace ProjectP.Data // 영구 캐릭터 성장 규칙
{ // 대표 스킬 강화 영역 시작
    public static class SkillEnhancement // 공용 성장 재화의 대표 스킬 강화
    { // 강화 처리 시작
        public static int Cost(int level) => level >= 1 && level < SkillData.MaxEnhanceLevel ? 100 << (level - 1) : 0; // Lv.1부터 100·200·400·800

        public static bool TryEnhanceRepresentative(SaveData candidate, CharacterData character) // 저장 후보의 대표 스킬을 한 단계 강화
        { // 강화 후보 검증 시작
            if (!CharacterProfileService.IsOwned(candidate, character)) return false; // 보유한 캐릭터만 성장 허용
            var progress = CharacterProfileService.FindProgress(candidate, character.Id); // 영구 성장에 기록할 캐릭터
            var skill = CharacterProfileService.RepresentativeSkill(character, progress); // 실제 편성에 사용할 수 있는 대표 스킬
            if (progress == null || skill == null) return false; // 유효한 성장 데이터와 대표 스킬 필요
            var cost = Cost(CharacterProfileService.SkillLevel(progress, skill.Id)); // 현 단계에서 다음으로 올리는 비용
            if (cost == 0 || candidate.permanentCurrency < cost) return false; // 최고 레벨과 부족한 공용 재화 확인
            progress.skills ??= new List<SkillProgress>(); // 오래된 저장의 스킬 진행 목록 보완
            var entry = progress.skills.Find(info => info != null && info.skillId == skill.Id); // 기존 대표 스킬의 영구 강화 레벨
            if (entry == null) // 해당 스킬 강화 기록이 없던 이전 저장
            { // 기본 강화 레벨 연결 시작
                entry = new SkillProgress { skillId = skill.Id, enhanceLevel = 1 }; // 보유 스킬의 초기 강화 단계
                progress.skills.Add(entry); // 실제 캐릭터의 스킬 진행에 추가
            } // 기본 강화 레벨 연결 끝
            entry.enhanceLevel++; // 대표 스킬의 다음 강화 단계
            candidate.permanentCurrency -= cost; // 공용 성장 재화 차감
            return true; // 같은 후보에서 강화와 재화 변경 완료
        } // 강화 후보 검증 끝
    } // 강화 처리 끝
} // 대표 스킬 강화 영역 끝
