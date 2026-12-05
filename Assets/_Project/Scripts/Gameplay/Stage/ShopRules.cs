using System; // 판매 상품과 난수 처리
using System.Collections.Generic; // 도전별 진열 목록
using System.Linq; // 중복 없는 추첨과 미판매 상품 검색
using ProjectP.Data; // 저장할 상점과 도전 데이터
using ProjectP.Gameplay.Room; // 상점 전용 시드

namespace ProjectP.Gameplay.Stage // 스테이지 상점 규칙
{ // 상점 영역 시작
    internal enum ShopEffect // 상품의 적용 대상
    { // 상품 효과 목록 시작
        Heal, // 메인 체력 즉시 회복
        Action, // 다음 전투 첫 턴 행동력
        Shield, // 다음 전투 첫 턴 보호막
        Special, // 다음 전투의 첫 보드 특수 보석
        Skill // 다음 전투의 메인 스킬 강화
    } // 상품 효과 목록 끝

    internal static class ShopRules // 진열과 멱등 구매 및 갱신
    { // 상점 로직 시작
        internal const int RefreshPrice = 50; // 1회 갱신 비용
        private static readonly (string Id, string Title, string Detail, int Price, ShopEffect Effect, int Value)[] Products = // 프로토타입 상품 풀
        { // 상품 풀 시작
            ("HEAL_20", "가벼운 치유", "최대 체력 20% 회복", 80, ShopEffect.Heal, 20), // 즉시 회복 상품
            ("HEAL_35", "깊은 치유", "최대 체력 35% 회복", 80, ShopEffect.Heal, 35), // 즉시 회복 상품
            ("NEXT_AP", "행동의 부적", "다음 전투 첫 턴 행동력 +1", 100, ShopEffect.Action, 1), // 첫 턴 행동력 보너스
            ("NEXT_SHIELD", "수호의 부적", "다음 전투 시작 보호막 10%", 100, ShopEffect.Shield, 10), // 보호막 보너스
            ("SPECIAL_PHYSICAL", "물리의 결정", "다음 전투 물리 특수 보석 1개", 120, ShopEffect.Special, (int)GemType.Physical), // 물리 특수 보석
            ("SPECIAL_MAGIC", "마법의 결정", "다음 전투 마법 특수 보석 1개", 120, ShopEffect.Special, (int)GemType.Magic), // 마법 특수 보석
            ("TEMP_SKILL_10", "기술의 메아리", "다음 전투 메인 스킬 효과 +10%", 150, ShopEffect.Skill, 10), // 한 전투의 임시 강화
            ("TEMP_SKILL_15", "기술의 울림", "다음 전투 메인 스킬 효과 +15%", 150, ShopEffect.Skill, 15) // 한 전투의 임시 강화
        }; // 상품 풀 끝

        internal static (string Id, string Title, string Detail, int Price, ShopEffect Effect, int Value) GetProduct(string id) => // 상점 저장의 상품 정보 조회
            Array.Find(Products, item => item.Id == id); // 알 수 없는 상품은 빈 결과

        internal static void Open(SessionData session, RoomData room) // 같은 도전에서 처음 방문한 경우만 진열 생성
        { // 상점 열기 시작
            var existing = session.shopStates.Find(shop => shop?.roomId == room.roomId); // 이전에 보존한 방 진열
            if (existing?.offers?.Count > 0) return; // 재방문과 이어하기의 기존 진열 재사용
            var offers = Draw(session, room.roomId, Array.Empty<string>(), RoomShopProgress.SlotCount, false); // 중복 없는 초기 추첨
            if (existing != null) existing.offers = offers; // 진열이 없는 이전 세션의 빈 목록 보완
            else session.shopStates.Add(new RoomShopProgress { roomId = room.roomId, offers = offers }); // 방별 독립 진열 저장
        } // 상점 열기 끝

        internal static bool CanBuy(SessionData session, RoomShopOffer offer, int maxHp) // 판매 상태와 잔액을 기준으로 구매 가능 판정
        { // 구매 검증 시작
            var product = GetProduct(offer?.itemId); // 저장된 상품의 고유 키 검사
            return offer != null && !offer.purchased && product.Id != null && offer.price > 0 && session.tempCurrency >= offer.price // 이미 산 슬롯과 부족한 잔액 차단
                && (product.Effect != ShopEffect.Heal || session.mainCurrentHp < maxHp); // 회복 가능한 체력일 때만 회복 구매
        } // 구매 검증 끝

        internal static bool Buy(SessionData session, RoomShopProgress shop, int slot, int maxHp, Action<SessionData> persist) // 효과와 차감을 같은 저장으로 확정
        { // 상품 구매 시작
            if (session.gameplayState != GameplayStateType.Shop || shop == null || slot < 0 || slot >= shop.offers.Count) return false; // 실제 상점 슬롯만 구매
            var offer = shop.offers[slot]; // 선택한 현재 상품
            if (!CanBuy(session, offer, maxHp)) return false; // 실제 거래 가능 여부 재검사
            var product = GetProduct(offer.itemId); // 지급할 상품 효과
            var beforeHp = session.mainCurrentHp; // 실패 시 복원할 체력
            var beforeBuffs = session.tempBuffs.Count; // 추가 강화의 위치
            session.tempCurrency -= offer.price; // 구매 재화 차감
            offer.purchased = true; // 이 슬롯 구매 완료 표시
            if (product.Effect == ShopEffect.Heal) session.mainCurrentHp += Math.Min(maxHp - beforeHp, Math.Max(1, (int)((long)maxHp * product.Value / 100))); // 최대 체력을 넘지 않는 즉시 회복
            else session.tempBuffs.Add(new TempBuff { buffId = product.Id, value = product.Value, remainingBattles = 1 }); // 다음 전투까지 도전 세션에 보관
            session.gameplayState = GameplayStateType.Exploration; // 구매와 함께 다음 이동 준비
            try // 방 상태와 재화와 효과의 일괄 저장
            { // 구매 저장 시작
                persist(session); // 완성한 체크포인트 기록
            } // 구매 저장 끝
            catch // 파일 확정에 실패한 구매의 원복
            { // 거래 원복 시작
                session.gameplayState = GameplayStateType.Shop; // 열려 있던 상점 복원
                session.mainCurrentHp = beforeHp; // 원래 메인 체력 복원
                if (session.tempBuffs.Count > beforeBuffs) session.tempBuffs.RemoveAt(beforeBuffs); // 이번 구매 효과만 취소
                session.tempCurrency += offer.price; // 사용한 재화 반환
                offer.purchased = false; // 판매 상태 원복
                throw; // 화면에서 저장 실패 표시
            } // 거래 원복 끝
            return true; // 정상 저장한 구매
        } // 상품 구매 끝

        internal static bool CanRefresh(SessionData session, RoomShopProgress shop) => shop != null && !shop.refreshUsed && session.tempCurrency >= RefreshPrice // 방별 1회와 비용 검사
            && shop.offers.Any(offer => !offer.purchased); // 갱신할 미판매 슬롯 확인

        internal static bool Refresh(SessionData session, RoomShopProgress shop, Action<SessionData> persist) // 판매 완료 슬롯은 유지하며 진열 갱신
        { // 진열 갱신 시작
            if (session.gameplayState != GameplayStateType.Shop || !CanRefresh(session, shop)) return false; // 상점 상태와 갱신 기회 확인
            var previous = shop.offers; // 실패 시 사용할 원래 상품 목록
            var replacement = Draw(session, shop.roomId, previous.Select(offer => offer.itemId), previous.Count(offer => !offer.purchased), true); // 새 상품만 추첨
            var cursor = 0; // 미판매 슬롯에 들어갈 새 상품의 순서
            shop.offers = previous.Select(offer => offer.purchased ? offer : replacement[cursor++]).ToList(); // 구매 위치와 가격 보존
            shop.refreshUsed = true; // 같은 방의 추가 갱신 제한
            session.tempCurrency -= RefreshPrice; // 확정할 갱신 비용
            try // 진열과 비용의 일괄 저장
            { // 갱신 저장 시작
                persist(session); // 변경된 상점 도전 데이터 기록
            } // 갱신 저장 끝
            catch // 파일 확정에 실패한 갱신의 원복
            { // 갱신 원복 시작
                session.tempCurrency += RefreshPrice; // 갱신 비용 반환
                shop.refreshUsed = false; // 갱신 사용 기회 반환
                shop.offers = previous; // 갱신 전 상점 진열 복원
                throw; // 화면에서 저장 실패 표시
            } // 갱신 원복 끝
            return true; // 정상 저장한 갱신
        } // 진열 갱신 끝

        private static List<RoomShopOffer> Draw(SessionData session, int roomId, IEnumerable<string> excluded, int count, bool refresh) // 해당 방의 재현 가능한 상품 추첨
        { // 무작위 진열 생성 시작
            var pool = Products.Where(product => !excluded.Contains(product.Id)).ToList(); // 기존에 진열한 상품을 제외한 후보
            var random = new Random(RunRandom.ShopSeed(session.runSeed, roomId, refresh)); // 지도 및 보드와 독립된 상점 난수
            var offers = new List<RoomShopOffer>(count); // 표시 순서를 보관할 묶음
            for (var i = 0; i < count; i++) // 필요한 슬롯 수만큼 추첨
            { // 단일 상품 추첨 시작
                var index = random.Next(pool.Count); // 후보 묶음의 무작위 위치
                var item = pool[index]; // 현재 슬롯에 들어갈 상품
                offers.Add(new RoomShopOffer { itemId = item.Id, price = item.Price }); // 상품 가격을 세션 진열에 고정
                pool.RemoveAt(index); // 같은 진열에서 상품 중복 제외
            } // 단일 상품 추첨 끝
            return offers; // 추첨 결과 반환
        } // 무작위 진열 생성 끝
    } // 상점 로직 끝
} // 상점 영역 끝
