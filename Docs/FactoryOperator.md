# Factory Operator | 스마트팩토리 기획서 v0.3

플레이어는 AGV 조립 공장의 교대 책임자다. 관제 화면에서 생산 지연의 원인을 찾고 현장에서 설비를 복구한다. 완성된 AGV를 납품할지, 다음 주문을 위해 공장에 남길지 결정한다.

## 합의한 방향

| 항목 | 결정 |
| --- | --- |
| 포트폴리오 | 디지털트윈 50% · 게임 50% |
| 시점 | 탑다운 관제와 1인칭 현장 전환 |
| 미술 | 사실적인 산업 현장 |
| 제품 | 무인 운반차 AGV |
| 건설 | 지정 구역에 설비 설치 및 확장 |
| 핵심 설비 | 6축 산업용 로봇팔 최소 1대, 관절 제어와 역운동학(IK), 자동 운전 |
| 연동 | 별도 C# .NET 가상 설비 서버와 Unity 클라이언트 |
| 기간 | 3~4개월 |

이하 내용은 1인 개발과 Windows 로컬 실행을 가정한 초안이다. 실제 장비 연결은 이번 범위에서 제외하고 시연 화면에 가상 설비 데이터임을 표시한다.

## 첫 미션 — 첫 출하까지 10분

목표는 10분 안에 검사에 합격한 AGV 3대를 출하하는 것이다. 시간과 수량은 첫 플레이 테스트에서 조정한다.

1. **관찰** — 첫 AGV는 자동 생산된다. 관제 화면에서 주문 잔량, 최근 사이클 시간, 다음 출하 예상 시각을 확인한다.
2. **진단** — 두 번째 차체가 도착하면 로봇이 대기한다. 배터리 공급대는 비어 있고 창고에는 재고가 있다. 설비를 선택하면 자동 운전 조건 중 ‘배터리 감지’만 꺼져 있다.
3. **개입** — 현장으로 전환해 예비 배터리 트레이를 공급하거나, 비용을 내고 긴급 공급을 요청한다. 직접 공급은 시간이 들고 긴급 공급은 순이익이 줄어든다. 센서가 켜지면 자동 운전을 재개한다.
4. **결과** — 밀린 차체가 처리되며 예상 출하 시각이 바뀐다. 마지막 합격품 출하 시 정시 납품 여부, 순이익, 자재 대기 시간을 보여준다. 실패하면 같은 조건으로 재도전할 수 있다.
5. **성장** — 다음 주문부터 완제품 한 대를 내부 물류에 배정할 수 있다. 출하 수량은 늘지 않지만 지정 구역에 설치한 공급 도크로 배터리를 자동 운반한다. 도입 전후의 자재 대기 시간을 비교한다.

첫 시연에서는 같은 사건을 재현할 수 있도록 두 번째 차체 도착을 기준으로 공급 지연을 발생시킨다. 로봇의 대기는 실제 가상 센서 조건으로 결정한다.

## 조립동 공간 설계 v0.3 · 양측 로봇 배치안

![현장 관제 시점](AssemblyLine.png)
![같은 시점에서 선택한 로봇의 궤적 확인](AssemblyTwin.png)
![48 × 16 m 설비 배치 기준](AssemblyPlan.svg)

이미지는 시점과 소재를 위한 컨셉이다. 대수와 좌표는 평면도를 따른다. 남서쪽 바닥을 원점으로 동쪽 +X, 북쪽 +Z, 위쪽 +Y이며 1 Unity 단위는 1 m다. A와 B는 독립 생산라인이다. 각각 중앙 이송대의 양쪽에 6축 팔을 세 대씩 두어 총 12대를 구성한다.

| 라인별 팔 번호 | A / B의 X(m) | 북측 홀수 팔 | 남측 짝수 팔 |
| --- | --- | --- | --- |
| 01 · 02 | 7 / 31 | 배터리 파지와 장착 | 장착 위치 촬영 |
| 03 · 04 | 12 / 36 | 상부 커버 배치 | 체결 공구 이송 |
| 05 · 06 | 17 / 41 | 외관 스캔 | 전원 검사 단자 접촉 |

차체 중심 Z=7, 북측 베이스 Z=8.5, 남측 베이스 Z=5.5다. 각 베이스에서 정면 차체 중심까지 1.5 m다. A01의 배터리 파지점은 (5.5, 9), B01은 (29.5, 9)로 가정한다. 반경 2.2 m를 기준으로 맞은편 팔과 작업 영역이 겹친다. 첫 구현에서는 같은 쌍의 한 팔이 중앙에서 빠지고 복귀 신호가 확인되어야 다음 팔이 진입한다. 서로 다른 공정은 별도 차체에서 동시에 진행한다.

**물류와 미션** — 북측 C 컨베이어 인계점과 창고에서 공용 AGV 최대 3대가 두 도크로 부품을 보낸다. 남측 보행로의 예비 트레이는 이송대 아래를 지나 같은 공급대로 연결한다. 첫 미션은 A라인에서 시작한다. B 가동 후 마지막 배터리를 두 라인이 함께 요청하면 납기와 대기 시간을 보고 우선순위를 정한다. 이전 북동쪽 확장 구역은 공용 순환로에 사용한다.

**관제 연출** — 기본 화면은 주황색 암, 회색 작업대, 노란 지그와 펜스, 부품 랙을 보여준다. 선택한 팔에만 청록색 윤곽선을 표시한다. 진단 모드에서도 카메라와 선택 ID를 유지하고 주변을 청색 선으로 단순화한다. 노란 점선은 그리퍼 끝점의 이동 기록이다. J1~J6, 대기 사유, 상대 팔의 복귀 신호를 함께 보여준다.

**구현 순서** — A01의 6축 IK와 파지를 먼저 검증한다. A02와의 순차 진입, A라인 3개 공정, B 복제 순으로 확대한다. 나머지 팔은 우선 관절별 사전 지정 자세를 보간한다. 두 라인 동시 실행 시 프레임 시간과 서버 동기화 지연을 측정한다. 12대는 목표 배치이며 구현 실적이 아니다.

### 참고 사례

- [KUKA Toledo](https://www.kuka.com/en-us/industries/solutions-database/2016/04/solution-systems-toledo-production)의 차체 치수 측정과 후속 로봇·지그 연계를 참고했다. 장착 검사 결과가 다음 공정의 진입 조건이 된다.
- [BMW Virtual Factory](https://www.press.bmwgroup.com/global/article/detail/T0450699EN/bmw-group-scales-virtual-factory?showMedia=photo)의 가상 충돌 검증을 참고해 차체 이동과 팔 복귀를 함께 시험한다. 이 배치의 치수와 팔 수는 게임용 제안이다.

<details><summary>내장 image_gen 생성 프롬프트 · 사용자 제공 이미지 참조</summary>

Transform the four industrial reference pictures into ONE new full bleed high fidelity 16:9 realtime 3D digital twin viewport of a dense AGV production line. Most like first image camera and second image layout. No collage, no headlines, no UI panels, logos, letters or text. Elevated oblique close camera from a maintenance catwalk looking down along the line diagonally from lower right to upper left. Fill the frame with industrial machinery. One central white transfer conveyor of yellow locating jigs with compact rectangular silver metal AGV bases with small black wheels and visible batteries in successive assembly stages. Exactly three successive opposing PAIRS of industrial safety orange six axis arms with black joints on tall square light gray steel pedestals, one on either side at each station, SIX arms in the foreground bay. Varied purposeful poses, gripper lowering a black battery, bolt spindle, inspection camera. One nearest left arm has a fine luminous cyan selection contour hugging its entire silhouette, still orange inside. Behind this bay a second similar line recedes into the distance. Crisp dark gray nonslip steel service plates, realistic cables, detailed pneumatic clamps, silver aluminum extrusion gates with a slim secondary belt and gray bins, yellow railings, tightly packed parts racks and white mesh fencing at edges. Dense, engineered and believable, cool overhead lights, high contrast graphite floor. No sparks, no empty floor, no human, no passenger cars. Do not include browser elements.

Edit the first image into its diagnostic digital twin mode inspired by the second reference's right side. Maintain the first image's EXACT camera and equipment arrangement: same robots, same perspective, same scene. Full screen single view. Render the entire production line and architecture in deep navy-blue CAD ghost surfaces with precise fine luminous cyan engineering contour edges showing mechanical geometry, faded darker distant background. ONLY the selected foreground left robot arm remains solid orange with its real black cable, vivid cyan contour, and the black battery in its gripper. Show a single thin dotted golden curved tool trajectory from the left parts tray toward the gripper. Clean, beautiful, high contrast engineering visualization, no text, no icons, no charts, no headers, no panels, no split, no welding, no fire, no human.

</details>

<details><summary>이전 조립동 공간 설계 v0.2 · 단일 팔 배치</summary>

![동쪽 증설 후 두 조립라인이 가동되는 모습](FactoryConceptEast.png)

![48 × 16 m 조립동 평면도](FactoryPlanEast.svg)

남서쪽 원점과 기존 A라인을 유지하고 동쪽으로 24 m를 증설한다. 총 48 × 16 m(768 m²)다. 면적과 설비 수를 늘리는 방향에 맞춰 다음 구성을 제안한다. +X는 동쪽, +Z는 북쪽이며 1 Unity 단위는 1 m다.

| 설비 | 배치와 역할 |
| --- | --- |
| A · 서측 조립 | X 0~24 m. 차체 투입부터 출하까지 6축 로봇팔 한 대가 배터리 장착을 담당한다. |
| B · 동측 조립 | X 24~48 m. A와 같은 설비를 동쪽으로 24 m 옮겨 한 세트 더 설치한다. 별도 차체 투입, 로봇팔, 검사대, 출하 지점, 현장 조작반을 둔다. |
| C · 보조 컨베이어 | 북쪽에서 부품 컨테이너를 서쪽 인계점으로 보낸다. 물류 AGV가 받아 A 또는 B 도크에 공급한다. |
| 공용 동선 | 북쪽은 물류 AGV 3대의 순환로, 남쪽은 관제실에서 양쪽 조작반까지 연결된 보행로다. 북동쪽 6 × 5 m는 확장용으로 남긴다. |

| XZ 좌표(m) | 베이스 R | 파지 P | 장착 Q |
| --- | --- | --- | --- |
| A | (11, 7.5) | (10, 8.5) | (12, 6) |
| B | (35, 7.5) | (34, 8.5) | (36, 6) |

두 셀 모두 수평 거리는 파지 1.41 m, 장착 1.80 m다. 가정한 반경 2.2 m 안에 있으며 실제 작업 자세와 높이 간섭은 별도 검증한다.

**운영 시나리오** — 첫 미션은 A만 가동하고 예비 트레이로 공급 지연을 해결한다. 이후 B를 가동하고 공용 물류를 확장한다. 두 라인이 남은 배터리 한 개를 동시에 요청하면 관제 화면에서 주문 마감과 대기 시간을 비교해 우선 공급할 라인을 고른다. 한쪽을 정지해도 다른 쪽은 독립 운전한다. 내부 배정한 완제품으로 물류 AGV를 최대 3대까지 늘린다.

<details><summary>확장 컨셉 이미지 생성 기록 · 내장 image_gen · 기존 컨셉 참조</summary>

Create a new wide panoramic realistic 3D game environment concept of the expanded version of the reference factory. Zoom far out and raise the camera to a high oblique overview from the south looking north. Show the ENTIRE long hall, double its width to the RIGHT, 48m east west by 16m deep. Exactly TWO separate full AGV assembly lines arranged end-to-end side by side across the width of the picture, like two repeated bays LEFT and RIGHT, with clear space between the lines. Each has its own straight east-west roller conveyor, open low white wheeled AGV chassis, fenced cell with exactly ONE bright orange industrial 6-axis robot arm manipulating a black battery, and silver inspection gantry. TWO large orange arms total, equally visible, one at quarter width and one at three-quarter width. The right bay is operating too. Along back wall a common turquoise marked logistics lane with small white mobile robots and blue storage racks, plus a short separate conveyor carrying gray parts totes at back right. Empty marked expansion spot beyond. Uninterrupted mint green pedestrian aisle across foreground with two operator terminals, glass control room at far lower left. Preserve the sunlit steel truss architecture, tall windows, yellow safety fences, concrete floor, realistic proportions and sophisticated natural light of reference. Readable wide architectural establishing shot, no inset, no UI, no text, no people, no branding.

</details>

<details><summary>이전 조립동 공간 설계 v0.1 · 서측 원형</summary>

![남쪽 관제실에서 바라본 조립동 컨셉](FactoryConcept.png)

![조립동 평면 배치와 로봇 작업점](FactoryPlan.svg)

컨셉은 채광, 소재와 시선 방향을 보여준다. Unity 배치는 평면도를 기준으로 한다. 남서쪽 바닥이 원점이며 동쪽은 +X, 북쪽은 +Z, 위쪽은 +Y다. 1 Unity 단위를 1 m로 가정한다.

- **24 × 16 m** 공간 중앙에서 차체가 서쪽에서 동쪽으로 이동한다. 검사 실패 시 북쪽 보류대로 보낸다. 북동쪽 6 × 5 m는 확장용으로 비워 둔다.
- **첫 미션**에서는 남쪽 관제실에서 예비 트레이 투입구까지 걸어간 뒤 조작반에서 재개한다. 예비 트레이는 차체 컨베이어 아래로 통과해 리프트로 파지점에 도착하는 구상이다. 높이 간섭은 배치 테스트에서 확인한다.
- **도크 설치 후** 북쪽 AGV가 창고에서 공급 도크까지 운반한다. 수동 공급과 자동 공급은 같은 파지점과 배터리 감지 신호를 공유한다. 컨셉 이미지는 도크 설치 후 모습이다.
- **로봇 셀**의 XZ 좌표는 베이스 R(11, 7.5), 파지 P(10, 8.5), 장착 Q(12, 6)이다. 수평 거리 1.41 m와 1.80 m는 가정한 2.2 m 이내다. 모델 선정 후 작업 높이, 그리퍼 길이와 방향, 관절 한계, 이송 중 간섭을 검증한다.

<details><summary>컨셉 이미지 생성 기록 · 내장 image_gen</summary>

Wide landscape cinematic realistic 3D game environment concept, Unity industrial simulation. Elevated three-quarter view from a south observation gallery looking north inside a compact sunlit modern AGV factory. Center hero: ONE large vivid orange articulated six-axis industrial robot arm bolted on a plinth with a mechanical gripper holding a rectangular black battery module just above an open low white wheeled AGV chassis on a straight left-to-right roller conveyor. Yellow posts and charcoal mesh fencing frame this cell without hiding the arm. Battery feeder behind the arm. Left chassis entry, right inspection gantry and shipping bay. In back a teal painted logistics loop with a small white autonomous flat cart near blue battery racks at back left, a clean empty striped expansion bay back right. Foreground left edge glass control booth with monitors and a mint pedestrian walkway across foreground. Cool graphite columns, white insulated walls, tall clerestory windows, gentle long shadows, matte concrete, crisp practical details, readable uncluttered layout, premium architectural visualization, no HUD, no logos, no text, no people, no extra robot arms.

</details>

</details>

</details>

## A와 B 각 생산라인의 공정

| 공정 | 동작과 완료 조건 | 관제 표시 |
| --- | --- | --- |
| 차체 투입 | 바퀴와 구동부가 조립된 차체를 컨베이어로 이송하고 작업 위치에서 정지 | 대기 수량, 차체 감지 |
| 배터리 공급 | 창고에서 공급대로 트레이 이동 | 창고 재고, 공급대 감지 |
| 로봇 조립 | 차체 정지와 부품 감지 확인 후 접근 → 파지 → 상승 → 이송 → 삽입 → 해제 → 복귀 | J1~J6, 그리퍼, 현재 단계, 대기 사유 |
| 커버 체결 | 장착 위치 검사 통과 후 커버 배치와 체결 동작을 순서대로 수행 | 위치 검사, 체결 완료 |
| 검사 | 외관과 가상 전원 시험 결과 확인. 불합격품은 보류 처리 | 합격 수량, 보류 사유 |
| 출하 또는 내부 배정 | 제품 ID마다 한 번만 처리 | 납품 실적, 내부 운용 대수 |

관제에서 선택한 설비는 현장에서도 강조한다. 현장에서는 울타리 밖 조작반에서 로봇을 조작한다. 체결은 공구 동작과 완료 신호로 표현하고 나사산 물리와 배선은 생략한다.

## 로봇팔 검증 기준

- 모델 선정 직후 축별 피벗, 회전 방향, 관절 한계, 그리퍼 끝점과 두 작업 지점의 도달 가능성을 확인한다.
- 수동 모드에서 J1~J6을 개별 조작하고 목표 좌표 이동을 시험한다. IK 해가 없거나 한계를 넘으면 마지막 유효 자세를 유지하고 원인을 표시한다.
- 자동 모드에서 파지가 성공해야 부품이 따라간다. 모드 전환 중 수동 명령과 자동 명령이 겹치지 않게 한다.
- 가상 비상정지 시 이송을 정지하고 파지 상태를 유지한다. 해제 후 명시적 복구 명령으로 부품 상태를 확인하고 원점 복귀를 진행한다. 자동 재시작은 하지 않는다.
- 정상 10회 연속 운전에서 부품 누락과 중복이 없어야 한다. 이송 중 정지, 공급대 비움, 도달 불가 좌표도 각각 시험한다.

## 데이터와 제어

Unity 6000.7.1f1과 기존 URP, Input System을 유지한다. [로컬 WebSocket 첫 연동](Architecture.md)은 공급 제어와 상태 전송까지 구현했다. 아래는 최종 목표다.

| 구성 | 역할 |
| --- | --- |
| .NET 가상 설비 서버 | 공정 순서, 가상 센서, 관절 운동과 IK, 파지 대상, 제품 식별자, 명령 승인 및 거부 |
| Unity 3D | 서버 관절값을 보간해 표시하고 파지 대상과 제품 위치를 동기화한다. 시점과 조작 입력을 처리한다. |
| Unity 게임 | 주문, 비용, 보상, 도크 설치를 관리한다. 서버가 확정한 출하 기록으로 실적을 집계한다. |

서버는 순번과 시각을 붙인 상태를 전송한다. Unity는 명령 ID와 설비 ID를 보내고 승인 결과를 표시한다. 연결이 끊기면 마지막 화면에 통신 끊김을 표시하고 제어를 잠근다. 재접속 시 전체 상태와 출하 기록을 받아 누락 및 중복 집계를 확인한다.

## 에셋 우선순위

1. **동작 검증용** — 축이 분리된 6축 로봇팔, 그리퍼, 배터리, AGV 차체, 짧은 컨베이어. 단순 형상으로 먼저 검증한다.
2. **플레이용** — 트레이, 창고 선반, 조작반, 센서, 경광등, 검사대, 출하 구역, 공급 도크.
3. **공간 완성용** — 공장 벽체와 트러스, 안전 펜스, 바닥 동선, 설비 번호판, 작업등. 외부 모델은 사용권과 배포 조건을 확인한다.

## 개발 순서와 완료 기준

| 기간 | 결과물 | 통과 기준 |
| --- | --- | --- |
| 1~2주 | 로봇 시험 셀 | 서버의 6축 값과 Unity 자세가 일치하고 두 작업점에 도달한다. |
| 3~4주 | 자동 조립 | 배터리 이송 10회, 정지와 복구, 통신 재연결을 검증한다. |
| 5~6주 | 생산라인 한 줄 | 투입부터 검사와 출하까지 제품 ID를 추적한다. |
| 7~8주 | 첫 미션 | 관제와 현장을 오가며 공급 지연을 해결하고 정산까지 진행한다. |
| 9~10주 | 동측 증설과 재투자 | A 셀을 재사용해 B 독립 운전과 C 공급 우선순위를 시험하고 AGV 배정 전후 대기 시간을 비교한다. |
| 11~12주 | 포트폴리오 빌드 | 새 실행 환경에서 서버와 게임을 실행하고 첫 미션을 완주한다. |
| 13~16주 | 여유 기간 | 조작감, 조명, 성능, 예외 복구를 다듬고 시연 영상을 제작한다. |

일정이 부족하면 추가 라인, 제품 종류, 돌발 사건 수부터 줄인다. 로봇 제어, 데이터 동기화, 플레이어의 선택과 결과는 첫 빌드에 유지한다.
