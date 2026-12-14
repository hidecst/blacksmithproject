# 대장장이의 꿈 - 초기 맵 바닥 텍스처

PNG 3종, 각 1024×1024, RGB Base Color(sRGB). 2×4 반복 미리보기로 경계의 시각적 연속성을 확인했다.

| 파일 | 용도 | 재질 |
|---|---|---|
| Grass-BaseColor.png | 기본 잔디 지형 | Grass |
| Dirt-BaseColor.png | 네 시설을 잇는 흙길 | Dirt |
| StonePlaza-BaseColor.png | 중앙 광장 | StonePlaza |

## Unity 적용

- Universal Render Pipeline/Lit 재질 또는 Terrain Layer의 Base Map에 PNG 지정.
- Texture Type Default, sRGB On, Wrap Mode Repeat, Mip Maps On. 모바일 빌드에서 필요한 경우 Max Size 512로 낮춘다.
- 기본 텍스처 한 타일당 표현 크기는 인게임 캐릭터 비율에 맞춰 조절한다. 돌바닥의 돌 하나가 대장장이의 발보다 과하게 크지 않도록 맞춘다.
- 잔디는 맵 전체에 반복 적용하고 흙길과 중앙 돌바닥을 별도 지형 레이어 또는 면에 적용한다. 시설 발판 위치와 콜라이더, 기존 이동 로직을 유지한다.
- Skybox와 방향광은 Unity에서 설정한다. 네 시설만 배치하며 창고와 추가 환경 소품은 현재 제외한다.
- 이 패키지는 Base Color만 제공한다. Normal, Height 등 별도 맵은 없다. 첫 구현용으로 낮은 금속도와 거칠고 무광에 가까운 재질을 사용한다.
