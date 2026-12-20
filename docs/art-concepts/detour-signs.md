# 셋째 길과 샛길 표식

[원본](../../unity/Assets/Fortune/NightArt/Detours.png)은 내장 image_gen으로 투명 배경을 지정해 새로 만들었다. 외부 이미지와 사용자 참고 이미지를 사용하지 않았다. 화살표, 물풍선, 전기 플러그, 꼬리표, 펀치 기계, 황금 종 순서다. 1536 × 1024 원본에서 열 경계는 512와 1024, 행 경계는 위에서 505픽셀이다. 물풍선과 계기판 사이에서 알파값이 낮은 빈 줄을 골랐다.

## 제작 프롬프트

```text
Use case: illustration-story
Asset type: A single transparent landscape 1536x1024 PNG atlas for an original arcade game about four goofy employees on the night shift at a seaside funfair. Exactly six distinct isolated sticker-like illustrated props in TWO rows of THREE evenly spaced square cells. Cell centers at x 256, 768, 1280 and y 256, 768. Center each prop in its own 512x512 cell occupying about 73% of the width and height. Leave a clean completely transparent gutter on all four sides of each. Do NOT draw panels, labels, borders, text, letters, digits, grids, gradients, background, characters, or cast shadows.
Strong graphic design for tiny game sprites. Lively hand-inked 1990s arcade manga, chunky angular black brush contour of varying widths with a very thin warm cream rim outside it, vivid clean cel colors, purposeful high contrast highlights, limited halftone dots in shadows only. Fun silhouettes, different shape and palette per icon, minimal tiny details. Must read instantly at 48 pixels.
Top left, a turquoise bent right-turn detour road sign with a fat cream right arrow and one short bent striped road post. Top middle, one round bright magenta carnival water balloon with a cheeky smiling face, a yellow tied neck, very short curled string and white reflection. Top right, a broken blue two-prong electrical plug, thick curved blue cable trailing behind it, chunky separate yellow spark right at the tip, reads as electricity.
Bottom left, a striped red and orange bushy raccoon tail sticking out from a tiny checkered racing pennant at its base, playful curved S silhouette. Bottom middle, a red and white circular funfair strength meter gauge with chunky contrasting red needle swinging to high and a small red impact burst above it, no digits whatsoever. Bottom right, a large shining tilted golden brass service bell on a burgundy base ringing with two tiny yellow music accent marks. Entire transparent background. Sharp flat-color opaque silhouettes, no visual elements between props.
```
