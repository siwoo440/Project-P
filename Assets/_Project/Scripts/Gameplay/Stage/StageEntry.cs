using System; // 배치 데이터 오류 확인
using System.Collections.Generic; // 선택한 패시브 자리 목록
using System.IO; // 스테이지 자동 저장 오류 처리
using ProjectP.Core; // Gameplay 씬 전환과 세션 전달
using ProjectP.Data; // 스테이지 정의와 확정 편성
using ProjectP.Gameplay.Battle; // 편성 패시브를 포함한 최대 체력
using ProjectP.Gameplay.Room; // 입장할 새 도전의 전체 맵

namespace ProjectP.Gameplay.Stage // 메인 허브와 스테이지 진입 연결
{ // 스테이지 입장 영역 시작
    public static class StageEntry // 실제 스테이지 입장을 준비하고 씬 사이에서 전달
    { // 입장 처리 시작
        public static bool IsUnlocked(StageData definition, SaveData save) => definition != null // 실제 등록한 스테이지인지 확인
            && (definition.IsPlanetStage || save.clearedStageIds?.Contains(definition.Id) == true // 전체 행성 도전과 캠페인 재도전 허용
                || definition.ChapterNumber > 0 && definition.ChapterNumber <= Math.Max(1, save.currentChapter)); // 현재 연 챕터의 스테이지 접근

        public static bool TryCreate(GameDatabase database, SaveData save, string stageId, out SessionData session, out string feedback) // 확정 편성으로 다음 도전 준비
        { // 허브 편성 사용 시작
            var choices = PartyFormation.ReadSavedChoices(save); // 마지막 확정 편성의 독립된 목록 읽기
            return TryCreate(database, save, stageId, choices[0], new ArraySegment<string>(choices, 1, PartyFormation.PassiveSlotCount), out session, out feedback); // 메인과 패시브를 검증한 새 도전
        } // 허브 편성 사용 끝

        public static bool TryCreate(GameDatabase database, SaveData save, string stageId, string mainId, IReadOnlyList<string> passiveIds, out SessionData session, out string feedback) // 선택한 스테이지와 편성으로 새 도전 구성
        { // 입장 정보 검사 시작
            session = null; // 유효한 진입 데이터가 없다면 빈 세션 반환
            var definition = database.GetStage(stageId); // 실제 입장할 스테이지 에셋
            if (definition == null) // 등록되지 않은 스테이지 확인
            { // 스테이지 조회 실패 시작
                feedback = "선택한 스테이지를 찾을 수 없습니다."; // 입장 실패 안내
                return false; // 등록되지 않은 씬 진입 방지
            } // 스테이지 조회 실패 끝
            if (!IsUnlocked(definition, save)) // 현재 진행에서 접근 가능한 스테이지인지 확인
            { // 잠긴 스테이지 안내 시작
                feedback = "아직 열리지 않은 스테이지입니다."; // 챕터 진행 이후 도전 가능 안내
                return false; // 미해금 스테이지의 새 세션 생성 차단
            } // 잠긴 스테이지 안내 끝
            if (!PartyFormation.TryCreateSnapshot(database, save, mainId, passiveIds, out var formation, out var error)) // 실제 보유·성장·대표 스킬 검사
            { // 편성 오류 처리 시작
                feedback = error == PartyFormationError.CharacterUnavailable ? "편성에 사용할 수 없는 캐릭터가 있습니다." : "대표 스킬과 파티 편성을 확인하세요."; // 확인할 편성 항목 안내
                return false; // 유효한 네 자리 없이는 입장 제한
            } // 편성 오류 처리 끝

            var party = new BattleParty(database, formation); // 파티 능력치를 같은 전투 규칙으로 계산
            var candidate = new SessionData // 매번 새 시드와 데이터를 가지는 도전
            { // 신규 도전 값 설정 시작
                stageId = definition.Id, // 등록한 스테이지 식별자
                party = formation, // 확정한 대표 스킬·레벨 사본
                mainCurrentHp = party.MainStats.MaxHp // 편성 패시브를 반영한 최대 체력
            }; // 신규 도전 값 설정 끝
            try // 씬 전환 전에 랜덤 맵 배치 확인
            { // 스테이지 맵 초기화 시작
                _ = new RoomManager(candidate, definition); // 새 도전의 방과 입구 설정
            } // 스테이지 맵 초기화 끝
            catch (Exception failure) when (failure is ArgumentException || failure is InvalidOperationException) // 수정할 수 있는 스테이지 정의 오류
            { // 맵 설정 실패 안내 시작
                feedback = $"스테이지 배치를 확인하세요. {failure.Message}"; // 부정확한 방 구성에서 플레이 시작 금지
                return false; // 정상 맵이 처리될 때까지 허브 유지
            } // 맵 설정 실패 안내 끝
            session = candidate; // 준비한 새 세션 반환
            feedback = ""; // 유효한 스테이지 입장
            return true; // 다음 씬이 수신할 데이터 준비 완료
        } // 입장 정보 검사 끝

        public static bool TryEnter(SessionData session, bool saveNewRun, out string feedback) // 완료된 스테이지 사본을 정식 Gameplay 씬으로 넘김
        { // 씬 입장 요청 시작
            feedback = "스테이지를 열지 못했습니다."; // 연결할 수 없는 씬이나 중복 요청의 안내
            if (session == null || !GameServices.IsReady || GameServices.Scenes.IsLoading || GameServices.Game.HasPendingSession) return false; // 진행 중인 전환과 중복 요청 차단
            if (saveNewRun) // 새 도전의 진입을 먼저 자동 저장
            { // 새 도전 체크포인트 저장 시작
                try // 입장 전 정상 진입점 확보
                { // 새 자동 저장 시작
                    GameServices.Save.SaveCheckpoint(session); // 생성한 전체 맵과 파티를 입장과 함께 확정
                } // 새 자동 저장 끝
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) // 프로필 쓰기 실패 처리
                { // 스테이지 자동 저장 실패 안내
                    feedback = "새 도전을 저장하지 못했습니다."; // 기존 진행이 보존된 상태의 확인 문구
                    return false; // 저장에 실패한 새 도전의 씬 이동 제한
                } // 스테이지 자동 저장 실패 끝
            } // 새 도전 체크포인트 저장 끝
            GameServices.Game.SetPendingSession(session); // Gameplay의 일회 수신 슬롯에 세션 넣기
            if (GameServices.Scenes.Load(SceneNames.Gameplay)) // 정식 Gameplay 씬 로딩 요청
            { // 씬 전환 성공 결과
                feedback = string.Empty; // 새 도전 또는 이어하기 진입 성공
                return true; // 준비된 세션의 Gameplay 전환 시작
            } // 씬 전환 성공 끝
            GameServices.Game.TakePendingSession(); // 요청 실패 시 사용하지 않은 세션 정리
            return false; // 현재 허브에서 다시 요청할 수 있도록 상태 복원
        } // 씬 입장 요청 끝
    } // 입장 처리 끝
} // 스테이지 입장 영역 끝
