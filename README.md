# 신차원게임 넵튠 VIIR 한글패치

Megadimension Neptunia VIIR(신차원게임 넵튠 VIIR) 비공식 한글패치입니다.

**대상:** Steam판 Megadimension Neptunia VIIR (빌드 3450333)

스토리·대화 15,309개와 메뉴·아이템·도움말 등 11,896개 문구, 그림 속 글자 3,707장을 한국어로 바꿉니다. 동영상 ZIP은 오프닝과 이벤트 영상 11편(파일 14개)의 화면 글자와 자막을 한국어로 바꿉니다.

## 받기

- 본문·그림: [Megadimension-Neptunia-VIIR-Korean-Patch-v1.00.zip](https://github.com/m4k2g1p9-coder/megadimension-neptunia-viir-korean-patch/releases/download/v1.00/Megadimension-Neptunia-VIIR-Korean-Patch-v1.00.zip) (48.6MB)
- 동영상(선택): [Megadimension-Neptunia-VIIR-Korean-Patch-Movie-v1.00.zip](https://github.com/m4k2g1p9-coder/megadimension-neptunia-viir-korean-patch/releases/download/v1.00/Megadimension-Neptunia-VIIR-Korean-Patch-Movie-v1.00.zip) (1.97GB)

두 ZIP은 따로 설치하며 순서는 상관없습니다. 본문·그림만 설치해도 게임을 할 수 있습니다. [Releases](https://github.com/m4k2g1p9-coder/megadimension-neptunia-viir-korean-patch/releases)에서도 받을 수 있습니다.

## 설치

1. Steam 라이브러리에서 게임 우클릭 > 속성 > 언어를 영어로 두세요. 한국어는 영어판 파일 자리에 들어갑니다. 음성은 게임 설정에서 일본어와 영어 중에 고를 수 있습니다.
2. 게임을 완전히 종료합니다.
3. ZIP을 새 폴더에 모두 풉니다. 안에 든 `data.zip`은 풀지 않습니다.
4. `설치.cmd`를 실행하면 "한글패치 설치" 창이 열리고, Steam 라이브러리에서 찾은 게임 폴더가 "게임 설치 폴더" 칸에 채워집니다. 찾지 못했거나 다른 곳에 설치했다면 **[찾아보기...]**로 폴더를 고르거나, 경로를 붙여 넣거나, 게임 폴더를 창 또는 `설치.cmd` 위에 끌어다 놓습니다. 폴더를 확인하고 **[설치]**를 누릅니다.

게임 폴더가 있는 드라이브에 본문·그림은 약 15GB(설치 뒤에는 원본 백업으로 약 13GB), 동영상은 약 4GB의 여유 공간이 필요합니다. 큰 묶음 파일 17개를 다시 만들기 때문에 설치에 몇 분 걸립니다.

되돌리려면 설치한 ZIP의 `원상복구.cmd`를 실행해 창의 **[원상복구]**를 누릅니다. 세이브는 건드리지 않습니다. 설치 상태는 `상태확인.cmd`로 볼 수 있습니다. Steam 업데이트 전에는 먼저 원상복구하세요. 게임 버전이 달라 설치가 멈추면 패치도 새 버전이 필요합니다.

## 알려진 제한

- 동영상 ZIP을 설치하지 않으면 영상 14개는 영어판 그대로 나옵니다.
- 이벤트 2개의 대사 34줄은 번역하지 않아 영어로 나옵니다.
- 영어로만 적힌 장식 그림과 엔딩 스태프롤의 사람·회사 이름은 원본 그대로입니다.
- 일부 메뉴와 확인 창은 글이 길어 칸 끝에 닿거나 넘칠 수 있습니다.
- 게임을 처음부터 끝까지 플레이하며 확인하지는 못했습니다. 글자가 깨지거나 잘린 화면이 있으면 Issues로 알려 주세요.

## 묶음 구성

- 본문·그림 ZIP에 게임 본체는 들어 있지 않습니다. 원본에서 바뀌는 부분만 담은 차분이라 정품 게임이 있어야 설치됩니다.
- 동영상 ZIP에 담긴 영상은 게임 영상에 한글을 넣어 다시 압축한 것으로, 내 PC의 원본 영상이 있어야만 풀리는 형태입니다. 정품 게임이 없으면 볼 수도 설치할 수도 없습니다.
- 원본은 게임 폴더의 `_ko_patch_backup`(본문·그림), `_ko_patch_backup_movie`(동영상)에 보관됩니다.
- `tools/`: 설치기와 묶음을 만드는 코드입니다.

한글 글꼴은 Noto Sans KR. 그림 속 글자에는 Black Han Sans, Do Hyeon, Gaegu, Gowun Batang, Gowun Dodum, Jua, Nanum Brush Script, Nanum Myeongjo, Nanum Pen Script, Sunflower도 썼습니다. 모두 SIL Open Font License 1.1입니다.

비공식 팬 번역입니다. 원작의 모든 권리는 원 저작권자에게 있습니다.
