# 현재 진행 상황

2026-12-26 기준 · 첫 조립 셀 시험 단계

- **확정** — [기획서](FactoryOperator.md)의 ‘합의한 방향’과 [기술 결정](TechnicalDecisions.md). 개발 기간은 3~4개월 목표다.
- **완료** — 개발 기록 체계 구성과 Unity 루트의 GitHub 이력 연결. [개발 일지](DevelopmentLog.md)
- **공간 초안** — [현장](AssemblyLine.png) · [진단](AssemblyTwin.png) · [48 × 16 m 평면도](AssemblyPlan.svg). 독립 라인 A·B에 각각 세 쌍의 로봇팔, C 부품 공급 컨베이어, 공용 물류 AGV 최대 3대를 제안한다.
- **미확정** — 공장 최종 치수, 첫 미션의 시간과 수량.
- **최신 시험 씬** — [IRB4600Cell](../Assets/01.Scenes/IRB4600Cell.unity). ABB 두 대가 배터리 장착과 위치 검사를 분담한다. [검사 화면](PairedCell.png) · [검증 기록](DevelopmentLog.md)
- **조작** — 자동 모드에서 Tab으로 팔을 선택한다. M으로 수동·자동 전환, 숫자 1~6으로 축 선택, 좌우 방향키로 회전한다. 수동 중 자동 공정은 대기한다. Space는 전체 일시정지, R은 공급을 켜고 주기를 초기화한다.
- **공급 지연 재현** — 투입 중 B로 공급을 끄면 빈 트레이가 도착하고 BATTERY SUPPLY가 표시된다. B를 다시 누르면 재개한다. 투입이 끝난 뒤 바꾼 공급 설정은 다음 주기부터 적용된다.
- **서버 연동** — 프로젝트 루트에서 `dotnet run --project Server/FactoryServer` 실행 후 Play에서 F8로 로컬과 서버 모드를 전환한다. [실행법과 데이터](Architecture.md) · [공급 대기 화면](ServerSupply.png)
- **미구현** — 실제 카메라 영상 처리, 서버의 공정·IK 계산과 출하 저장, 나머지 공정과 게임 기능.

## 다음 작업

제품 ID와 출하 완료 이벤트를 추가하고 서버가 같은 제품을 한 번만 집계하는지 재연결 상황에서 확인한다.
