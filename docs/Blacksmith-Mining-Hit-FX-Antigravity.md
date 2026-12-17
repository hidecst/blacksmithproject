# 대장장이의 꿈 · 채광 타격 UI 적용 요청

2026-12-17 · Unity 6 URP · 안티그래비티 인수인계

광산 상단에서 곡괭이가 타격해 광물이 지급될 때, **이번 한 타격의 실제 지급량**에 맞춰 문구를 한 번 띄운다.

## 적용 파일

- **타격 UI 패키지**에는 투명 PNG 4종, `MiningHitFeedback.cs`, 모션 비교 GIF가 들어 있다. 아래 링크의 ZIP을 기준으로 적용한다. [Blacksmith-Mining-Hit-FX.zip](https://drive.google.com/file/d/1m8S0JXlQggJZ0quLAnJY16xRVDo50Fng/view?usp=drivesdk)
- **채광 V2가 아직 연결되지 않은 경우** ZIP에 든 기존 인수인계 문서에 따라 0.5초 채광 틱, 수량 추첨, 마지막 틱 초과 적재, 곡괭이 연출을 먼저 연동한다. 확률과 용량은 스프레드시트의 `MiningYield` 탭을 참조한다. [Blacksmith-Mining-V2-Unity.zip](https://drive.google.com/file/d/17LcVWFSoezTArkLDNwIK2LOXviM_IR-s/view?usp=drivesdk) · [MiningYield](https://docs.google.com/spreadsheets/d/1cCdFxAZSTz30CsGk3OBge2bNUFk_ZZ1zlNdw7DoReEI/edit#gid=621719830)

## 결과별 효과

| 이번 타격 지급량 | 문구와 색상 | 기준 배율 | 애니메이션 |
|---|---|---:|---|
| 1개 · 기본 | 흰색 `Hit!` | 1배 | 버블처럼 부풀어 오르면서 위로 뜬다. |
| 2개 · 소박 | 노란색 `Good!` | 1.25배 | 버블 모션에 약한 좌우 흔들림을 더한다. |
| 3개 · 중박 | 초록색 `Great!` | 1.5배 | 버블 모션에 중간 강도의 좌우 흔들림을 더한다. |
| 4개 · 대박 | 파란색 `Perfect!` | 1.75배 | 큰 글자가 아래로 내려와 도장처럼 찍힌다. 눌린 뒤 짧게 반동하고 제자리에서 사라진다. |

배율은 모션이 안정된 상태의 스프라이트 높이 기준이다. Canvas 기준 기본 높이는 46, 재생 시간은 0.46초로 시작한다. 흔들림은 해당 글자 Image에 적용한다. 대박은 약 0.09초에 앵커 위치를 찍는다.

## Unity 연결

1. 기존 타격 UI가 있다면 `MiningHitFeedback.cs`를 ZIP의 버전으로 교체하고 기존 직렬화 참조를 재사용한다. 첫 연결이면 PNG 4장을 `Sprite (2D and UI)`로 가져온다. Single, Full Rect, Alpha Is Transparency를 적용한다. PNG는 같은 높이로 제작했으며 런타임 코드에서 배율을 한 번 적용한다.
2. 기존 Screen Space Canvas의 FX 레이어 아래에 `Image`를 하나 둔다. `MiningHitFeedback`에 Canvas, Image, 인게임 월드 카메라를 할당하고 Hit → Good → Great → Perfect 슬롯에 각각의 스프라이트를 연결한다. Image의 Raycast Target을 끈다. Screen Space Camera 구성이라면 Canvas의 Render Camera도 연결한다.
3. 광산 프리팹에서 곡괭이 모션보다 살짝 위에 UI 표시용 Transform을 배치한다. 업그레이드 때 외형을 교체하는 구현이라면 앵커를 광산의 상위 루트에 두거나 교체된 외형의 앵커를 다시 연결한다.
4. 기존 `MineStation` 채광 틱의 인벤토리 지급 성공 직후에 아래처럼 호출한다. 지급 실패나 중단에는 호출하지 않는다. 곡괭이 애니메이션 이벤트에서 같은 UI를 중복 호출하지 않는다.

```csharp
miningHitFeedback.Play(grantedOreCount, miningHitAnchor);
```

5. `grantedOreCount`에는 보유 총량과 구분되는 **이번 틱에서 실제로 추가한 수량**을 넘긴다. 예를 들어 Lv.10에서 29/30 상태로 4개를 지급해 33/30이 되면 `Play(4, miningHitAnchor)`를 호출한다. 이후 적재가 가득 찬 상태에서는 새 연출이 시작되지 않는다. 한 이미지에서 다음 타격 효과가 시작되면 이전 표시를 교체한다.

## Unity 테스트 및 플레이 녹화

이번 버전에는 구현 후 Unity 테스트와 플레이 영상 녹화까지 포함한다. 채광 V2 ZIP의 이전 문서에 있는 테스트·녹화 제외 안내는 이번 버전에 이 절의 기준으로 갱신한다. 별도 스크린샷은 필요 없다.

| 테스트 항목 | 완료 기준 |
|---|---|
| 타격 효과 네 종류 | 1·2·3·4개 지급에 각각 문구, 색상, 기준 크기, 모션이 맞는다. 특히 `Perfect!`가 표시 위치에 찍힌 뒤 짧게 반동한다. |
| 타이밍과 중복 표시 | 정상 1배속에서 곡괭이 타격, 광물 지급, UI 표시가 한 번씩 맞물린다. 발판에서 틱 중간에 이탈하면 중단 이후 새 지급이나 새 문구가 나오지 않는다. |
| 마지막 초과 적재 | 광산 Lv.10에서 `29/30`인 상태에 4개가 지급되면 `33/30`과 `Perfect!`가 표시된다. 발판에 계속 서 있어도 추가 지급이나 문구가 발생하지 않는다. |

- 기존 Unity 테스트가 있다면 채광과 인벤토리 관련 항목을 실행한다. 낮은 확률의 4개 결과는 테스트 씬 또는 테스트 전용 입력으로 재현할 수 있다. 재현에는 테스트 전용 데이터와 별도 저장 슬롯을 사용하고, 사용한 조건을 결과에 기록한다.
- 세로 화면의 1배속 플레이를 MP4 한 개로 남긴다. 네 종류의 효과와 `29/30 → 33/30` 이후 채광 정지가 영상에서 읽히게 구성한다. 특정 결과를 재현하도록 설정했다면 해당 구간을 완료 보고에 적는다. 기존 Drive `BlackSmith/record` 폴더에 `Blacksmith-Mining-Hit-FX-Demo.mp4`로 올린다.
- 완료 보고에는 적용한 씬 또는 프리팹, 변경 파일, 테스트 항목별 결과, 영상 링크와 주요 타임스탬프를 남긴다.

ZIP의 PNG와 스크립트 및 GIF는 준비되어 있으며, 이 인수인계 시점에 Unity 통합은 확인하지 않았다.
