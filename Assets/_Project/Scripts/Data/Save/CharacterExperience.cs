using System; // 레벨 상한과 보존할 경험치 계산

namespace ProjectP.Data // 영구 캐릭터 성장 영역
{ // 경험치 규칙 시작
    public static class CharacterExperience // 기획서의 레벨별 경험치 성장 공식
    { // 레벨 규칙 시작
        public static int RequiredForNext(int level) => 100 + (level - 1) * 25; // 기획서 4.3의 다음 레벨 경험치

        public static void Add(CharacterProgress progress, int amount) // 편성 캐릭터 한 명에게 획득 경험치 적용
        { // 캐릭터 성장 시작
            var level = Math.Clamp(progress.level, 1, CharacterStats.MaxLevel); // 유효한 현재 레벨 범위
            var exp = (long)Math.Max(0, progress.exp) + Math.Max(0, amount); // 기존 경험치와 획득분 합산
            while (level < CharacterStats.MaxLevel && exp >= RequiredForNext(level)) // 다음 레벨을 여러 번 달성하는 경우 진행
            { // 한 단계 성장 시작
                exp -= RequiredForNext(level); // 해당 레벨에 필요한 경험치 차감
                level++; // 다음 레벨 확정
            } // 한 단계 성장 끝
            progress.level = level; // 정산된 최종 레벨
            progress.exp = level == CharacterStats.MaxLevel ? 0 : (int)exp; // 최대 레벨 초과 경험치 소멸
        } // 캐릭터 성장 끝
    } // 레벨 규칙 끝
} // 경험치 규칙 끝
