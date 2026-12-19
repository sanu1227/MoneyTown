'use strict';

// node docs/fortune-guide/export.cjs
// 저장소 원본과 글꼴 허가문을 한 HTML에 넣는다. 이미지·글꼴 파일은 변환하지 않는다.
const { readFileSync, mkdirSync, writeFileSync } = require('node:fs');
const { join, extname } = require('node:path');
const read = file => readFileSync(join(__dirname, file), 'utf8');
const mime = { '.png': 'image/png', '.otf': 'font/otf', '.ttf': 'font/ttf' };
const css = read('guide.css').replace(/url\("([^"]+)"\)/g, (_, file) => {
  const type = mime[extname(file)];
  if (!type || !file.startsWith('../../unity/Assets/')) throw new Error(file);
  const bytes = readFileSync(join(__dirname, file));
  return `url("data:${type};base64,${bytes.toString('base64')}")`;
});
const licenses = [
  'Noto Sans CJK KR · © 2014-2021 Adobe (http://www.adobe.com/).',
  read('../../unity/Assets/Resources/OFL.txt'),
  'Gaegu Bold',
  read('../../unity/Assets/Fortune/Art/Gaegu-OFL.txt')
].join('\n');
const pictures = Array.from({length: 120}, (_, i) => {
  const file = join(__dirname, 'screens', String(i).padStart(3, '0') + '.jpg');
  return 'data:image/jpeg;base64,' + readFileSync(file).toString('base64');
});
const strips = Array.from({length:24}, (_,i) => {
  const file = join(__dirname, 'strips', String(i).padStart(2, '0') + '.jpg');
  return 'data:image/jpeg;base64,' + readFileSync(file).toString('base64');
});
const depots = Array.from({length:6}, (_,i) => {
  const file = join(__dirname, 'depots', i + '.png');
  return 'data:image/png;base64,' + readFileSync(file).toString('base64');
});
const html = read('../fortune-guide.html')
  .replace('id="depot-pictures">[]', () => 'id="depot-pictures">' + JSON.stringify(depots))
  .replace('id="strip-pictures">[]', () => 'id="strip-pictures">' + JSON.stringify(strips))
  .replace('id="stage-pictures">[]', () => 'id="stage-pictures">' + JSON.stringify(pictures))
  .replace('<link rel="stylesheet" href="fortune-guide/guide.css">', () => `<style>\n${css}\n</style>`)
  .replace(/<script src="fortune-guide\/([a-z]+\.js)"><\/script>/g,
    (_, file) => `<script>\n${read(file).replace(/<\/script/gi, '<\\/script')}\n</script>`)
  .replace('</body>', () => `<script type="text/plain" id="font-licenses">\n${licenses}\n</script>\n</body>`);
if (!html.includes('id="depot-pictures">["data:image/png;base64,') ||
    html.split('data:image/jpeg;base64,').length !== pictures.length + strips.length + 1 ||
    html.includes('src="fortune-guide/') || html.includes('href="fortune-guide/') ||
    html.includes('url("../../unity/') || !html.includes('data:image/png;base64,')) {
  throw new Error('외부 파일 참조가 남아 있습니다.');
}
const dir = join(__dirname, '../../dist');
const output = join(dir, '실력겜-막차원정-도감.html');
mkdirSync(dir, { recursive: true });
writeFileSync(output, html);
console.log(output);
