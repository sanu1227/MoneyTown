# 실력겜 · 복작시장 장원전 제작 원화

내장 이미지 생성 도구로 만든 PC 플레이 버전의 그림 16장이다. [프로젝트의 호랑이전 I안](shortlist/tiger-i.png)을 미술 기준으로 삼았다. 수선대 원화는 [선수 선택 화면](play/draft.png)으로 네 친구의 인상과 복장을 맞췄다. 사용자 첨부 파일은 빌드에 넣지 않았다. 배경과 선수는 독립된 이미지다. 원본 크기와 투명도를 유지하고 렌더링할 때 필요한 칸을 읽는다.

[타이틀 화면](../../unity/Assets/Fortune/Art/Poster.png) · [세계와 등장인물](../fortune-world.md)

선수 그림은 왼쪽 위부터 가로 순서로 대기, 달리기, 공격, 피격이다. 중간 상대 둘은 행마다 한 명씩 대기와 공격이 한 쌍이다. 범장원은 대기, 공격, 피격, 모란을 단 회복 자세로 구성했다. 중계 효과는 까랑, 모란, 타격, 팀 체력 순이다.

## [기념 딱지](../../unity/Assets/Fortune/Art/Keepsakes.png)

세로 가로 세 칸씩, 왼쪽 위에서 오른쪽으로 읽는다. 윗줄은 예선·준결승·결승에서 만나는 상대다. 가운데는 아군 오발·호랑이 회복·곱빼기 실수, 아래는 4연쇄·한 끗 차이 우승·도장 발동 기록이다. 해금 조건은 [기념 딱지 규칙](../../unity/Assets/Fortune/Logic/Keepsakes.cs)에서 확인할 수 있다.

<details>
<summary>Keepsakes · 내장 image_gen 요청문</summary>

```text
Use case: stylized game asset, TRANSPARENT sprite atlas, exactly square 1:1. Make nine separate die-cut vinyl sticker illustrations in EXACTLY 3 columns and 3 rows, each centered in its own equal square cell without a visible grid. Each sticker fits well within its cell, about 74 percent of its cell width and height, with a transparent gutter on all four edges of every cell. Centers at 16.667%,50%,83.333% uniformly in both directions. Use all nine locations only. No drop shadows or other objects. Thick continuous off-white die-cut border around EACH sticker. Strong crisp black comic contour and graphic cel shadow inside each white border, high-contrast saturated colors, tiny glints, vibrant modern y2k Korean sports manhwa mixed with Korean folk art motifs. All similar scale. Cohesive collectible game icons. Clear at tiny size. Strictly no writing, Hangul, letters, numbers, faces except the animal heads, copyright or watermark. Nothing peeks outside its cell. No background or backing sheet.
TOP left: shiny traditional Korean brass coin with a square hole and jaunty teal tassel. TOP middle: vivid red Korean pungmul barrel drum with two crossed wooden drumsticks. TOP right: mischievous grinning orange Korean folk tiger head with a small magenta peony on one ear.
MIDDLE left: cracked scarlet heart mended with a beige crossed band-aid. MIDDLE center: vivid pink peony blossom with green leaves and a bright lime green plus symbol. MIDDLE right: fan of two golden raffle tickets each with a stylized red five-point star and scalloped edges.
BOTTOM left: exactly FOUR chunky silver-and-blue interlocking chain links with a gold electric spark. BOTTOM center: bright red high-top sneaker with yellow highlights white laces and a small speed wing. BOTTOM right: elegant traditional Korean handmade red and blue decorative lucky knot with two short red tassels. Transparent background, strong white outer key line, perfectly spaced icons without boxes.
```

</details>

## 경기장 세 곳

[꽃씨름판](../../unity/Assets/Fortune/Art/Festival.png)의 밧줄과 시점을 유지한 채 두 장소를 새로 그렸다. [장터 입구](../../unity/Assets/Fortune/Art/MarketGate.png)는 아침 햇살과 초록 차일, 엽전 간판을 쓴다. [풍물마당](../../unity/Assets/Fortune/Art/DrumCourt.png)은 양쪽 북과 등불, 달빛이 드는 흙바닥으로 구분한다. 바닥 안쪽은 선수와 눈에 띄는 타격 효과를 위해 비워 두었다.

<details>
<summary>MarketGate와 DrumCourt · 공통 구도와 장소별 요청문</summary>

```text
Use case: stylized-concept, high quality edit of a Korean comic 2D PC game battle background, landscape 16:9 edge-to-edge. Use the input empty arena as the exact camera and blocking template. Change this location to the following new district in the same story. Preserve the exact location and contour of the braided ring rope, center of the distant rope at 21% from top, far left and right at edges, lower rope touching bottom frame. Same depth and open play area. Keep 80 percent of the illustration negative space, a very calm even empty lightly textured floor. No gameplay characters, text or typography, emblems, letters, gameplay UI, symbols, logos, signage, markings, patterns, center circles, objects on the ground, creatures, characters inside the ring, panels or borders. Decorate only beyond the rope and in the very corners. Match the supplied hand-inked, joyful Korean folk sports manhwa look, varied black brush contours, clean cel shading, vivid limited palette, high polish, lively detail drawn by a single confident hand.

Redraw the scenery as a fresh spring morning at the entrance of a busy OLD KOREAN STREET MARKET under vivid sky blue. A ring of low market stalls behind the rope with jade green and creamy canvas awnings and little red hanging tassels, neat baskets of persimmons, hanging dried fish, a single oversized round yellow-gold traditional brass coin with square hole above the market arch at back center, tiled Korean rooftops, green mountains, small ink lined cheering market folk in hanbok BEHIND stalls at edges only. A couple of tender green spring tree branches framing the extreme corners. Change rope to vivid teal and yellow twisted cord. The entire playable floor is a luminous pale, warm butter-yellow packed earth with VERY subtle paper texture, lightly brushed scuffs as in reference, flat even light, no strong shadows. Let the huge quiet ground plane dominate. No grandstands or palace left. No writing anywhere.

Transform the background into the nighttime Korean pungmul percussion festival, the deep indigo hour just after sundown. The distant scenery confined to the top fifth and far corners. An exquisite pavilion with dark navy curved Korean tile eaves, golden orange and red Korean paper lanterns strung in graceful arcs casting delicate golden glows, big traditional barrel drums mounted on wooden stands on both extreme sides, small joyful drummers and spectators far behind the rope, fine distant blue mountains and a few tiny distant fireworks in the top strip of violet sky. Loops of satin red, yellow, blue ribbons framing extreme outer corners. The entire playable ground is a smooth luminous LIGHT cool periwinkle-blue moonlit clay surface, just bright enough to set off black-outlined characters we will add later, very subtle even grain, sparse soft lavender scuffs. Soft warm lantern reflections restricted to perimeter of floor. No dark pools, stripes, tiles, engravings, drum in the center, symbols or spotlights. Dark indigo and hot scarlet braided rope. Absolutely clear, wide floor all the way to the top fifth. No writing.
```

</details>

## [타이틀](../../unity/Assets/Fortune/Art/Poster.png)

<details>
<summary>Poster · 불투명 배경 요청문</summary>

```text
Use case: stylized-concept. 16:9 wide, cinematic full bleed Korean indie game title screen background with hand-lettered logo and exceptional full-color dynamic key art. Based on the same 4 original costume designs and orange tiger from this reference, but draw an entirely new exciting low eye-level close action composition, not a gameplay screenshot! Vibrant Korean folktale meets Y2K hyperkinetic street sports manhwa, stunning virtuoso hand-lined anime key art, thick black brush shapes, sunny apricot and bright saturated cyan sky, deep blue pines, plum and yellow speed lines, comic halftone, confetti peony petals, laser crisp highlights, highly professional graphic packaging with diagonal kinetic energy. No borders. No bars/hud/icons/controls/arrows/rings/ground markers. Only five main figures and ONE game title.

LAYOUT IS CRITICAL. Divide the canvas asymmetrically: the left 38 percent is an indigo inky halftone graphic wedge with a few elegant cyan diagonal speedlines; the upper-left quadrant contains an impactful huge bold Hangul game logo EXACTLY "실력겜" in 3 Korean syllables, horizontal word like hand-cut slanted athletic Korean display lettering with a bright butter yellow to tangerine fill and crisp white slash highlights, black inline and bold white keyline, scarlet 3D shadow. Make this word easy to read and absolutely correct, three fully readable separated syllables, taking up the left third, centered at x=21%, y=27%. Do not include any other letters, signage, copy, English words, symbols or tagline. Keep the LOWER LEFT 38 percent from halfway down to the bottom graphically dark and quiet, totally empty of subjects for our future menu.

Stage all action at the RIGHT 62% of the canvas with an edge of bold diagonal white dividing ink. An enormous laughing majestic orange folk tiger with spiral whiskers and a crazy huge peony on its head surges from behind, jaws wide in joy. Four friends running toward camera laughing/panicking on the loose in an open-air ramshackle tournament ring with Korean blue dancheong tile rooftops and blazing sky behind their heads. Very front center-right THE turquoise horned dokkaebi with curly black hair and flying red headband, baggy black hanbok streetwear trousers, glowing gold studded wooden bat in one hand, chunky red sneakers, looking utterly alarmed, dynamic foreshortened sneaker toward us. Flanking him on RIGHT exactly one white rabbit in blue hanbok ringing her shiny brass gong, one short orange persimmon-head mascot in yellow with a green leaf crown and his red floral folding fan, ONE elegant white crane in purple hanbok with long yellow beak, purple sneakers. They must all read clearly as distinct silhouettes. Use stepped depth, overlap with clarity. A burst of flying hot pink peony petals and streaks of sunlight shows the chase. Energetic mischievous slapstick. No additional protagonists or duplicates. No lightning inset, no bars, no UI, no other text. No characters or bright shapes in the lower left third. Premium game box art, perfectly composed.
```

</details>

## [출전 사연 · 수선대](../../unity/Assets/Fortune/Art/ShoeStall.png)

[Windows 실행 화면](play/opening.png)에서 볼 수 있듯이 책상 앞에 네 친구를 함께 그렸다. 깡쇠가 턱을 괴고 있는 사이 장단 혼자 웃으면서 징을 친다. 대사와 말풍선은 Unity가 그린다. 징 소리와 마지막 조건 사이에 0.8초를 둔다.

말풍선에는 [직지소프트의 개구쟁이 굵은 글꼴](https://github.com/google/fonts/tree/main/ofl/gaegu)을 사용한다. 원본 글꼴과 [SIL Open Font License 1.1 고지](../../unity/Assets/Fortune/Art/Gaegu-OFL.txt)를 보관하고 Windows 묶음에도 고지를 포함한다.

<details>
<summary>ShoeStall · 내장 image_gen 요청문</summary>

```text
Use case: illustration-story. A single landscape 16:9, edge to edge comic panel for the opening of an original Korean co-op game. Reference image is ONLY for the identities, colors and costumes of our four heroes. Draw a brand new cinematic group illustration. Absolutely no text, no captions, no borders, no balloons, no characters or fonts anywhere on the props, no cards or UI.
SCENE: a candid moment of deadpan comedy at a neighborhood sneaker repair stall in an old Korean street market. A single continuous horizontal wooden workbench ties the four friends together. Waist-up group, eye level, tightly cropped at their waists by the bench, casually overlapping, different sizes. One uninterrupted scene, not a lineup of separate panels. The tallest head/ear reaches 24% down from the top. Leave the TOP QUARTER unusually empty, mostly warm unprinted cream sky for adding dialogue later.
LEFT: the largest, a young mint-green goblin with unruly short black curls, one little yellow horn, a scarlet tied headband, tiny lower fang, charcoal hanbok with a red collar. Slumped cheek propped on one fist, he stares with exhausted half-lidded eyes at ONE red high-top sneaker resting on the counter in front of him. Its thin white rubber sole is coming unstuck at the toe and drooping like a flap. Simple clear profile, three neat white laces. It is just a shoe.
JUST LEFT OF CENTER: much shorter round little orange persimmon boy in yellow hanbok, a sprig of green leaves atop his round fruit head. Squints seriously down at a single tiny pale yellow ticket, both tiny mitten paws hold it at the edges, the ticket has only a plain red sneaker pictogram.
RIGHT OF CENTER: exuberant white rabbit with two long swept-back ears wears royal blue hanbok. Beaming closed-eye grin with one tooth, has just STRUCK a single small round solid brass hand gong suspended from a short red loop in his left paw. One short wooden mallet with a red padded end in his other paw, just bounced off center. Two crisp black vibrating marks at the gong.
FAR RIGHT: one Korean white crane peering over the rabbit's shoulder with a red cap, black and white S-neck, purple vest, long ochre beak. Glancing down at the rabbit with a perfectly still, narrow-eyed look of utter disbelief. Wings folded. The bird's head is clearly separate from the rabbit ears.
ART: the confident loose linework of a funny 1990s Korean weekly print manhwa. Bold varied real ink nib contours with dry, broken ends, flat screen-printed spot colors. Very distinctive, chunky, economical silhouettes. Large clean areas of matte color. Rough provincial ink drawing with subtle, sparse halftone dots just on shadows, solid blacks and warm cream paper whites. Only a few distant hanok eaves, awnings and a utility pole in very light muted blue ink behind them, like a hand-drawn location sketch. No gradients, no airbrush, no glossy shine, no glow, no digital effects, no starbursts, no rim light, no tears, no sparkles, no ornamental fabric patterns, no distracting details or decoration. Underplay it; the only one whose mouth is open is the happy rabbit. No extra people or animals. Preserve empty space for later lettering above them.
```

</details>

### [이전 세 컷 시안 · 빌드 제외](previous/Prologue.png)

<details>
<summary>Prologue · 불투명 배경 요청문</summary>

```text
Make a completely new, full bleed wide landscape 16:9 silent three-panel prologue comic page for this ORIGINAL Korean party videogame. Match the provided art's saturated Korean folk-painting, irreverent Y2K manhwa, bold black variable brush outlines, graphic cel-shading, a few halftone hatch marks, bright sun-streaks and crisp silhouette separation. Keep the same four hero identities and their exact outfits, weapons and proportions from the two visual references. The first reference is character and world reference ONLY, the second reference shows their model designs close up. No text, numerals, letters, logo, words, writing, speech bubbles, typographic symbols, UI or captions anywhere. All tickets only have graphic shoe pictograms.

This is one continuous landscape comic triptych of THREE equal-width, tall, energetic panels. Each goes all the way from top edge to bottom edge. Two thin BLACK separators with white highlights at one third and two thirds, slightly tilted. Rich vibrant art fills all borders. Place critical faces, props and story beats in the top TWO THIRDS of the image. The lower 28% can have legs, scenery and trailing action as the game will overlay captions later.

LEFT PANEL: Korean outdoor street market shoe repair table. Close up on the extremely distressed SMALL turquoise-green dokkaebi boy wearing his red headband, ONE yellow horn and curly black hair. Tear of disbelief. He holds his one big battered red high-top sneaker in both hands in front of him, its white sole has COMPLETELY peeled away at the front like a gaping laughing mouth. Loose shoelace dangling. Shop shelves, vivid blue Korean tiled roof in back. Focus on the split sneaker and his face.
MIDDLE PANEL: Tight reaction close-up of the tiny persimmon fruit hero, perfectly round orange fruit head with green leaves, yellow Korean hanbok and tiny hands. Eyes popping as he inspects the back of a GOLD LOTTERY TICKET the size of his hand with a small magnifying glass. On the ticket, draw a single simple red sneaker pictogram on a radiant golden starburst, a tiny trophy icon in the corner. No writing. Comedy panic sweat, hot pink speed lines and sunray rays.
RIGHT PANEL: Dynamic white rabbit hero in a cobalt-blue hanbok leaps and HARD STRIKES a small hand-held circular shiny brass gong with a wooden mallet in a huge bursting golden impact, eyes squeezed shut with joy. Immediately behind her the beautiful white crane hero in a purple hanbok, its long yellow beak wide open, is desperately stretching out one wing too late to stop her. Korea's green, red and ultramarine painted festival pavilion in background, gold confetti, blue sky. Keep the beak separate from the rabbit.
No boss or tiger, no humans, no shoes on any heads, no shadow duplicates, no additional characters. Each hero only in its own stated panel. Full color polished retail-game quality.
```

</details>

## [힘을 모으는 자세](../../unity/Assets/Fortune/Art/Windup.png)

위는 깡쇠와 장단, 아래는 홍시와 휘영이다. 왼쪽 위부터 선수 선택 순서로 읽는다.

<details>
<summary>Windup · 내장 image_gen 요청문</summary>

```text
Use case: identity-preserve. This is a companion ANIMATION sprite atlas for our own fighting game. See the FOUR attached character model sheets. Produce a single perfect SQUARE transparent PNG with 4 separate new full-body sprites, one different hero in each quadrant of a 2x2 grid. Reference 1 is ONLY the character in the top LEFT quadrant of the result. Reference 2 is ONLY top RIGHT. Reference 3 is ONLY bottom LEFT. Reference 4 ONLY bottom RIGHT. Preserve each design, species, outfit, prop, face, proportions and costume colors. Same punchy Korean folktale sports manhwa, thick black cel ink, dark interior shadows, vivid flat shapes. All four seen from FRONT-SIDE 3/4 FACING RIGHT looking right at their opponent. Energetic cartoon animation key drawings cut out on true transparent background. Each entirely inside its own cell, with a wide empty continuous transparent gutter down the canvas center both horizontally and vertically. No overlap, no frame lines. Square layout. Centers at (25%,25%), (75%,25%), (25%,75%), (75%,75%). Each character fills ~42% of the total image in each dimension. Entire body head to sneakers of each character fully visible. No lettering, scenery, ground shapes, motion trails, shadows, special effects, stars, motion lines, hit bursts or balls of light. Just the four individual characters, each with exactly TWO legs in distinctive sneakers. Anatomy must be clear for each hero.
For this sheet draw a tense, exaggerated ANTICIPATION pose for every character, a split second BEFORE each strike. Coiled, weight LOW, weapons pulled back, intense focus. Not running, no striking yet.
TOP LEFT: reference 1 mint-faced, one-horned goblin with black curly hair, red headband, black-and-red hanbok, red sneakers. Crouched low, both hands together hauling his one gold studded wooden bat up and BACK over his head towards the LEFT, ready to slam it down to the RIGHT. Face to the right, clenched teeth, wide rooted stance.
TOP RIGHT: reference 2 white long-eared rabbit in blue hanbok, blue sneakers. Plant both feet at a wide stance. Fierce narrowed eyes, one long paw holds a brass gong forward by its red string to screen RIGHT. Other paw holds his single small short mallet drawn BACK raised high toward screen LEFT, ready to strike the gong. Ears trailing back.
BOTTOM LEFT: reference 3 round orange persimmon head, green leafy sprig on head, yellow hanbok, yellow sneakers. Head forward, body twisted RIGHT leaning low, one arm draws his ivory fan with red plum flowers far BACK to the LEFT like winding up for a forehand, other short hand aims right. Both legs planted in a very low stance.
BOTTOM RIGHT: reference 4 slender white red-crowned crane, long gold beak facing right, purple and gold vest, black wing tips, purple sneakers. TWO wings extended folded slightly BACK and up, standing on one bent leg with the other tucked high, charging a powerful front kick. Two avian legs only, no arms.
```

</details>

## [공격 직후 자세](../../unity/Assets/Fortune/Art/Finish.png)

네 선수의 공격을 마친 자세다. 기존 공격 원화와 준비 자세 사이에 이어 붙여 떡메와 발이 멈춘 뒤 몸이 따라가도록 했다.

<details>
<summary>Finish · 내장 image_gen 요청문</summary>

```text
Use case: identity-preserve. This is a companion ANIMATION sprite atlas for our own fighting game. See the FOUR attached character model sheets. Produce a single perfect SQUARE transparent PNG with 4 separate new full-body sprites, one different hero in each quadrant of a 2x2 grid. Reference 1 is ONLY the character in the top LEFT quadrant of the result. Reference 2 is ONLY top RIGHT. Reference 3 is ONLY bottom LEFT. Reference 4 ONLY bottom RIGHT. Preserve each design, species, outfit, prop, face, proportions and costume colors. Same punchy Korean folktale sports manhwa, thick black cel ink, dark interior shadows, vivid flat shapes. All four seen from FRONT-SIDE 3/4 FACING RIGHT looking right at their opponent. Energetic cartoon animation key drawings cut out on true transparent background. Each entirely inside its own cell, with a wide empty continuous transparent gutter down the canvas center both horizontally and vertically. No overlap, no frame lines. Square layout. Centers at (25%,25%), (75%,25%), (25%,75%), (75%,75%). Each character fills ~42% of the total image in each dimension. Entire body head to sneakers of each character fully visible. No lettering, scenery, ground shapes, motion trails, shadows, special effects, stars, motion lines, hit bursts or balls of light. Just the four individual characters, each with exactly TWO legs in distinctive sneakers. Anatomy must be clear for each hero.
All four poses are the FOLLOW THROUGH after a massive attack towards the right. Thrown their whole weight into it, wide lunges, forward momentum and stretched line of action. Each is completing the arc of their big attack and trying to regain their balance. Still facing RIGHT. Eyes on target. No other characters or effects.
TOP LEFT: reference 1 mint-faced one-horned goblin with black curly hair, red headband, black-and-red hanbok, red sneakers. SWUNG DOWN his single gold studded wooden club in a huge two-handed smash. He lunges forward, front leg bent, rear leg stretched out behind him to the LEFT, body pitched forward to the RIGHT, both hands clearly GRIPPING the same handle in front, heavy head of bat touching the ground far forward LOW in the RIGHT corner of his quadrant. Mouth open with exertion, trailing red scarf.
TOP RIGHT: reference 2 white long-eared rabbit in blue hanbok, blue sneakers. Just BASHED the small brass hand gong in front of him. Laughing eyes squeezed shut, teeth gritted, ears blown back, leans BACK towards left with his front leg stretched forward to regain balance, one paw extended presenting the single brass gong dangling on a red string at screen RIGHT. The other paw swung the small mallet far out to his left.
BOTTOM LEFT: reference 3 round orange persimmon head, green leafy sprig, yellow hanbok, yellow sneakers. A huge sweeping fan attack. Leaning far forward toward the RIGHT with one arm fully outstretched, the wide-open ivory fan with plum flower design LOW far to the RIGHT of his side, knees bent. Other hand thrown back to balance. Focused puckered face.
BOTTOM RIGHT: reference 4 slender white red-crowned crane, long gold beak facing right, purple and gold vest, black wing tips, purple sneakers. Just landed after completing a kick, very low crouch with one purple shoe extended RIGHT, one bird leg bent, gold beak and long neck stretched out forward, two wings swept up and back behind for balance. Exactly two legs and two wings.
```

</details>

## [엽전통과 둥둥장군의 피격](../../unity/Assets/Fortune/Art/RivalHit.png)

위는 엽전통, 아래는 둥둥장군이다. 왼쪽은 얻어맞은 직후, 오른쪽은 뒤로 튕기는 순간이다.

<details>
<summary>RivalHit · 내장 image_gen 요청문</summary>

```text
Use case: identity-preserve. Build a companion 2 by 2 square sprite atlas for our own Korean market fighting game. Re-draw the EXACT two original characters in the attached 2 by 2 PNG on a TRUE TRANSPARENT background. Same silhouettes, proportions, sneakers, colors, contours and intricate linework as the source. New ANIMATION KEY POSES for getting HIT during combat. No additional characters, scenery, text, stars, sparks, speed lines, ground contact shadows or action effects; those are added by our engine. Only full intact character sprites on transparent pixels.
Exact constraints: square PNG 1:1. Four independent complete figures in quadrants centered at (25%,25%), (75%,25%), (25%,75%), (75%,75%). Each sprite takes about 42% of the canvas on each axis. Each ENTIRE body fits in its cell with a continuous empty transparent gutter at the 50% axes. No clipping. Black cel outlines, 1990s Korean sports manhwa action freeze frames, bold cartoon exaggeration but solid volume. All face three-quarters LEFT, being hit from the left. Each one has just TWO legs, each with ONE sneaker. No one is hurt for real. Comical.
TOP LEFT: mint-green round ceramic piggy bank spirit with red rope, small gold nose ring, round coin pendant and red sneakers. Startled and knocked backward, head flicked up sharply, one cheek bunched up, eyes squeezed shut, one heel kicked up. No arms.
TOP RIGHT: the identical pig. A huge comic reaction pose: fallen onto its rounded rump, eyes spinning, mouth wide open in disbelief. Both shoes pointing up in the air towards screen left, rope and coin still attached. No arms. No extra coins.
BOTTOM LEFT: the same red anthropomorphic barrel drum in blue sneakers, gold tassel, blue eyebrows and two short arms clutching its pair of padded sticks. Mid recoil flinch, eyes tightly shut, teeth clenched and both mallets turning inwards towards the face, lifted slightly off the ground.
BOTTOM RIGHT: same exact drum spirit, landing on its butt from a heavy blow. Dazed goofy startled expression on its front drumhead, both arms flung up and back while still holding one mallet in each hand. Both blue shoes thrust forward. Keep clear transparent space around all four sprites.
```

</details>

## [씨름판](../../unity/Assets/Fortune/Art/Festival.png)

<details>
<summary>Festival · 불투명 배경 요청문</summary>

```text
Use case: game-background. Create the clean playable arena background layer for our original Korean co-op video game. Use our attached battle concept as the art director's exact style and camera reference. SINGLE 16:9 extra-wide finished landscape game environment painting, full bleed. NO HUD. NO main characters, no tiger, no heroes or items on the play field. EMPTY sand. No text, letters, symbols, score, portraits, panels, cutins, bars, floating flowers, arrows, rings, confetti, marks or effects. This is a fresh hand-inked arena background asset for our game with characters painted separately.

A high, very wide 3/4 looking-down view of a crowded Korean traditional ssireum arena at the climax of a summer festival, a huge OPEN warm pale golden peach sand wrestling ring. Its oval boundary of chunky braided red-blue rope tied at posts stays VERY close to the edges of the frame. People and buildings confined to the upper 22 percent, edge framing at sides and bottom 6 percent only. Fill the center and most foreground with absolutely CLEAR continuous pale warm flat sand up to y=93%. The sand is calm and spacious, minimal directional ink scuffs and subtle paper texture. The field must accommodate many moving character sprites. Clear flat value grouping, no big cast shadows on the playable floor. Keep a flat strip of sand underneath the back edge. Vivid red and blue dancheong tile-roofed spectator galleries with tiny cheerful faces and pennants framing top left and top right. Mountain ridges, rich cyan sky and dynamic white clouds, a traditional central tiled entrance gate far in the distance, a few traditional dark-green pines in the corners and red and blue fabric streamers, red-pink peonies and low rocks cropped just at extreme bottom corners. Punchy Y2K street comic anime, folkloric Korean tournament festival, precise black nib outlines, cel shadow shapes, indigo accents and restrained printed halftone, like the reference. Intentionally pull contrast and color on crowd and stands slightly below the reference to let the characters we add later pop. Absolutely nothing else on the sand. Full bleed 16:9.
```

</details>

## [깡쇠](../../unity/Assets/Fortune/Art/Club.png)

<details>
<summary>Club · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Single square transparent RGBA gameplay sprite atlas, 2 columns × 2 rows of FOUR poses of EXACTLY THE SAME original character from our attached art-direction reference. Only this character: the little one-horn turquoise-blue-green Korean dokkaebi goblin at the lower left. Single small gold horn centered above red bandana, wild curly black hair, thick eyebrows, small white fangs, a red headband with two long tails, short red-black Korean embroidered hanbok over a white tee, black baggy trousers with cream cloud print, chunky white/red basketball sneakers. He always wields ONE short ochre wooden Korean goblin club with gold studs. Do not draw the environment, spectators, other characters, shadows, comic borders, trails, halos, letters, text, icons, name tags, floor, backdrop, circles or UI. True transparent negative space. Meticulous cel animation ink artwork, Korean folklore fused with extreme Y2K street sports graphic manga. Strong chunky BLACK variable-width ink contours, vibrant flat local color, confident black cel shadow shapes, sharp highlights and bold clear silhouettes. Each pose shows a COMPLETE FULL BODY in three-quarter profile facing RIGHT. Precise art-ready export. Keep the distinctive face, costume, sneakers and main prop identical across the four drawings. Anatomically coherent hands, feet and prop.

Imagine the canvas divided into FOUR EQUAL QUADRANTS. ONE full complete figure centered entirely within EACH quadrant: centers 25%,25% ; 75%,25% ; 25%,75% ; 75%,75%. Fill each cell with the same character scale, and 8 percent breathing space from every edge of its cell. Wide clear transparent cross-shaped gutter at both horizontal and vertical center lines of sheet. Full limbs and prop from head to shoes completely visible. No intersections or touching between figures. No grid lines. No separate small accessories. No shadows on floor, no frame.

Top left: confident READY athletic stance, relaxed mischievous smile, feet planted wide.
Top right: RUNNING to the right in mid-stride, leaning forward dynamically, prop trailing behind.
Bottom left: ATTACK action, launches his one golden-studded wooden club diagonally up to the RIGHT with both hands firmly gripping the handle, legs braced. A fierce expressive shout. No added visual effects or magic.
Bottom right: RECOIL. Accidentally hit, arms and prop flung upward, both feet up as if stumbling, jaw and eyes comic shock. Retain a compact composition with the whole body visible, no symbols.
Output as one transparent square 2x2 atlas. Each design must remain clear even when scaled down to 150px.
```

</details>

## [장단](../../unity/Assets/Fortune/Art/Gong.png)

<details>
<summary>Gong · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Single square transparent RGBA gameplay sprite atlas, 2 columns × 2 rows of FOUR poses of EXACTLY THE SAME original character from our attached art-direction reference. Only this character: the anthropomorphic WHITE long-eared rabbit at the middle left. Two long white ears swept back with coral pink inner ear, black friendly eyes, cream rabbit muzzle, cobalt BLUE baggy hanbok, white collar, white cord knot, white cloud embroidery over dark navy athletic leggings, blue and white chunky basketball sneakers. Carries one small golden round Korean hand gong suspended by its red string in the left paw, a single short drum mallet with a round end in the right paw. Do not draw the environment, spectators, other characters, shadows, comic borders, trails, halos, letters, text, icons, name tags, floor, backdrop, circles or UI. True transparent negative space. Meticulous cel animation ink artwork, Korean folklore fused with extreme Y2K street sports graphic manga. Strong chunky BLACK variable-width ink contours, vibrant flat local color, confident black cel shadow shapes, sharp highlights and bold clear silhouettes. Each pose shows a COMPLETE FULL BODY in three-quarter profile facing RIGHT. Precise art-ready export. Keep the distinctive face, costume, sneakers and main prop identical across the four drawings. Anatomically coherent hands, feet and prop.

Imagine the canvas divided into FOUR EQUAL QUADRANTS. ONE full complete figure centered entirely within EACH quadrant: centers 25%,25% ; 75%,25% ; 25%,75% ; 75%,75%. Fill each cell with the same character scale, and 8 percent breathing space from every edge of its cell. Wide clear transparent cross-shaped gutter at both horizontal and vertical center lines of sheet. Full limbs and prop from head to shoes completely visible. No intersections or touching between figures. No grid lines. No separate small accessories. No shadows on floor, no frame.

Top left: confident READY athletic stance, relaxed mischievous smile, feet planted wide.
Top right: RUNNING to the right in mid-stride, leaning forward dynamically, prop trailing behind.
Bottom left: ATTACK action, twisting in mid air to strike the shiny gong with the drumstick, ears streaming back. A fierce expressive shout. No added visual effects or magic.
Bottom right: RECOIL. Accidentally hit, arms and prop flung upward, both feet up as if stumbling, jaw and eyes comic shock. Retain a compact composition with the whole body visible, no symbols.
Output as one transparent square 2x2 atlas. Each design must remain clear even when scaled down to 150px.
```

</details>

## [홍시](../../unity/Assets/Fortune/Art/Fan.png)

<details>
<summary>Fan · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Single square transparent RGBA gameplay sprite atlas, 2 columns × 2 rows of FOUR poses of EXACTLY THE SAME original character from our attached art-direction reference. Only this character: the little round orange persimmon-headed dancer at center bottom. Short round fruit childlike mascot with tiny dark eyes, glowing cheek blush, a dark brown fruit stalk and green leafy calyx hair growing directly on top, golden yellow silk hanbok, white trim, baggy white breeches with black trim, chunky yellow white sneakers. One elegant open ivory folding fan with small red plum blossom design in one hand. Adorable, expressive, round orange head much larger than body, no human hair. Do not draw the environment, spectators, other characters, shadows, comic borders, trails, halos, letters, text, icons, name tags, floor, backdrop, circles or UI. True transparent negative space. Meticulous cel animation ink artwork, Korean folklore fused with extreme Y2K street sports graphic manga. Strong chunky BLACK variable-width ink contours, vibrant flat local color, confident black cel shadow shapes, sharp highlights and bold clear silhouettes. Each pose shows a COMPLETE FULL BODY in three-quarter profile facing RIGHT. Precise art-ready export. Keep the distinctive face, costume, sneakers and main prop identical across the four drawings. Anatomically coherent hands, feet and prop.

Imagine the canvas divided into FOUR EQUAL QUADRANTS. ONE full complete figure centered entirely within EACH quadrant: centers 25%,25% ; 75%,25% ; 25%,75% ; 75%,75%. Fill each cell with the same character scale, and 8 percent breathing space from every edge of its cell. Wide clear transparent cross-shaped gutter at both horizontal and vertical center lines of sheet. Full limbs and prop from head to shoes completely visible. No intersections or touching between figures. No grid lines. No separate small accessories. No shadows on floor, no frame.

Top left: confident READY athletic stance, relaxed mischievous smile, feet planted wide.
Top right: RUNNING to the right in mid-stride, leaning forward dynamically, prop trailing behind.
Bottom left: ATTACK action, fan dancer spins in a ballet kick to the right and thrusts forward with the open fan. A fierce expressive shout. No added visual effects or magic.
Bottom right: RECOIL. Accidentally hit, arms and prop flung upward, both feet up as if stumbling, jaw and eyes comic shock. Retain a compact composition with the whole body visible, no symbols.
Output as one transparent square 2x2 atlas. Each design must remain clear even when scaled down to 150px.
```

</details>

## [휘영](../../unity/Assets/Fortune/Art/Wing.png)

<details>
<summary>Wing · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Single square transparent RGBA gameplay sprite atlas, 2 columns × 2 rows of FOUR poses of EXACTLY THE SAME original character from our attached art-direction reference. Only this character: the anthropomorphic elegant long-necked WHITE Korean red-crowned crane from the far right. Single slender S shaped white and black neck, red crown, long golden beak, two feathered white wings with sweeping black flight tips as arms, purple traditional hanbok vest with gold belt detail, thin long gold bird legs in chunky purple white and gold sneakers. Hands are the tips of wings, no other arms. Keep black-and-white feathers and dark eyes. Do not draw the environment, spectators, other characters, shadows, comic borders, trails, halos, letters, text, icons, name tags, floor, backdrop, circles or UI. True transparent negative space. Meticulous cel animation ink artwork, Korean folklore fused with extreme Y2K street sports graphic manga. Strong chunky BLACK variable-width ink contours, vibrant flat local color, confident black cel shadow shapes, sharp highlights and bold clear silhouettes. Each pose shows a COMPLETE FULL BODY in three-quarter profile facing RIGHT. Precise art-ready export. Keep the distinctive face, costume, sneakers and main prop identical across the four drawings. Anatomically coherent hands, feet and prop.

Imagine the canvas divided into FOUR EQUAL QUADRANTS. ONE full complete figure centered entirely within EACH quadrant: centers 25%,25% ; 75%,25% ; 25%,75% ; 75%,75%. Fill each cell with the same character scale, and 8 percent breathing space from every edge of its cell. Wide clear transparent cross-shaped gutter at both horizontal and vertical center lines of sheet. Full limbs and prop from head to shoes completely visible. No intersections or touching between figures. No grid lines. No separate small accessories. No shadows on floor, no frame.

Top left: confident READY athletic stance, relaxed mischievous smile, feet planted wide.
Top right: RUNNING to the right in mid-stride, leaning forward dynamically, prop trailing behind.
Bottom left: ATTACK action, a dramatic flying martial-arts kick toward the right with one purple sneaker held high, white and black wings spread, sharp focused beak. A fierce expressive shout. No added visual effects or magic.
Bottom right: RECOIL. Accidentally hit, arms and prop flung upward, both feet up as if stumbling, jaw and eyes comic shock. Retain a compact composition with the whole body visible, no symbols.
Output as one transparent square 2x2 atlas. Each design must remain clear even when scaled down to 150px.
```

</details>

## [엽전통과 둥둥장군](../../unity/Assets/Fortune/Art/Rivals.png)

<details>
<summary>Rivals · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Make a pristine square TRANSPARENT RGBA game sprite sheet with a strictly spaced grid of FOUR FULL-BODY transparent cutout drawings in 2 columns by 2 rows. This is the opposing pair of market spirit mini-bosses for our original Korean game. Use the reference's bold hand-inked outline, exuberant expressive Korean folklore sports manga style, hard graphic cel-shadows, and vibrant saturated colors. Draw completely NEW characters. Do not copy the heroes or tiger. All face us with a slight turn to the LEFT. Korean dancheong cloud and lotus motifs, black dynamic ink and Y2K street sneaker attitude.

TOP ROW contains two poses of the same FIRST mini-boss: a massive glossy rounded Korean jade-green ceramic PIGGY BANK SPIRIT, with a friendly double chin, boastful smile, pig ears, golden snout ring, one traditional round gold yeopjeon coin with a SQUARE hole tied to its neck on an enormous RED knotted cord with a red tassel, a coin slot in the spine, short stout legs wearing crimson and gold sneakers. TOP LEFT, proud stocky braced sparring pose, arrogant eyebrows and smile. TOP RIGHT, same pig lunging airborne, charging snout first to the left, teeth clenched in a hilariously serious snarl, ears and tassel flying back.

BOTTOM ROW contains two poses of the same SECOND mini-boss: a sentient huge traditional upright RED korean festival BARREL DRUM monster with a round pale ivory leather drumhead as the face facing the viewer. Joyful fierce demon mask features actually painted on the drum skin, angry electric blue flame eyebrows rising, navy rope trim, brass studs, two arms wielding matching chunky wooden drum mallets, two small legs with navy sneakers. BOTTOM LEFT waiting with two sticks up in a salute, cheeky toothy grin. BOTTOM RIGHT airborne and furious, bashing both drumsticks down, wild expression. Drums have NO pig features.

Imagine fixed equal quadrants centered around (25%,25%), (75%,25%), (25%,75%), (75%,75%). Each quadrant contains exactly one full character, sized to 83 percent of cell. Leave a clear TRANSPARENT vertical and horizontal cross of negative space around the midpoint of sheet, margins on outside too. Keep poses compact. All limbs, mallets and shoes fully contained, no overlapping cutouts, no loose items. No lettering, text, labels, grids, panels, shadows, signs, symbols, floating effects, ground, backdrop, auras, HUD or backgrounds; use transparent negative space. Exactly FOUR figures. Production quality, gorgeous cel-animated Korean action comedy.
```

</details>

## [범장원](../../unity/Assets/Fortune/Art/Tiger.png)

<details>
<summary>Tiger · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Make a SQUARE RGBA TRANSPARENT 2x2 sprite atlas of only the massive tiger boss from the supplied original Korean game concept image. FOUR separated complete drawings of the EXACT SAME tiger in four distinct poses. Preserve majestic bright orange and black stripes, curling white Korean minhwa eyebrows and white swirl cheek whiskers, warm white chubby fat belly, giant padded paws, silly eyes, fangs, pompom ears, thick short arched tail. No other figures or environment. Bright Korean Y2K sports manhwa style, bold BLACK varying ink outlines, vivid cel shadows and sharp highlights consistent with the attached tiger. Friendly overconfident trickster with the physical presence of a huge wrestling champion. Anatomically coherent powerful quadruped. All poses face three-quarters left toward viewer, body coiled compact.

TOP LEFT: crouching set to pounce, both paws side by side, self-satisfied smirk, curling tail. No flower.
TOP RIGHT: attacking, leaning forward with a giant forepaw swinging out at us, open fanged roaring mouth, furious and focused. No flower.
BOTTOM LEFT: wincing with closed eyes and ears folded back, flinching in comic shock, one paw on tender cheek, toppling onto rear. No flower.
BOTTOM RIGHT: replicate the reference's very distinctive wide-eyed laughing pose, leaning back, one enormous paw with pink pads cheerfully raised. Healed accidentally, ONE sumptuous hot pink peony already sitting like a big crown on its head. No other flowers, green crosses or flying effects.

Arrange drawings in 4 STRICTLY ISOLATED and equally sized quadrants. Image centered inside each cell at 25% or 75% across, 25% or 75% down. Scale them to occupy 82% of each quadrant. Generous whitespace between and around sprites, no crossing the horizontal or vertical center of the sheet, no clipping any part. Transparent empty gaps. NO floor, labels, text, frames, shadows, borders, other characters, speed streaks, crosses, backgrounds or watermarks. Absolutely no green signs. Each isolated figure completely visible.
```

</details>

## [까랑과 효과](../../unity/Assets/Fortune/Art/Broadcast.png)

<details>
<summary>Broadcast · 투명 배경 요청문</summary>

```text
Use case: stylized-concept. Provide a square, TRUE TRANSPARENT RGBA atlas of FOUR distinct isolated graphic assets for the combat layer of the Korean party video game shown in our sample. Match the reference's Korean sports manhwa / Y2K high energy, hand-inked with clean BLACK keylines, rich saturated flats, sharp rim highlights, punchy readable graphic shapes. 2 × 2 SQUARE regular grid of individual full icons with broad transparent gutters. EXACTLY one object inside each quadrant. Each ICON occupies 83 percent of its cell and must not extend beyond its quadrant. No grid lines. No text, no glyphs, no numbers, no names, no shadow grounded to a floor. No overall background or game screenshot. Do not draw any item more than once.

TOP LEFT: A die-cut angular lightning-edged comic commentator reaction panel as in the upper right of our attached image. The SAME bobbing black-and-white magpie announcer with big chartreuse headphones, eyes bugging out in surprise, squawking gold beak wide open facing LEFT, a single sweat drop, vivid violet and white starburst backing contained INSIDE the heavy black and white graphic angular torn lightning-shaped jagged polygon border; entire badge kept separate like a cutout.
TOP RIGHT: one lush frontal Korean fuchsia PINK peony blossom from the reference, gold center, glossy illustrated petals and a few dark green leaves behind it; isolated compact single flower. No stem.
BOTTOM LEFT: a compact bright comic book impact flash to overlay where a punch lands, explosive angular star-like inked burst with a bright white center, yellow middle, red-orange trim and radiating spikes. No characters within. No letters.
BOTTOM RIGHT: one stunning glossy red puffy game heart with a white highlight, black outline and gold edging, a tiny traditional Korean knotted red lucky cord under its tip with a small tassel; needs to read as shared health icon, strong silhouette. Keep all four assets separate like die-cut stickers on a transparent sheet. Absolutely NO extra objects.
```

</details>
