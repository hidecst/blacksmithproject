# 대장장이 Unity 애니메이션

기존 대장장이 모델에 Meshy의 Unity Humanoid 골격을 적용했다. 기존 T포즈 원본은 보존한다.

| 파일 | 용도 | Unity 설정 |
|---|---|---|
| Blacksmith-Rig.fbx | 리깅된 캐릭터 본체 | Rig → Humanoid → Create From This Model |
| Blacksmith-Idle.fbx | 빈손 대기 | Loop Time |
| Blacksmith-Run.fbx | 빈손 달리기 | Loop Time |
| Blacksmith-CarryIdle.fbx | 운반 대기 | Loop Time |
| Blacksmith-CarryRun.fbx | 운반 달리기 | Loop Time |
| Blacksmith-Pickup.fbx | 창고에서 상자 줍기 | 한 번 재생 |
| Blacksmith-BaseColor.png | 원본 캐릭터 색상 텍스처 | URP 재질의 Base Map |

## Antigravity 적용

모션 FBX를 Humanoid로 가져온다. 같은 골격으로 인식되면 본체 Avatar를 재사용한다. Animator는 실제 이동 여부와 보유 상자 수가 0보다 큰지를 기준으로 대기·달리기 루프 네 가지를 전환한다. 이동은 게임 코드가 제어하며 Apply Root Motion은 끈다. 제자리 재생 시 클립이 밀리면 Animation Import Settings의 Root Transform Position (XZ)을 확인한다.

창고에서 실제로 상자를 긁어모을 때만 Pickup을 한 번 재생한다. 보유 한도는 10개다. 상자는 게임에서 별도 프리팹으로 관리한다. 1차 가안은 양손으로 가슴 앞에 대표 상자 하나를 들고, 정확한 수량은 UI에 표시하는 방식이다. 손에 닿는 위치는 실제 모델을 보고 소켓 또는 양손 IK를 조정한다. 상점 판매 또는 용병 후원으로 마지막 상자가 차감되면 프리팹을 숨기고 현재 이동 여부에 따라 빈손 대기나 달리기로 전환한다. 전환은 짧게 블렌딩하고 반복 클립의 종료를 기다리지 않는다.

Meshy 내보내기와 FBX 파일 형식은 확인했다. Unity에서 Avatar 매핑, 손 접점, 운반 루프의 연결, 발 미끄러짐을 확인해야 한다. 운반 모션은 생성형 초안이다.
