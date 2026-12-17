# 대장장이의 꿈 · 채광 타격 UI 적용 요청

2026-12-17 · Unity 6 URP · 말풍선 및 구루마 적재 표시 개정

광산 상단에서 곡괭이가 타격해 광물이 지급될 때, **이번 한 타격의 실제 지급량**에 맞춰 광산 위에 타격 문구, 구루마 짐칸 위에 적재 수량을 각각 한 번 띄운다. 광물 이름이나 구루마 누적량 대신 이번 틱의 실제 증가량을 사용한다.

## 적용 파일

- **이펙트 개정 패키지**에는 말풍선과 적재 배지 PNG 8종, 최신 스크립트, 정지 미리보기와 모션 GIF가 있다. [Blacksmith-Mining-Hit-FX-V3.zip](https://drive.google.com/file/d/1h-Hlql4fVWhjVyZrs6Ap8Al_x66QSveV/view?usp=drivesdk)
- **채광 V2가 아직 연결되지 않은 경우** ZIP에 든 기존 인수인계 문서에 따라 0.5초 채광 틱, 수량 추첨, 마지막 틱 초과 적재, 곡괭이 연출을 먼저 연동한다. 확률과 용량은 스프레드시트의 `MiningYield` 탭을 참조한다. [Blacksmith-Mining-V2-Unity.zip](https://drive.google.com/file/d/17LcVWFSoezTArkLDNwIK2LOXviM_IR-s/view?usp=drivesdk) · [MiningYield](https://docs.google.com/spreadsheets/d/1cCdFxAZSTz30CsGk3OBge2bNUFk_ZZ1zlNdw7DoReEI/edit#gid=621719830)

## 결과별 효과

| 이번 타격 지급량 | 광산 위 말풍선과 배율 | 구루마 위 |
|---|---|---|
| 1개 · 기본 | 흰색 `Hit!` · 1배 · 눌렸다가 빠르게 부푸는 버블 | `+1` |
| 2개 · 소박 | 노란색 `Good!` · 1.25배 · 버블과 약한 좌우 흔들림 | `+2` |
| 3개 · 중박 | 초록색 `Great!` · 1.5배 · 버블과 더 큰 좌우 흔들림·기울기 | `+3` |
| 4개 · 대박 | 파란색 `Perfect!` · 1.75배 · 파열형 말풍선이 빠르게 내려와 도장처럼 찍히고 짧게 반동 | `+4` |

배율은 등장 연출이 안정됐을 때의 크기다. 광산 효과는 채광 타격과 함께 시작한다. 적재 배지는 약 0.055초 뒤에 짐칸 위에서 튀어 올라 사라진다. 이 지연은 표시용이며 광물 지급 시점을 바꾸지 않는다. 화면과 카메라 위치에는 흔들림을 적용하지 않는다.

## Unity 연결

1. ZIP의 최신 `MiningHitFeedback.cs`로 기존 스크립트를 교체한다. 기존 스크립트의 GUID가 유지되도록 같은 경로의 파일 내용을 덮어쓴다.
2. `Sprites`의 PNG 8장을 `Sprite (2D and UI)`로 임포트한다. Single, Full Rect, Alpha Is Transparency를 사용한다. 기존 `label`에는 광산 말풍선용 Image를, 새 `cartLabel`에는 구루마 배지용 Image를 할당한다. 두 Image를 각기 기존 Screen Space Canvas 아래에 두고 레이캐스트를 끈다. Canvas, 월드 카메라와 Screen Space Camera 모드에서 쓰는 Render Camera도 할당한다.
3. 기존 `hit/good/great/perfect` 슬롯은 각각 `Mining_Hit_Bubble.png`, `Mining_Good_Bubble.png`, `Mining_Great_Bubble.png`, `Mining_Perfect_Bubble.png`로 교체한다. 새 `cartPlusOne/Two/Three/Four` 슬롯에는 `Mining_Cart_Plus1.png`부터 `Mining_Cart_Plus4.png`까지 순서대로 연결한다.
4. 광산 상단은 기존 `miningHitAnchor`를 사용한다. 구루마에는 짐칸 또는 `CargoSocket` 위쪽에 별도 `OreGainFxAnchor`를 둔다. 바퀴가 아닌 짐칸을 따라 움직이게 배치한다. 구루마 외형이 교체되면 현재 외형의 앵커를 사용한다. 쿼터뷰에서 두 라벨이 가까우면 광산 앵커는 위쪽으로, 구루마 앵커는 짐칸의 가까운 쪽으로 조정한다.
5. 인벤토리 지급 성공 직후 아래 호출을 한 번 실행한다. 마지막 틱에서 29개가 33개가 되면 광산에 `Perfect!`, 짐칸에 `+4`가 표시된다. 0개 지급·채광 중단 시에는 호출하지 않는다. 기존 인수인계의 두 인자 호출은 광산 문구만 띄우므로 세 인자 호출로 바꾼다.

```csharp
miningHitFeedback.Play(grantedOreCount, miningHitAnchor, oreGainFxAnchor);
```

## Unity 테스트 및 플레이 녹화

이번 버전에는 구현 후 Unity 테스트와 플레이 영상 녹화까지 포함한다. 채광 V2 ZIP의 이전 문서에 있는 테스트·녹화 제외 안내는 이번 버전에 이 절의 기준으로 갱신한다. 별도 스크린샷은 필요 없다.

| 테스트 항목 | 완료 기준 |
|---|---|
| 타격 효과 네 종류 | 1·2·3·4개 지급 시 광산의 말풍선과 구루마의 `+1/+2/+3/+4`가 각각 정확히 한 번 보인다. `Perfect!`는 도장처럼 찍힌 뒤 반동한다. |
| 타이밍과 중복 표시 | 정상 1배속에서 곡괭이 타격, 광물 지급, UI 표시가 한 번씩 맞물린다. 발판에서 틱 중간에 이탈하면 중단 이후 새 지급이나 새 문구가 나오지 않는다. |
| 마지막 초과 적재 | 광산 Lv.10에서 `29/30`인 상태에 4개가 지급되면 `33/30`, `Perfect!`, 구루마의 `+4`가 표시된다. 발판에 계속 서 있어도 추가 지급이나 문구가 발생하지 않는다. |

- 기존 Unity 테스트가 있다면 채광과 인벤토리 관련 항목을 실행한다. 낮은 확률의 4개 결과는 테스트 씬 또는 테스트 전용 입력으로 재현할 수 있다. 재현에는 테스트 전용 데이터와 별도 저장 슬롯을 사용하고, 사용한 조건을 결과에 기록한다.
- 세로 화면의 1배속 플레이를 MP4 한 개로 남긴다. 광산 말풍선과 구루마 적재 배지 네 쌍, `29/30 → 33/30` 이후 채광 정지가 영상에서 읽히게 구성한다. 특정 결과를 재현하도록 설정했다면 해당 구간을 완료 보고에 적는다. 기존 Drive `BlackSmith/record` 폴더에 `Blacksmith-Mining-Hit-FX-V3-Demo.mp4`로 올린다.
- 완료 보고에는 적용한 씬 또는 프리팹, 변경 파일, 테스트 항목별 결과, 영상 링크와 주요 타임스탬프를 남긴다.

ZIP의 PNG와 스크립트 및 GIF는 준비되어 있으며, 이 인수인계 시점에 Unity 통합은 확인하지 않았다.
