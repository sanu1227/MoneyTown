# 파도랜드 원화 작업 기록

2026-12-19 KST · 실력겜 · 마지막 한 장

내장 이미지 생성 도구로 이 게임의 [종전 원화](../../unity/Assets/Fortune/Art)를 편집했다. 네 친구의 표정과 비율, 먹선, 팀 색과 자세를 기준으로 복장과 소품, 배경을 교체했다. 사용자가 올린 참고 캡처는 게임 파일로 쓰지 않았다. 선택한 PNG를 [AfterHours](../../unity/Assets/Fortune/AfterHours)에 원본 그대로 복사하고, [전투 동작별 경계](../../unity/Assets/Fortune/Play/PoseFrame.cs)를 Unity 좌표로 읽는다.

편집에 사용한 원문을 아래에 남긴다. 영문 문구의 번호는 각 단락의 입력 이미지 순서다. 제목과 상대는 중간 시안에서 한 차례 더 고쳤다. 중간 시안은 플레이어 빌드에 포함하지 않는다. 같은 문장으로 다시 생성해도 결과는 달라질 수 있다.

## 제목

[Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png) · 불투명 배경

1. [Poster.png](../../unity/Assets/Fortune/Art/Poster.png)

**첫 시안**

```text
Use case: identity-preserve. Deliver the actual full-bleed 16:9 title background art for the original Korean multiplayer game. Image 1 is the exact layout, title, character and art-style reference, and edit target. Preserve the clean dark indigo halftone comic wedge on the entire LEFT side including the diagonal edge. Keep the original yellow-orange Korean title “실력겜” correctly spelled in its same chunky italic type and at its exact position, within the top left 42% of the canvas. The lower left must stay empty, dark with good negative space for UI which we add later. No other letters, numbers, logos or subtitles anywhere.
On the RIGHT replace the period festival chase with these same FOUR friends running away with one torn gold ticket in a closed neon amusement park. Keep composition and dramatic perspective. Up behind them a giant orange stuffed prize tiger leaps from a claw machine laughing; a single chrome three-pronged claw is dangling from above on a cable. A luminous ferris wheel silhouette, one looping rollercoaster and a dark cobalt starry night sky, no additional crowd or decorative clutter. Bright smears of hot pink and aquamarine fairground lights reflecting on the dark blue floor, very few flying carnival ticket stubs and popcorn kernels as motion accents. The red hero runs towards the camera, mouth wide in panic, reaching forward for a single gold ticket with a star, the BLUE rabbit laughs, the persimmon stumbles and the purple crane squawks. No extra characters. Ensure five distinct silhouettes plus the claw, convincing hands, feet, wings, complete expressive faces and no tangles.
Keep these original game designs and unmistakable faces. Red = curly black hair, small single golden horn, turquoise face, red headband with two tails, black and red varsity jacket with ivory striped cuffs over black shirt, charcoal joggers, red high tops, red rubber carnival test-your-strength mallet with a single yellow star on the round side and a short navy handle. Blue = white long-eared rabbit, cobalt blue hooded track jacket with ivory stripe down each sleeve, dark blue shorts, white-blue high tops, a small round electric blue toy tambourine with a yellow star and silver jingles, one small yellow drumstick. Yellow = little orange persimmon with its original sprig of green leaves, yellow short-sleeved bowling shirt over white tee, navy shorts, yellow sneakers, holding a red and cream striped popcorn carton spilling a few kernels. Purple = the elegant red-crowned black-necked white crane wearing a purple zip-up varsity jacket with white sleeve stripes and purple athletic sneakers, expressive spread wings. Tiger = original cheeky orange striped tiger with huge padded paws, now a slightly overstuffed GRAND PRIZE plush tiger, visible stitch on its flank and one paper arcade ticket hang tag on its ear stamped with a star, no flowers.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

**첫 시안 한 장에 적용한 수정**

```text
Use case: precise-object-edit. Image 1 is the FULL reference AND edit target. Keep the entire existing excellent widescreen artwork composition, 16:9 dimensions, comic color, lighting, outlines, faces, all four hero identities, all costumes, single big prize tiger, arcade background, empty space on left and especially the exact Korean “실력겜” title completely unchanged. Make these tiny clean-up edits and absolutely nothing else.
1. Purple crane at lower left must have exactly TWO orange legs with TWO purple-and-white sneakers. Preserve the existing stretched foreground leg. Draw the missing second leg visibly bending back to the right in the gap immediately behind the first running leg, its smaller sneaker kicked back above the orange fruit's head, on a clear silhouette in the blue negative space. Do not touch any of the other characters.
2. On the large front character with red jacket replace the ivory cloud print on the pants with a simple ivory double athletic stripe along the outer side of plain dark charcoal joggers. Make both sneakers read as complete running shoes.
3. The orange plush tiger's near forepaw just above the headband has an awkward half-view of pads. Make it a normal curled fluffy paw with three rounded orange and cream toes and no pink showing on that lowered paw. Keep the raised paw with the nice pink pads. Clean black brush ink lines and original colors preserved.
```

## 뽑기 광장

[GrandPrize.png](../../unity/Assets/Fortune/AfterHours/GrandPrize.png) · 불투명 배경

1. [Festival.png](../../unity/Assets/Fortune/Art/Festival.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: environment concept. Edit image 1 which is the existing game playfield. New modern amusement park environment, after the gates have closed. WIDE 16:9 full bleed landscape artwork for an actual 2D arcade comic side-view fighting game with a high view of a floor. The first image is the precise template for the shape of the field, the depth and placement of its gigantic floor, and the art style. Reference 2 is the game's poster for color and identity only. Do NOT include its characters or type.
Match image 1 perspective exactly. Horizon very near top of the frame. Empty floor starts at 21% down the image in the centre. Very top fifth of image for background scenery. The playable floor must be EMPTY, extending completely from edge to edge beginning at 35% down the image, extending under bottom border in the middle. Low shallow curved safety rail follows the outline of the old ring exactly. Very thin perimeter at extreme edges and bottom corners, like the reference. A huge expanse of reading space on the floor, a single broad midtone, just touches of irregular inky scuffing, printed speckle and a little edge lighting. Floor MUST be extremely quiet. NO bold lines, no decals, no shadows or symbols on the actual playable area. The visual interest is in the framing. Clear and readable graphic shapes in scenery, tactile hand-inked comic, a few high-contrast arcade bulbs on strong black contours. No players, no characters, people, onlookers, animals or crowd, no human faces, no hazards, no interface or border, no lettering, no numbers, no signs with writing, absolutely no logo or watermark. Remove every bit of the old market, trees, banners, ropes, floral decoration or buildings.
The GRAND FINALS at the prize pier of a seaside amusement park in the deep of NIGHT. At the top centre frame one impossibly wide hot-pink and cyan claw-machine crane game as an oversized glass-walled spectacle, a SINGLE open silver three fingered claw suspended above a layer of multicolored prize capsules, opening where the prize escaped. The prize tiger is ABSENT. Intentionally modest in height, just in the top fifth of frame. Thin line of deep blue ocean peeking through at the back. Brightly lit ferris wheel on the right, roller coaster loop silhouetted on the left in the distance. Small graphic golden and pink fireworks above the bay. Silver rails edged with bright pink lights and bright cyan star bulbs with little gold stars, follow the field edge from image 1. A handful of orange and blue bouncy plastic balls tucked in bottom two corners, outside the barrier, nothing loose on floor. Same place as in reference 2, but painting an empty arena. Broad matte SATURATED CORNFLOWER PERIWINKLE BLUE playing floor with just a few faint hand-brushed horizontal scuffs and cool highlights. Light streaks reflected on the ground only along the very outside edges near the wall. NO BLACK FLOOR. It must be one SOLID midlight value throughout the entire central area, so players in black and dark shadows will read well. Make the edges alive with graphic hot pink and bright cobalt, gorgeous midnight blue sky. Clean curved forms, glitter at the top edges only.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 깡쇠

[Mallet.png](../../unity/Assets/Fortune/AfterHours/Mallet.png) · 투명 배경

1. [Club.png](../../unity/Assets/Fortune/Art/Club.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: identity-preserve.
Asset type: transparent RGBA game sprite sheet. This is an edit of image 1, an atlas with FOUR separate, complete full-body poses of one original character. Image 2 is ONLY a reference for the updated face, props and costume. Output SQUARE, keep EXACT 2-by-2 equally sized invisible cells, same framing and original posing. All pixels must belong to the characters. Transparent area everywhere else. Center each figure wholly inside its quadrant, with at least a small visible gutter both on the middle horizontal and vertical axes and all four outer edges. Baselines close to but above 47% and 97% of canvas height. Character looks RIGHT, as in image 1. No panel lines, no type, no cards, no floor, no shadows beneath feet, no speed effects and no additional objects. Do not crop any feet or accessories. Consistent height, complete anatomy and TWO feet per character. Strong black external contours and high-contrast solid colors that separate well on a dark blue floor. NO sticker border or ground glow.
The same red hero as image 2. Keep the mint turquoise face, little fangs, mop of dark curled hair, single golden horn, hoop earring and red headband with two flowing tails from image 1. Change only its clothing and equipment. Red varsity jacket with cream striped cuffs and small yellow star on front, black tee, dark track pants with white side stripes, red high tops. No patterns on the pants other than a side stripe. Replace the spiked club with one chunky sporty red cylinder carnival strength-test toy mallet, flat round red end cap with a yellow star and a short navy handle. Show the flat yellow-star side clearly at each angle. Top left confident standing crouch, top right running stride with mallet trailing backwards, bottom left powerful two-handed forward swing, bottom right knocked off balance, eyes bulging both legs in the air. Keep the visible faces in all four.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 장단

[Tambourine.png](../../unity/Assets/Fortune/AfterHours/Tambourine.png) · 투명 배경

1. [Gong.png](../../unity/Assets/Fortune/Art/Gong.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: identity-preserve.
Asset type: transparent RGBA game sprite sheet. This is an edit of image 1, an atlas with FOUR separate, complete full-body poses of one original character. Image 2 is ONLY a reference for the updated face, props and costume. Output SQUARE, keep EXACT 2-by-2 equally sized invisible cells, same framing and original posing. All pixels must belong to the characters. Transparent area everywhere else. Center each figure wholly inside its quadrant, with at least a small visible gutter both on the middle horizontal and vertical axes and all four outer edges. Baselines close to but above 47% and 97% of canvas height. Character looks RIGHT, as in image 1. No panel lines, no type, no cards, no floor, no shadows beneath feet, no speed effects and no additional objects. Do not crop any feet or accessories. Consistent height, complete anatomy and TWO feet per character. Strong black external contours and high-contrast solid colors that separate well on a dark blue floor. NO sticker border or ground glow.
Four views of exactly the same white long-eared rabbit from image 2, wearing a zipped cobalt blue hooded track jacket with white piping and stripes, navy athletic shorts, white socks with blue stripes and chunky blue and ivory basketball high tops. Replace all ceremonial robes and gold ornament with only this simple modern sporty outfit. Replace the old instrument with one ROUND small bright blue toy tambourine with a solid yellow five-pointed star on its face, silver jingle pairs around its rim, and one small yellow drumstick in the other hand. Keep the same four poses, expressions, visible faces, full long pink ears, TWO legs with two complete sneakers and the same detailed hand ink as image 1.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 홍시

[Popcorn.png](../../unity/Assets/Fortune/AfterHours/Popcorn.png) · 투명 배경

1. [Fan.png](../../unity/Assets/Fortune/Art/Fan.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: identity-preserve.
Asset type: transparent RGBA game sprite sheet. This is an edit of image 1, an atlas with FOUR separate, complete full-body poses of one original character. Image 2 is ONLY a reference for the updated face, props and costume. Output SQUARE, keep EXACT 2-by-2 equally sized invisible cells, same framing and original posing. All pixels must belong to the characters. Transparent area everywhere else. Center each figure wholly inside its quadrant, with at least a small visible gutter both on the middle horizontal and vertical axes and all four outer edges. Baselines close to but above 47% and 97% of canvas height. Character looks RIGHT, as in image 1. No panel lines, no type, no cards, no floor, no shadows beneath feet, no speed effects and no additional objects. Do not crop any feet or accessories. Consistent height, complete anatomy and TWO feet per character. Strong black external contours and high-contrast solid colors that separate well on a dark blue floor. NO sticker border or ground glow.
Four views of the same tiny cartoon orange persimmon mascot from image 2. Preserve the big round orange head, two green leaves and stubby brown stalk, red cheeks and funny expressions. Replace all the ceremonial clothes with a short-sleeve open bright yellow bowling shirt over a plain white t-shirt, navy sports shorts and yellow basketball sneakers, consistently in all four. Completely replace the folding fan with one small red and cream striped popcorn carton with buttery kernels on top, exactly in the hand where the fan used to be. Keep each pose, expression and scale. Do not show any additional floating kernels.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 휘영

[Wing.png](../../unity/Assets/Fortune/AfterHours/Wing.png) · 투명 배경

1. [Wing.png](../../unity/Assets/Fortune/Art/Wing.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: identity-preserve.
Asset type: transparent RGBA game sprite sheet. This is an edit of image 1, an atlas with FOUR separate, complete full-body poses of one original character. Image 2 is ONLY a reference for the updated face, props and costume. Output SQUARE, keep EXACT 2-by-2 equally sized invisible cells, same framing and original posing. All pixels must belong to the characters. Transparent area everywhere else. Center each figure wholly inside its quadrant, with at least a small visible gutter both on the middle horizontal and vertical axes and all four outer edges. Baselines close to but above 47% and 97% of canvas height. In the top-left pose the crane looks to the LEFT. In every other pose its beak points RIGHT. Match the direction of each pose in image 1. No panel lines, no type, no cards, no floor, no shadows beneath feet, no speed effects and no additional objects. Do not crop any feet or accessories. Consistent height, complete anatomy and TWO feet per character. Strong black external contours and high-contrast solid colors that separate well on a dark blue floor. NO sticker border or ground glow.
Four views of the same athletic red-crowned crane from image 2. Preserve its white feathers with black tips, black neck, long yellow beak, expressive eyes, red crown, expressive wings, and two long golden orange legs inside two complete purple and white high-top sneakers. Redesign the outfit as a modern violet varsity zip-up sports jacket with white striped edges over plain dark shorts. Short back hem and no tails or belts. No hands other than two feathered wings, no props. Match each of the four action poses and facing directions as closely as possible. Leave space for both wing tips within each quadrant.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 꿀꺽통과 DJ 쿵

[Rivals.png](../../unity/Assets/Fortune/AfterHours/Rivals.png) · 투명 배경

1. [Rivals.png](../../unity/Assets/Fortune/Art/Rivals.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

**첫 시안**

```text
Use case: identity-preserve. Edit image 1 which is an existing square transparent game atlas, into a square transparent atlas with FOUR full-body sprite poses, in a regular 2 by 2 grid. Each of the four figures stays inside its own invisible quadrant, centered near the coordinates (25%,25%), (75%,25%), (25%,75%), (75%,75%), with VERY CLEAR transparent gap at all four outer edges and along the exact centre lines so no poses touch each other or get cut off. Keep all four original reactions, eyes, faces, three-quarter angles, always facing left and preserve line weight. No ground or shadows or sticker border, no effects, NOTHING but the four complete cutouts. Image 2 ONLY for style.
Top row is a fat smug pale mint-green piggy bank TOKEN EXCHANGE MACHINE with the exact same pink snout, curled tail, red high top sneakers, gold nose ring and eyebrows, wearing a little red fitted backwards baseball cap. Make the pig smoothly enameled mint green. Preserve the slot on its back. Replace every flower, fabric, knot and tassel on the body with a bold bright orange sport stripe, a big round transparent side window full of simple golden arcade tokens marked with embossed five-pointed stars and an actual metal coin return slot on its chest. The top left pig has two legs, the top right pig has the same two legs.
Bottom row is the mischievous wild-eyed disco DJ version of the same plump circular character with the iconic blue eyebrows, red button nose and two fangs. Plain buttercream face, red and navy round casing, two huge cobalt and yellow DJ headphones, white-gloved arms HOLDING TWO ELECTRIC PINK-TIPPED PERCUSSION MALLETS. The DJ is seated in a small shiny cherry red retro carnival bumper car with a dark chunky rubber bumper and two gold headlights, a simple yellow lightning bolt on the front. Same car, same face and headphones in both poses. No feet on the car.
Top left pose idle, smug head tilted back and snickering. Top right the same pig in flying tackle, teeth clenched, feet forward as in reference. Bottom left DJ raising both mallets high and cackling in its bumper car. Bottom right DJ leans out of the exact same car, slamming the mallets together towards the ground, intense grin. Car is tilted. NO patterns, no braids, no formal costume. Avoid excess clutter and keep big readable shapes.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

**첫 시안 한 장에 적용한 수정**

```text
Use case: precise object removal. One small correction on the right-hand pig in the TOP RIGHT QUADRANT of this transparent sprite sheet. Remove the single extra little sneaker and the little mint foot sticking out behind the right edge of the pig's bottom (to the extreme right under the curly tail, x=94%, y=28%). There must only be the two big red sneakers in front near its head. Finish the round outline of the pig's rear with smooth mint-green enamel in that small spot, and leave empty transparent space behind him. Keep the tail and coin window. Each of the four characters must be complete with a small clear margin on all sides. Keep both DJ bumper car sprites, left pig, arrangement and canvas, inked linework and every other detail exactly as in source, include the same transparent background. Keep the output a square 2x2 sprite sheet for the game.
```

## 솜대장

[Plush.png](../../unity/Assets/Fortune/AfterHours/Plush.png) · 투명 배경

1. [Tiger.png](../../unity/Assets/Fortune/Art/Tiger.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: identity-preserve. Edit image 1 which is an existing square transparent game atlas, into a square transparent atlas with FOUR full-body sprite poses, in a regular 2 by 2 grid. Each of the four figures stays inside its own invisible quadrant, centered near the coordinates (25%,25%), (75%,25%), (25%,75%), (75%,75%), with VERY CLEAR transparent gap at all four outer edges and along the exact centre lines so no poses touch each other or get cut off. Keep all four original reactions, eyes, faces, three-quarter angles, always facing left and preserve line weight. No ground or shadows or sticker border, no effects, NOTHING but the four complete cutouts. Image 2 shows the new toy tiger design for reference. Do not add the logo, lighting, arena or claw.
Change the realistic pointed claws of all four poses of this same original orange tiger to very large soft paw toes and turn him into the enormous orange STUFFED TOY arcade prize in image 2. Keep his striped tail and face identical, same smirking or ferocious expressions, curly white eyebrows and whiskers, red nose, thick inky contours and great orange and black stripes. Each view has short dark individual STITCHES along one big plush seam down his back or across his ivory belly and a distinct little square golden PRIZE TAG with a single clear orange star, attached to the screen-right ear by a little red loop of string. The ear and tag are clearly separate. No flowers anywhere. Only four limbs per plush tiger. Top left both big round cream paws on ground, self-satisfied grin. Top right wide open mouth with ONE giant soft foreshortened cream paw extended toward screen left like image 1, no claws. Bottom left sat down on rump grimacing in pain eyes shut, pink paw pads facing us and seam down tummy. Bottom right laughing maniacally, one paw raised just like image 1 with pink paw pads but REMOVE the entire pink flower and leaves on the head. Just an ordinary tiger's head with ears and an ear tag as in other 3 views. Do not add anything else. Shrink each pose a bit so there is at least 3% clear padding around edges and between poses, no overspill.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 중계와 회복, 타격, 팀 체력

[Broadcast.png](../../unity/Assets/Fortune/AfterHours/Broadcast.png) · 투명 배경

1. [Broadcast.png](../../unity/Assets/Fortune/Art/Broadcast.png)

```text
Use case: identity-preserve. Edit this exact square 2D arcade game icon atlas. Four complete independent hand-inked cutouts on a transparent background in a regular two-by-two grid. Maintain all four positions, center each object in each quarter, leave at least 3% clear margin around all sides and a wide transparent centre cross gap. Keep line weight, white and black keylines, vivid cel shading, clean sizes legible when small. Keep top LEFT the identical screaming magpie commentator and angular white-edged purple cut-in but change only the emblem on his headphones from a flower to a yellow lightning bolt. Top RIGHT completely REPLACE the entire flower, leaves, petals with a big glossy pink five-pointed arcade star candy with a thick black outer contour, ivory pin-stripe, very readable bold mint green plus sign set on its face with a white outline, a little white glossy highlight and crisp dark cherry shadow. It is a single, compact HEALING pickup, no other shapes behind it. Bottom LEFT keep the same red-yellow-white comic explosion with no changes. Bottom RIGHT the same bright red glass heart badge with the black and gold contour ONLY, remove the entire red knot and tassel and finish off the bottom of the heart point on its own. No flowers, leaves or decorations. Absolutely no text. No cast shadows or extra objects. Only these four icons. True transparent RGBA background.
```

## 폐장 후 경품 교환소

[LastTicket.png](../../unity/Assets/Fortune/AfterHours/LastTicket.png) · 불투명 배경

1. [ShoeStall.png](../../unity/Assets/Fortune/Art/ShoeStall.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)
3. [Broadcast.png](../../unity/Assets/Fortune/AfterHours/Broadcast.png)

```text
Use case: identity-preserve. Edit the first image as one wide 16:9 horizontal panoramic full-bleed comic strip panel for the game's prologue. Keep this exact funny low-key printed ink illustration style of the FIRST image, the same facial proportions and specific dry humor, chunky black-and-cream outlines and a little screenprint stipple. Preserve EXACTLY the composition, characters and complete empty pale warm ivory upper 31% area for game dialogue. DO NOT put any text, dialogue bubbles, borders or lettering in the image. No old roof tiles or historical scenery. Replace thin blue line art of the market with sparse thin muted cobalt pen outlines of a seaside amusement park, just the distant ferris wheel and roller coaster rail starting at 40% height. Same waist-up shoulder-to-shoulder characters behind a horizontal prize redemption counter at the exact same positions. Image 2 shows MODERN COSTUMES. No traditional clothes, no little patterns. The lighting is calm and flat as a print, not neon like image 2.
Four characters, left to right, with a precise storytelling gag. Left, the same exhausted green, single-horned curly character with red headband, single gold hoop and red and white athletic varsity jacket over black tee, face leaning on fist like first image, a glum look. Replace the shoe with one very long zigzag accordion-folded messy pile of pink arcade prize tickets, with a little red star on each ticket. The pile should sit ON the counter at bottom left and spill out the bottom, no letters. Middle-left, the SAME orange persimmon character with leaves, yellow short-sleeve shirt over white tee, carefully counting the tickets with a worried deadpan face, holds ONE golden ticket with a RED FIVE POINT STAR symbol, no shoe. Middle-right, the white rabbit, in a bright blue zip hoodie, guiltily grinning with eyes closed holding a half-eaten bright pink STAR-SHAPED LOLLIPOP on a short white stick, a bite out of one top point (see top right star of image 3 for candy color and green plus symbol only). Make it clear the rabbit is the one holding a delicious lollipop, close to its mouth in a single white furry paw on the right side. No gong or drumstick or mallet. Right, the same tall crane in a purple varsity vest with white trim, one eyebrow raised, glancing straight down at the rabbit's candy, very unimpressed. Only these four original characters. Keep the beak clear, near x=80% y=45%. Heads and eyes at same exact heights as the first image. Clean visual storytelling, uncluttered. Preserve ALL the ample negative space above their heads.
```

## 공격 준비

[Windup.png](../../unity/Assets/Fortune/AfterHours/Windup.png) · 투명 배경

1. [Windup.png](../../unity/Assets/Fortune/Art/Windup.png)
2. [Mallet.png](../../unity/Assets/Fortune/AfterHours/Mallet.png)
3. [Tambourine.png](../../unity/Assets/Fortune/AfterHours/Tambourine.png)
4. [Popcorn.png](../../unity/Assets/Fortune/AfterHours/Popcorn.png)
5. [Wing.png](../../unity/Assets/Fortune/AfterHours/Wing.png)

```text
Use case: identity-preserve. Edit the FIRST image only. The other four reference images show what each hero now wears and carries. Reproduce the entire FIRST square sprite sheet arranged in the exact same poses, including each character's silhouette, size, expression, and facing right. Replace the outfits and props consistently with examples 2-5. These are four complete and different FULL BODY poses, one inside each of four equal quadrants on clear alpha, centered on (25%,25%), (75%,25%), (25%,75%), (75%,75%). No clipping. Leave 3% clearance from all edges including cross gaps. Transparent everywhere else. No frame, no floor, no shadow or effects. A clean square RGBA atlas. Each has exactly two legs and two complete sneakers.
TOP LEFT image 2 mint cheek with one gold horn, red headband and two tails, red varsity jacket over black tee and black striped track pants. Both hands gripping a navy handle of one red star arcade mallet raised high behind its back, ready for a smash. TOP RIGHT image 3 white long-eared rabbit, royal blue zipped hoodie, navy shorts, blue high tops, a single little yellow drumstick and a round solid blue tambourine with silver jingles and one yellow star, drawn back, scrunched face and knees bent. BOTTOM LEFT image 4 the round orange fruit boy in a yellow bowling shirt over white tee and dark shorts, gripping one small red and cream carton of popcorn BEHIND him, coiled to spring. BOTTOM RIGHT image 5 the long-legged black and white crane in sleeveless violet zip varsity vest, navy shorts and purple high tops with spread wings one leg raised, ready to kick. The crane always has two yellow legs and two wings. No hands on the bird. No robes, no belts, no sashes, no fans or gold gongs.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 공격 마무리

[Finish.png](../../unity/Assets/Fortune/AfterHours/Finish.png) · 투명 배경

1. [Finish.png](../../unity/Assets/Fortune/Art/Finish.png)
2. [Mallet.png](../../unity/Assets/Fortune/AfterHours/Mallet.png)
3. [Tambourine.png](../../unity/Assets/Fortune/AfterHours/Tambourine.png)
4. [Popcorn.png](../../unity/Assets/Fortune/AfterHours/Popcorn.png)
5. [Wing.png](../../unity/Assets/Fortune/AfterHours/Wing.png)

```text
Use case: identity-preserve. Edit the FIRST image only. The other four reference images show what each hero now wears and carries. Reproduce the entire FIRST square sprite sheet arranged in the exact same poses, including each character's silhouette, size, expression, and facing right. Replace the outfits and props consistently with examples 2-5. These are four complete and different FULL BODY poses, one inside each of four equal quadrants on clear alpha, centered on (25%,25%), (75%,25%), (25%,75%), (75%,75%). No clipping. Leave 3% clearance from all edges including cross gaps. Transparent everywhere else. No frame, no floor, no shadow or effects. A clean square RGBA atlas. Each has exactly two legs and two complete sneakers.
TOP LEFT image 2 mint cheek with one gold horn, red headband and two tails, red varsity jacket over black tee and black striped track pants. Both hands gripping a navy handle of one red star arcade mallet extended LOW in front at floor level, having just smashed the ground. TOP RIGHT image 3 white long-eared rabbit, royal blue zipped hoodie, navy shorts, blue high tops, a single little yellow drumstick and a round solid blue tambourine with silver jingles and one yellow star, leaning back with both arms spread, eyes squeezed and big toothy grin. BOTTOM LEFT image 4 the round orange fruit boy in a yellow bowling shirt over white tee and dark shorts, gripping one small red and cream carton of popcorn extended low in front as he leans forward, lips pursed. BOTTOM RIGHT image 5 the long-legged black and white crane in sleeveless violet zip varsity vest, navy shorts and purple high tops with spread wings finishing a kick in a low lunge. The crane always has two yellow legs and two wings. No hands on the bird. No robes, no belts, no sashes, no fans or gold gongs.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 맞은 상대

[RivalHit.png](../../unity/Assets/Fortune/AfterHours/RivalHit.png) · 투명 배경

1. [RivalHit.png](../../unity/Assets/Fortune/Art/RivalHit.png)
2. [Rivals.png](../../unity/Assets/Fortune/AfterHours/Rivals.png)

```text
Use case: identity-preserve. Edit image 1 which is an existing square transparent game atlas, into a square transparent atlas with FOUR full-body sprite poses, in a regular 2 by 2 grid. Each of the four figures stays inside its own invisible quadrant, centered near the coordinates (25%,25%), (75%,25%), (25%,75%), (75%,75%), with VERY CLEAR transparent gap at all four outer edges and along the exact centre lines so no poses touch each other or get cut off. Keep all four original reactions, eyes, faces, three-quarter angles, always facing left and preserve line weight. No ground or shadows or sticker border, no effects, NOTHING but the four complete cutouts. Image 2 is the FINAL CHARACTER DESIGN and props. Replace old bodies, vehicles, outfits and patterns of image 1 with the exact modern designs from image 2. Use image 1 only for facial reactions and recoil poses.
Top row is a fat smug pale mint-green piggy bank TOKEN EXCHANGE MACHINE with the exact same pink snout, curled tail, red high top sneakers, gold nose ring and eyebrows, wearing a little red fitted backwards baseball cap. Make the pig smoothly enameled mint green. Preserve the slot on its back. Replace every flower, fabric, knot and tassel on the body with a bold bright orange sport stripe, a big round transparent side window full of simple golden arcade tokens marked with embossed five-pointed stars and an actual metal coin return slot on its chest. The top left pig has two legs, the top right pig has the same two legs.
Bottom row is the mischievous wild-eyed disco DJ version of the same plump circular character with the iconic blue eyebrows, red button nose and two fangs. Plain buttercream face, red and navy round casing, two huge cobalt and yellow DJ headphones, white-gloved arms HOLDING TWO ELECTRIC PINK-TIPPED PERCUSSION MALLETS. The DJ is seated in a small shiny cherry red retro carnival bumper car with a dark chunky rubber bumper and two gold headlights, a simple yellow lightning bolt on the front. Same car, same face and headphones in both poses. No feet on the car.
These are all recoil poses in response to hits. TOP LEFT eyes tightly closed, mouth open, kicking one sneaker into the air, TOP RIGHT both shoes in the air, mouth wide open with large spiral eyes. Only TWO sneakers per pig. BOTTOM LEFT the DJ with scrunched closed eyes holding mallets up to the cheeks, grimacing in pain as its red bumper car bounces; BOTTOM RIGHT same DJ panicked looking up, eyes bulging, mouth agape, mallets in the air with entire red car tilted in recoil. Both DJs seated in a full bumper car exactly as in image 2.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 매표소

[Boardwalk.png](../../unity/Assets/Fortune/AfterHours/Boardwalk.png) · 불투명 배경

1. [MarketGate.png](../../unity/Assets/Fortune/Art/MarketGate.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: environment concept. Edit image 1 which is the existing game playfield. New modern amusement park environment, after the gates have closed. WIDE 16:9 full bleed landscape artwork for an actual 2D arcade comic side-view fighting game with a high view of a floor. The first image is the precise template for the shape of the field, the depth and placement of its gigantic floor, and the art style. Reference 2 is the game's poster for color and identity only. Do NOT include its characters or type.
Match image 1 perspective exactly. Horizon very near top of the frame. Empty floor starts at 21% down the image in the centre. Very top fifth of image for background scenery. The playable floor must be EMPTY, extending completely from edge to edge beginning at 35% down the image, extending under bottom border in the middle. Low shallow curved safety rail follows the outline of the old ring exactly. Very thin perimeter at extreme edges and bottom corners, like the reference. A huge expanse of reading space on the floor, a single broad midtone, just touches of irregular inky scuffing, printed speckle and a little edge lighting. Floor MUST be extremely quiet. NO bold lines, no decals, no shadows or symbols on the actual playable area. The visual interest is in the framing. Clear and readable graphic shapes in scenery, tactile hand-inked comic, a few high-contrast arcade bulbs on strong black contours. No players, no characters, people, onlookers, animals or crowd, no human faces, no hazards, no interface or border, no lettering, no numbers, no signs with writing, absolutely no logo or watermark. Remove every bit of the old market, trees, banners, ropes, floral decoration or buildings.
Stage one. Token exchange on the boardwalk. Late sunset on a seaside amusement pier with low coral clouds above distant dark blue sea, a twisting rollercoaster track silhouetted against a strip of pink and apricot sky at top right and a ferris wheel to the left. At the far rear centre a single symmetrical compact turquoise and red carnival ticket booth with an oversized golden arcade token topper (with one embossed five-pointed star instead of a square), small pearl bulbs. Under striped red and canvas awnings one closed concession kiosk at each side, brass shutters down, with one or two graphical icons of popcorn or a soda cup as roof decorations. No text. No flagpoles. A low cherry-red and teal padded metal rail with small light bulbs curves around the edge of the court. The entire court floor is warm light honey and light apricot wooden pier boards with a FEW thin understated horizontal low contrast joins at very long intervals, no stripes or strong perspective lines. Very sparse scuffs, well-lit, gentle soft tones in the wood as in image 1. Small folded carnival tickets in extreme bottom corners only. Rich blues, deep reds, glowy gold, pink evening sky. After hours but still plenty of golden sunlight.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 범퍼카장

[Bumpers.png](../../unity/Assets/Fortune/AfterHours/Bumpers.png) · 불투명 배경

1. [DrumCourt.png](../../unity/Assets/Fortune/Art/DrumCourt.png)
2. [Poster.png](../../unity/Assets/Fortune/AfterHours/Poster.png)

```text
Use case: environment concept. Edit image 1 which is the existing game playfield. New modern amusement park environment, after the gates have closed. WIDE 16:9 full bleed landscape artwork for an actual 2D arcade comic side-view fighting game with a high view of a floor. The first image is the precise template for the shape of the field, the depth and placement of its gigantic floor, and the art style. Reference 2 is the game's poster for color and identity only. Do NOT include its characters or type.
Match image 1 perspective exactly. Horizon very near top of the frame. Empty floor starts at 21% down the image in the centre. Very top fifth of image for background scenery. The playable floor must be EMPTY, extending completely from edge to edge beginning at 35% down the image, extending under bottom border in the middle. Low shallow curved safety rail follows the outline of the old ring exactly. Very thin perimeter at extreme edges and bottom corners, like the reference. A huge expanse of reading space on the floor, a single broad midtone, just touches of irregular inky scuffing, printed speckle and a little edge lighting. Floor MUST be extremely quiet. NO bold lines, no decals, no shadows or symbols on the actual playable area. The visual interest is in the framing. Clear and readable graphic shapes in scenery, tactile hand-inked comic, a few high-contrast arcade bulbs on strong black contours. No players, no characters, people, onlookers, animals or crowd, no human faces, no hazards, no interface or border, no lettering, no numbers, no signs with writing, absolutely no logo or watermark. Remove every bit of the old market, trees, banners, ropes, floral decoration or buildings.
Stage two is an electric disco bumper car rink inside the dodgems pavilion by the sea at blue hour. The playfield floor is a LIGHT COOL AQUA BLUE with a hint of violet, soft and satin like a roller rink, just two or three soft faint tire scuffs and a couple tiny graphic glints way at the edges. No floor pattern or tile grid. The ring is edged with a padded dark rubber bumper rail with an electric yellow stripe, small studded blue lights and a few compact yellow arrows, curving to match the outline of the first image. At far upper center place a DJ booth with two stacks of loudspeakers and a big yellow lightning bolt emblem over a low horizontal strip of brightly colored audio equalizer bars. A round mirror ball peeks in just from the top of frame, two black truss arches with few pink and cyan spotlights. Deep cobalt evening sky and silhouettes of roller coaster and fair rides seen through openings. A couple of charming unoccupied parked old-fashioned bumper cars are BEHIND THE RAIL IN THE FAR BACKGROUND at either side only, no cars on floor, small tire stacks framing the extreme bottom two corners. Whole environment in bright hand drawn mid-century carnival shapes with shimmering blue metal, gold lightning and graphic pink neon. Keep all interest out toward edges and very top only, no perspective grid.
Preserve the reference's exact punchy 2D arcade comic illustration style, expressive cartoon proportions, confident thick-to-thin black brush contours, deliberate clean cel shadows, rich solid block colors, tiny hand-inked chips and sparse screen tone, graphic ivory edge highlights. Keep shapes intentional, readable and uncluttered. The new setting is a modern seaside amusement park after closing, absolutely no historical or folk clothing, traditional motifs, calligraphy, temple roofs, peonies, gilded ornament or traditional scenery. No brands or signature, no photorealism, no 3D render, no model-sheet text.
```

## 수집 스티커

[Keepsakes.png](../../unity/Assets/Fortune/AfterHours/Keepsakes.png) · 투명 배경

1. [Keepsakes.png](../../unity/Assets/Fortune/Art/Keepsakes.png)
2. [Broadcast.png](../../unity/Assets/Fortune/AfterHours/Broadcast.png)
3. [Plush.png](../../unity/Assets/Fortune/AfterHours/Plush.png)
4. [Rivals.png](../../unity/Assets/Fortune/AfterHours/Rivals.png)

```text
Use case: illustration. Edit only the FIRST image, a transparent 3x3 atlas of nine souvenir stickers for my arcade game. Output a SQUARE high quality TRANSPARENT RGBA PNG. Exactly NINE complete individual iconic die-cut stickers. Each sticker must be entirely contained in one cell of an invisible REGULAR 3 BY 3 grid of same-size squares. Keep the centers at x=16.7%,50%,83.3% and y=16.7%,50%,83.3%. Shrink all sticker shapes slightly so EVERY ONE is surrounded by a wide clear margin, at least 10% within each cell. Have a continuous heavy black outline and a thin crisp pure white solid die-cut border on EACH sticker. No stray white pixels or roughness anywhere. Transparent background with no effects. Match same lively ink and simple solid glossy cel colors. No letters, captions, words or numbers. Images 2,3,4 only used to reference the NEW designs.
Top left replace with a single shiny gold arcade token, a gold embossed five-point star in its center. No hole, no ribbon or tassels. Top middle replace with a tiny red retro electric bumper car with a yellow lightning bolt, headlights and black bumper as image 4, no driver, angled a little in 3/4. Top right the same grinning orange tiger HEAD but no flowers. Give it one golden star tag hanging from the right ear like the stuffed toy in image 3.
Middle row left keep the bright scarlet cracked heart with a crossed bandage, middle replace the flower in the center of the sheet with a glossy bright pink star-shaped lollipop on a white stick with a bright green plus on its face exactly like the candy in image 2, middle row right keep two gold tickets with red star.
Bottom left same blue and silver chain links at a diagonal with yellow sparks; bottom center keep the single winged red trainer from reference 1; bottom right replace knot with a wooden rubber hand stamp with a round glossy red ball grip leaving a single tilted red star ink stamp on an ivory square card. Nine bright confident arcade comics badges, illustrated with bold black shadows and clean shiny highlights. No motifs from historical eras.
```

## 우승 후 · 출구

[Turnstile.png](../../unity/Assets/Fortune/AfterHours/Turnstile.png) · 불투명 배경

1. [LastTicket.png](../../unity/Assets/Fortune/AfterHours/LastTicket.png)
2. [Plush.png](../../unity/Assets/Fortune/AfterHours/Plush.png)

```text
Use case: identity-preserve. New, single, wide 16:9 panoramic comic panel showing the WIN ending to the original seaside amusement park game illustrated in the FIRST image. MATCH THE FIRST IMAGE'S EXACT hand-drawn printed ink-on-cream-paper illustration, bold but loose black outlines, irregular scratchy hatching, specific faces, quiet wry humor, graphic flat colors and slight grain. The SECOND image is reference ONLY for one new character, an overstuffed plush toy tiger with a yellow star price tag dangling from its ear. Exactly the same five characters in ONE SCENE, a new composition, not a montage. The upper 31% MUST be completely empty pale ivory like the first image for speech balloons the game adds. NO WRITING, TEXT, BALLOONS, MARKINGS, PANEL BORDERS or lettering anywhere.
The big sight gag is a comically enormous, round, stitched orange and black striped cuddly tiger plush JAMMED and SQUASHED between the TWO narrow vertical blue metal posts of a ticket turnstile at the park's pedestrian exit gate at bottom center. Low blue rails leading off left and right, sparse blue linework of the seaside ferris wheel and pier far behind like image 1. No counter now. No more ticket pile. No roof. Only the bottom two thirds is illustrated. A square-on waist-up view. Center of image at x=52%, y=63% is the ONE huge plush tiger facing forward, taking up most space, its fat cheeks and belly creased by the posts, his face poking through. His narrowed eyes and very smug restrained little smile reveal that he's secretly delighted to be stuck. He doesn't want to go. The plush has visible thick seam stitches, curled ivory eyebrow whiskers and a dangling star price tag. His soft front paws flop out to his left and right.
Left quarter: the same curly green character with ONE SMALL GOLDEN HORN, red headband, red varsity jacket with cream sleeves and black shirt, leaning back desperately tugging the large stuffed paw on the left toward himself, both his hands ON THE SAME PAW, gritted teeth and red cheeks. At his feet near the lower left edge, the little orange persimmon with leaves, in yellow shirt, eyes wide in dismay holding a single golden ticket. Right quarter: the same white rabbit in a blue hoodie helps tug the other plush paw with a goofy determined expression and two ears swept back. At far right the tall crane from image 1 in purple vest, head tilted, looking unimpressed at their efforts. Keep crane head below y=31%. Clear poses, no extraneous details. Keep top 31% entirely blank. No duplicate figures, no random characters and no live tiger, just one big funny stuffed prize.
```

## 탈락 후 · 교환소

[Refund.png](../../unity/Assets/Fortune/AfterHours/Refund.png) · 불투명 배경

1. [LastTicket.png](../../unity/Assets/Fortune/AfterHours/LastTicket.png)

```text
Use case: identity-preserve. Draw the final LOSING punchline panel of this particular seaside amusement park comic, a single wide panoramic 16:9 horizontal comic frame. Preserve the FIRST image's exact illustration style, specific faces, sizes relative to each other, colors, loose hand-drawn brush and ink with scratchy hatching on warm creamy printed paper, subtle ink stipple, the same friends at the same prize counter. The four friends came back exhausted a few minutes later. The top 33% must remain totally empty pale warm ivory across the entire frame for the game's own speech bubbles. No text, lettering, balloons, borders or marks there. Keep the sparse distant blue ink outline of the closed pier and rollercoaster and ferris wheel, as in the original. A horizontal wooden counter across the very bottom and the same messy accordion pile of pink tickets with red star symbols spilling down on the left.
New poses and a dry visual joke. Left to right. Left x=17% is the same green curly-haired horned character in red varsity jacket and red headband, face-down fast asleep in a pile of pink tickets, one tiny yellow ticket stuck to their forehead, gold horn visible. Center-left x=39%, the same little orange persimmon wearing yellow, reaching over and tugging on the white INSIDE-OUT LINING of the rabbit's empty BLUE hoodie's front kangaroo pocket searching for another ticket. The small orange character has an intensely serious frown, looking at the empty pocket. Center-right x=61%, the same white rabbit in a blue zip hoodie, very guilty sideways glance, big wet puppy eyes, ears flopped down behind. Rabbit offers ONE very nearly eaten pink star lollipop on a white stick for a refund, sheepishly extending it in the right white furry paw on the viewer's right. The lollipop is reduced to a single tiny pink point with two bite marks barely left on the white stick, no green cross this time. Right x=85%, the same tall crane in the purple varsity vest with white trim, bent low to scrutinize the little eaten candy stick with a deeply skeptical squint and one big raised eyebrow. Only these four original friends. Keep all silhouettes separated, faces at similar height to the reference. Clear natural anatomy, simple limbs. Punchline readable in silhouette. No other props, no text. No action lines or sparkles. LARGE EMPTY negative space overhead.
```

## Windows 별사탕 아이콘

[Bite.png](../../unity/Assets/Fortune/AfterHours/Bite.png) · 투명 배경 · 1,254 × 1,254

1. [LastTicket.png](../../unity/Assets/Fortune/AfterHours/LastTicket.png)

```text
Make a single isolated desktop game icon, square 1:1 canvas, transparent background. Our original comic game's reference scene is supplied only for the design of the item held by the white rabbit. Draw just that exact bitten pink star lollipop as the entire icon, in a bold clean condensed cartoon sticker form. No characters and no text. Centered hero silhouette fills the full square with only a thin transparent margin of 4% on every edge. The shape is an upright plump FIVE-pointed STAR tipped a little to the left; its top point leans a bit to the upper left. Candy itself should be HUGE, occupy ~91% width and ~82% height. A VERY SHORT white lolly stick showing between the two lower points, angled slightly to the bottom right, close to a stub and much shorter than the candy. All parts touch. One prominent scalloped bite missing from the upper-right point edge, exposing golden-yellow cookie inside. Keep the silhouette easily readable, five-pointed star. Broad flat raspberry pink face with small hot red cel-shaded bottom side. ONE simple large emerald-green fat PLUS SIGN, outlined in thick ivory, centered on the pink candy just like in the reference, occupying 42% the width of the icon. Unbroken VERY HEAVY midnight ink cartoon contour, with a narrow cream-white keyline OUTSIDE the ink all around the sticker for dark surfaces. Linework should have human brush energy. One simple short cream shine dash. Instant clarity at 24 pixels. This must work as an indie PC game's taskbar icon. Minimal colors, no gradient, no texture or crumbs, no optical glow, no cast shadow, no other objects, no border box, no badge, no background at all. Crisp, iconic, original comic art. Transparent PNG.
```

## 출구 옆 즉석사진

두 장의 엔딩 만화를 입력으로 사용했다. 승패에 맞는 인물 표정과 노을을 별도 파일로 준비했다. 캐릭터 배치, 파도랜드 글씨, 이름, 수상자, 기록과 표 개수는 [게임의 인쇄 코드](../../unity/Assets/Fortune/Play/ParkPhoto.cs)에서 더한다.

### 천 장을 모은 날

[GroupWin.png](../../unity/Assets/Fortune/AfterHours/GroupWin.png) · 투명 배경

1. [Refund.png](../../unity/Assets/Fortune/AfterHours/Refund.png)
2. [Turnstile.png](../../unity/Assets/Fortune/AfterHours/Turnstile.png)

```text
Use case: identity-preserve. Create one game-ready transparent square PNG sprite sheet, 2 × 2 exact equal cells, to go with the two supplied illustrations from our original amusement-pier comic. Use the four friends in the references as exact character designs. We are making a souvenir photo booth after they won a match. Keep the loose thick-to-thin black brush lines, flat slightly imperfect screenprinted color, cream paper whites, restrained hatching and spare tiny speckling from the reference. Funny, candid, graphic silhouettes. No glossy render. Do not include any setting, background, furniture, tiger, border, framing, UI, word, number, watermark, confetti, or lightning. True alpha around and between all four subjects.
Draw FOUR chest-up portraits ONLY, one per square quadrant. Everyone faces camera in an appealing straight-on head-and-shoulders shot. Fairly close, showing the tops of the chest down to a STRAIGHT horizontal crop of each torso just a little below the shoulders, so we can place it behind a painted photo ledge. Full heads, ears, hands and shoulders inside their own cell, with small consistent alpha margins, NO overlapping the horizontal or vertical middle seam, no touching sheet edges. Fill 88% of each cell. Four different reactions, including one deadpan. Precisely this placement:
TOP LEFT only: olive-mint green round tough little goblin boy, unruly curly black hair, ONE short golden horn, red tied headband, small gold hoop earring, red varsity jacket with cream sleeves. Grinning triumphantly, toothy smile with a tiny fang, right eye squeezed shut and one green thumbs-up close to his cheek, like he's proud but trying too hard.
TOP RIGHT only: white rabbit, pink long ears flopped diagonally to fit, pink triangular nose, cobalt-blue zipped hoodie. Eyes scrunched up laughing naturally, two small front teeth, both paws tucked against cheeks.
BOTTOM LEFT only: round orange persimmon child, green leaves and brown stem, tiny yellow hoodie, two simple oval eyes in the same style, blushing in surprised delight, small mouth making an O, proudly raising a SINGLE little yellow ticket with ONE simple red star and scalloped edges with both small hands at chest level. No face added to the ticket.
BOTTOM RIGHT only: tall lean white red-crowned crane bird with black neck, white face, red crown, long yellow beak, purple varsity vest with white wings. Dignified and entirely deadpan with one eyebrow raised as the camera goes off. Head turned just a little to the left, both eyes discernible if natural. Not a duck, not wearing glasses.
Preserve the unique proportions, physical warmth and inked style of the exact faces. No cutout outline around the silhouettes. The four portraits must be independent movable layers with only transparent space between them. Quadrant order green red, white blue, orange yellow, white purple. Aspect ratio 1:1.
```

### 한 장이 모자란 날

[GroupLoss.png](../../unity/Assets/Fortune/AfterHours/GroupLoss.png) · 투명 배경

1. [GroupWin.png](../../unity/Assets/Fortune/AfterHours/GroupWin.png)
2. [Refund.png](../../unity/Assets/Fortune/AfterHours/Refund.png)

```text
Use case: identity-preserve. This is another set of photo booth expressions for the SAME four original amusement-pier comic characters. Please edit IMAGE 1 in place. KEEP THE IDENTICAL 2×2 transparent sprite sheet, exact same chest-up, front-facing photo composition, order, transparent gaps between quadrants and all borders, bottom cuts straight at chest level, same scale, costumes, ink lines, coloring and hairstyles. Image 2 is only an acting reference for disappointment after losing by a single prize ticket. No setting, no panel separators, no text, no furniture, no outside symbols, no extra effects, no extra arms. No outline around silhouettes. Transparent background. Square sheet.
Change only expressions and small props:
TOP LEFT green goblin, single golden horn and yellow star sticker on forehead, red jacket. He is so tired he fell asleep posing. Both eyes closed, drooling very slightly from corner of mouth, head slightly tilted. One green thumbs-up still raised, comically oblivious.
TOP RIGHT white rabbit in cobalt zipped hoodie: open eyes looking sheepishly to one side, ears down, with a distressed half smile and one small sweat drop. Holding a WHITE lollipop stick with the TINY pink crescent remnant of a completely eaten lollipop in one paw, close beside his cheek, not touching his mouth. Use the little prop from image 2. NO ticket.
BOTTOM LEFT orange persimmon kid with leaf, stem, yellow hoodie. BOTH eyes narrowed, tight little mouth and an accusatory, frustrated glare. Both sleeves and little arms folded across his chest. He has no ticket in his hands. Completely remove ticket from this character.
BOTTOM RIGHT slender white and black crane bird, red crown and yellow beak in purple varsity vest. Hide eyes with ONE bent white feathered WING draped over forehead, facepalming in resignation. Yellow beak still clearly visible pointing down. Wing naturally joins shoulder on one side and does not cross outside this cell.
All four are unique and funny, staying in character. Thick and thin black brush line. Do not modernize, polish or smooth the art. Transparent all around four individual busts. Make sure each of the four normal chest-up portraits remains comfortably inside their cell as in image 1, nothing drawn in the middle seams. PNG 1:1.
```

### 관람차 너머 노을

[PierSunset.png](../../unity/Assets/Fortune/AfterHours/PierSunset.png) · 불투명 배경

1. [Refund.png](../../unity/Assets/Fortune/AfterHours/Refund.png)
2. [Turnstile.png](../../unity/Assets/Fortune/AfterHours/Turnstile.png)

```text
Use case: scene-removal. Produce an original FULL BLEED 16:9 landscape photo booth BACKDROP for our seaside pier game. These TWO matching hand-inked ending illustrations are the style and location reference. Completely remove ALL characters, table, tickets, barriers and all props in the foreground. Leave no trace of them or shapes resembling them. Show only the amusement park and the sea behind them, viewed from the water, on the same warm cream stock. NO PEOPLE OR ANIMALS. The new background will go behind the happy or sad characters later. Capture the very last bit of warm sunlight turning to violet just after sunset, not night. Keep the hand of the references: confident hand-drawn ultramarine blue lively thin and thick slightly wavering ink contours, warm uncoated cream pulp paper flecks inside flat screenprinted shapes, beautifully sparse and economical. Color palette of French blue, cornflower, peach pinks, cream, deep rich indigo, little hits of yellow-orange. Deliberately a small number of details. No faces, no words or text, no typography, no signs, no logos, no letters, no stars-as-props, no border. No 3D or photographic rendering, no fantasy, no radial rays.
Composition for a true horizontal postcard. The big round observation wheel is a bold graphic circle centered around x=81%, y=31% of the whole canvas, fully visible with its highest point 8% down from the top edge. Include a small number of chunky orange and red enclosed gondolas and dots of early warm lights on the rim. Across the left third of the canvas the sweeping silhouette of a seaside roller coaster on wooden lattice rises about as high, and a little striped carousel roof below. Low distant pier runs across the full width at about the vertical midpoint. The sky in the upper CENTER, from x=31–65%, is roomy and quiet, no hard marks there; clear coral peach and golden clouds barely edged in pale buttercream. Thin crescent moon in a small clear patch above the coaster if tasteful. The bottom half is clean, deep blue ocean with broken thin bright ripples and long linear reflections of the lights, darker towards the bottom. No near pier, no railing, no beach, no garlands. This backdrop should look like something you'd want to send a friend as a postcard. Landscape 16:9.
```

## 강타를 받은 세 보스

2026-12-30 KST · [RivalSquash.png](../../unity/Assets/Fortune/AfterHours/RivalSquash.png) · 투명 배경 · 1254×1254

내장 이미지 생성 도구에서 [RivalHit.png](../../unity/Assets/Fortune/AfterHours/RivalHit.png)와 [Plush.png](../../unity/Assets/Fortune/AfterHours/Plush.png)를 입력했다. 왼쪽 위부터 꿀꺽통, DJ 쿵, 솜대장의 피격 자세를 넣었다. 오른쪽 아래는 솜대장이 바닥에 떨어진 뒤의 모습이다.

```text
Edit the two provided sheets for our own cel-animated arcade game into a single new KEYFRAME sprite sheet of the SAME three bosses struck by an invisible huge hammer. Sheet 1 (pig and clown) and Sheet 2 (tiger) are the exact designs to match. A perfectly square TRANSPARENT cutout atlas arranged 2 by 2. ONE complete figure in each quadrant. Each body has been squashed DOWN, short broad cartoon compression pose with plenty of transparent space above, as if a giant weight was just dropped on their heads. Hands, noses, snouts, shoes, jingle sticks, ears, and wings of the ears must fit within the cell with clear transparent gutter across the center and ample margin. All are looking slightly to screen LEFT. Each figure should occupy around 83 percent of quadrant width. Keep linework, exaggerated appeal, shiny cel shading, bold inky black silhouettes, colors and all accessories exactly as in the originals. No letters. No motion lines. No background or cast shadows, NO FX, no added stars, no hammer drawn anywhere.
TOP LEFT is ONE mint green spherical pig arcade coin machine from reference 1, short and broad as a splatted rubber ball, both red sneakers on the ground spread wide underneath it, red baseball cap, gold nose ring and orange racing stripe and coin window on its right flank. Pig squints tightly, very funny puffed cheeks, ears flattened out, squished snout. Keep the gold coins inside its round window.
TOP RIGHT is ONE red bumper car with the same white faced drum clown from reference 1, blue flaming eyebrows, headphones and red nose. At impact body ducks LOW inside his car, eyes tightly shut, head barely above steering wheel, bracing himself with both white gloves, two pink mallets knocked sideways on either side, car has two round yellow headlights, yellow lightning emblem, black rubber rim flexing wide.
BOTTOM LEFT is ONE orange stuffed tiger toy from reference 2. Face SQUISHED into its TWO wide front paws, chest flat to floor, eyes shut in comical concentration, cheeks puffed, striped tail standing up from back. Star ticket on its ear. Very wide and low profile. Fully visible entire toy including paws and tail.
BOTTOM RIGHT is the SAME stuffed tiger AFTER bouncing on the floor, slumped on its fluffy butt with huge pink paw pads turned forward, zonked out, eyes comically spiraling, mouth open and tongue sticking out. Cream chin and white curly eyebrows, star hang tag on ear and stitched seams. Entire body including curled tail. Funny plush toy.
Extra care: exactly four isolated characters, no grid lines or watermark. Transparent background with true alpha. Do not crop anything.
```
