# 장비 상자 5등급 | Unity 적용

기존 철제 상자 메시를 공유한다. 구리·은·금·미스릴은 같은 UV에 대응하는 Base Color 텍스처를 사용하며 나무 부분은 원본 색을 유지한다. GLB 폴더에는 신규 4종의 텍스처 내장 미리보기 모델이 있다.

| 등급 | ItemIdx | 기존 철제 상자 기준으로 바꿀 Base Map |
|---|---:|---|
| 철 | 201001001 | IronCrate-BaseColor.png |
| 구리 | 201002001 | CopperCrate-BaseColor.png |
| 은 | 201003001 | SilverCrate-BaseColor.png |
| 금 | 201004001 | GoldCrate-BaseColor.png |
| 미스릴 | 201005001 | MithrilCrate-BaseColor.png |

## Antigravity 작업

1. 기존 철제 상자 프리팹의 MeshFilter, 스케일, 피벗과 콜라이더를 재사용한다. Unity 프로젝트에 철제 상자 메시가 없다면 Unity/IronCrate.fbx를 가져온다.
2. 철제 상자에 사용한 URP Material을 등급별로 복제하고 위 PNG를 Base Map에 지정한다. Base Color Tint는 흰색, PNG의 sRGB는 켠다. 기존 알베도 위에 다시 색을 곱하면 의도한 색과 달라진다.
3. ItemIdx에 맞춰 재질을 선택한다. 제작 적재대, 운반, 판매·후원에 같은 등급 매핑을 사용한다. 기존 철제 상자 ID와 프리팹은 계속 사용한다.

원본에서 나무가 따뜻한 갈색이고 금속이 회색인 점을 이용해 금속 영역을 구분했다. 텍스처는 Base Color이며 물리 기반 금속도나 거칠기 맵은 포함하지 않는다.
