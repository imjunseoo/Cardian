# NPC 초상 다시 그리기 — GPT 의뢰서 (2026-11-27)

리에트를 뺀 NPC 초상을 GPT로 새로 그린 뒤, 메인 세션이 **Chunckxel**로 진짜 도트로 바꿔 게임에 넣는다.

## 이 폴더
| 파일 | 내용 |
|---|---|
| `style_ref_riet_v6.png` | **화풍 기준**(사용자 샘플 → 지금 게임 리에트 초상). GPT에 같이 올린다 |
| `current/portrait_<id>.png` | 지금 게임 초상(112×112 원본) |
| `current/portrait_<id>_x4.png` | 같은 그림 4배(GPT에 참고로 올릴 때) |
| `current_all.png` | 지금 초상 한눈에(왼쪽부터 리에트·헬다·모아·도윈·토르벤·미나·보로·구룩·미렐) |
| `gpt_out/` | GPT 결과를 여기에 넣어 주세요. 파일 이름은 `<id>.png`(예: `helda.png`) |

## 돌려받은 뒤 (메인이 함)
1. `gpt_out/<id>.png` → Chunckxel(칸 크기를 그림마다 재서 수동 지정, 리에트 v6는 8.5px) → 진짜 도트 격자
2. 단색 배경 → 투명, 게임 팔레트에 맞춤, 112×112로 맞춤(얼굴은 오른쪽을 봄)
3. `Assets/Art/Portraits/portrait_<id>.aseprite` 교체(`neutral` 태그 2프레임: 눈 뜸 3000ms / 깜빡임 120ms) → 빌드 → 대화 화면 캡처로 확인

---

## GPT에 줄 공통 프롬프트
처음 한 번 `style_ref_riet_v6.png`와 함께 보내고, 그다음은 인물별 프롬프트만 이어서 보내면 된다.

```
I'm making character portraits for a 2D fantasy pixel-art RPG. Match the attached reference image exactly in style:
- anime-style pixel art bust portrait, chunky visible pixels (about 110-130 pixels across the whole image),
  clean dark 1-2 px outlines, flat cel shading with 2-3 tones per material, no gradients, no blur, no anti-aliasing,
  no dithering noise, no painterly texture
- bust from mid-chest up, the character turned three-quarters and looking toward the RIGHT side of the image
- one flat solid background colour #2B2640 (no pattern, no vignette, no frame, no text, no signature)
- square image, the head and shoulders fill the frame, nothing cut off at the top of the head
- calm, slightly muted fantasy palette like the reference (dusty blues, warm browns, soft skin tones)
Make one character per image. I'll describe each character next.
```

## 인물별 (설정 근거: `Docs/STORY/00_bible.md` 4.2~4.3)

### helda — 헬다 (모른힐 지부장)
- **컨셉**: 예순 넘은 외팔 노검사. 리에트의 스승 오르딘의 옛 동료. 짧은 백발, 이마에서 눈 옆을 지나 광대까지 내려오는 칼자국, **왼쪽 소매를 접어 핀으로 고정**(왼팔이 없음). 하게체로 말하고 껄껄 웃는다. 무겁지만 다정한 어른. 지부장실 책상에 술병 둘.
- **지금 초상의 문제**: 모아 초상을 고쳐 만든 거라 젊어 보이고 리에트와 닮았다. 가장자리가 잘린 곳도 많다.
- ⚠ 성별은 설정집에 적혀 있지 않다. 지금 초상은 여성(할머니)이라 프롬프트도 그 기준. 남성으로 하려면 첫 줄만 바꾸면 된다.
```
Helda, the guild branch master of a small frontier town. A woman in her sixties, a retired one-armed swordswoman.
Short cropped white hair, weathered face with deep laugh lines, a long old sword scar running from her forehead past
the side of her eye down to the cheekbone, sharp but warm grey eyes, a faint amused half-smile.
She wears a dark navy officer-like coat over a white shirt; her LEFT sleeve is empty, folded up and fastened with a
brass pin. Broad, upright shoulders. Feels like a tough veteran who still cares.
```

### moa — 모아 (길드 접수원)
- **컨셉**: 서른 안팎 접수원. 장부와 도장으로 세상을 본다. 리에트와 서로 무표정으로 농담을 주고받는 사이. 단정하고 일 잘하는 사람.
```
Moa, the guild receptionist, around thirty. Neat chestnut-brown hair tied in a low bun with a few loose strands,
round thin gold-rimmed glasses, calm deadpan expression with the hint of a dry joke in her eyes.
White blouse with a small gold leaf brooch, dark green waistcoat, a pen tucked behind her ear.
Tidy, competent, a little stern.
```

### dowin — 도윈 (수습 용병, 16세)
- **컨셉**: 방앗간집 아들, 총잡이 수습. 밀짚색 더벅머리, 몸보다 큰 가죽 조끼, 아버지에게 물려받은 부싯돌 각인 권총. 말 많고 겁도 많지만 도망가지 않는다.
```
Dowin, a 16-year-old apprentice mercenary gunner. Messy straw-blond hair, freckles, bright eager blue eyes,
an open nervous grin. A worn brown leather vest clearly too big for him over a cream linen shirt,
a strap across his chest holding an old flintlock pistol with a small engraved rune plate.
Talkative and a bit scared, but brave.
```

### torben — 토르벤 (방앗간 주인, 도윈의 아버지)
- **컨셉**: 넉넉한 웃음의 방앗간 주인. 아들에게 부싯돌 각인탄 한 발을 쥐여 준 아버지. 도윈과 닮은 얼굴.
```
Torben, the town miller, Dowin's father, in his late forties. Same straw-blond hair as his son but shorter,
a full short golden beard, freckles, a big warm hearty laugh. Flour dust on his shoulders and forearms,
a cream shirt with rolled sleeves, a brown leather apron-vest. Broad, kind, fatherly.
```

### mina — 미나 (여관 「졸린 물레」 주인)
- **컨셉**: 리에트에게 늘 아침을 먹이려 하는 여관 주인. 리에트의 스승이 앉던 자리를 비워 둔다. 따뜻하고 잔소리 많은 사람.
```
Mina, the innkeeper of the "Sleepy Spinning Wheel" inn, around forty. Warm auburn hair in a loose bun,
gentle brown eyes, rosy cheeks, a soft motherly smile. A white blouse with sleeves pushed up, a red bodice,
a small cloth over one shoulder. Caring and a little naggy, always trying to feed you breakfast.
```

### boro — 보로 (광장 노점, 늙은 목수)
- **컨셉**: 숲 나무로 가구를 짜서 파는 늙은 목수. 리에트의 스승을 "스승 양반"이라 부른다. 고블린 때문에 나무가 끊겨 걱정이 많다.
```
Boro, an old carpenter who sells handmade furniture at the town square, around seventy.
Grey-lavender messy hair under a faded red cap, a long braided grey beard, bushy eyebrows, a slightly worried frown.
A green work shirt with a leather strap and a carpenter's pencil, wood shavings on his shoulder.
Gruff but soft-hearted.
```

### guruk — 구룩 (고블린 행상)
- **컨셉**: 등짐에 톱니·나사·말린 버섯을 지고 다니는 고블린 행상. 장사꾼답게 붙임성 있지만, 덧쓰인(지워진) 동족 이야기에는 쓸쓸해진다.
```
Guruk, a goblin travelling peddler. Teal-green skin, long pointed ears, big bright cyan eyes,
a wide friendly salesman grin showing two small fangs. A battered brown felt hat with a brass gear pin,
an orange-brown vest with a shoulder strap. Behind him a huge overstuffed backpack with gears, bolts,
and bundles of dried mushrooms hanging off it. Cheerful merchant with a hidden sadness.
```

### mirel — 미렐 (견습 각인사, 21세)
- **컨셉**: 벨카나 각인원의 견습 각인사. 붉은 갈색 땋은 머리, 잉크 묻은 손, 둥근 안경, 등에 휴대용 각인대(패에 룬을 새기는 틀). 똑똑하고 말이 빠르며 스승을 존경한다. 2장에서 리에트의 동료가 된다.
- **지금 초상의 문제**: 모아를 바탕으로 만들어 모아와 닮았다 → 확실히 다르게.
```
Mirel, a 21-year-old apprentice rune engraver from a city academy. Reddish-brown hair in one long thick braid over
her shoulder tied with a cyan ribbon, large round glasses, bright green curious eyes, ink smudges on her cheek and fingers,
an excited talkative expression. A purple-grey work apron over a white shirt, leather straps of a portable
wooden engraving frame on her back (the frame visible behind her shoulder). Clever, quick, a little scatterbrained.
Make her clearly different from a neat receptionist: younger, more energetic, scholar look.
```

### woodcutter — 나무꾼 (지금 초상 없음)
- **컨셉**: 벌목 자리에서 일하던 토르벤의 친구. **이름이 끝까지 나오지 않는다** — 2장에서 숲에서 구조되지만 자기 이름을 잊었다. 멍하고 텅 빈 눈이 핵심.
```
A middle-aged woodcutter, a friend of the miller. Rugged, sunburnt, short dark-brown hair and stubble,
a checked flannel shirt and suspenders, wood chips on his shoulders. His expression is dazed and empty,
eyes slightly unfocused, as if he has forgotten something important (he has lost his own name).
Faint pale mist clinging to the edges of his hair and shoulders.
```

### shepherd — 양치기 할멈 (지금 초상 없음)
- **컨셉**: 모른힐 숲 문 옆의 양치기 할머니. 양 '솜털이'의 털에 붙은 이끼가 떨어지지 않아 걱정한다. 솜털이는 자꾸 숲 쪽을 본다.
```
An old shepherd grandmother at the edge of town. Small, round, wrinkled smiling face, a pale headscarf,
a thick woollen shawl, holding a crooked wooden shepherd's crook. A fluffy white sheep's head peeks in at
the lower corner, with a few patches of green moss stuck in its wool. Kind, a little worried.
```

### baku — 바쿠 (지금 초상 없음, 대사 한 줄)
- **컨셉**: 구룩의 사촌. 덧쓰인(지워진) 고블린. 빈 고블린 마을 우물가에 몇 달째 서 있었다. 쓰러지며 "……구룩……?" 하고 이름을 부른다. 몸이 하얗게 바래 가는 고블린.
```
Baku, a goblin who has been "overwritten" by a strange white blankness. Same species as Guruk (teal skin, long ears)
but his colours are fading to pale grey-white in patches, as if being erased; moss growing on his shoulders.
Empty, glassy eyes that are just starting to recognise someone, mouth slightly open as if whispering a name.
Ragged tunic. Sad and eerie, not monstrous.
```
