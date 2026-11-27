## OptiCore v3.4.0_alpha (로컬 릴리스, GitHub 미게시)

**Phase 4-A**: 대시보드 6분할 + 60초 스파크라인.

### ✨ 신규
- **60초 스파크라인** (`SparklineChart` 신규 컨트롤)
  - 시계열 미니 그래프 (Line + Fill 영역)
  - 60초 순환 큐, 테마 색 자동 반영
- **하단 3대 상세 카드** (RAM / 가상 메모리 / CPU)
  - 큰 수치 + 슬림 ProgressBar + 60초 스파크라인
  - 토글 OFF 시 카드 dim (Opacity 0.35)

### 🐛 수정
- XAML 파싱 순서로 인한 NullReferenceException
  - CheckBox 3개 초기값 + Checked 이벤트 동시 사용
  - null guard 추가 (OnGaugeToggleChanged / ApplyGaugeOpacity)

### 📝 비고
- **로컬 릴리스만** (GitHub 미게시)
- v3.4.0_beta (Phase 4-B GPU 센서) → v3.4.0 정식 GitHub 릴리스
- v3.3.0 GitHub 게시물 유지 (히스토리)
