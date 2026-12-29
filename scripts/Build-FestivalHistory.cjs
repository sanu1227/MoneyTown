'use strict';

// Run manually after a push. Only the game's history is included. Earlier
// stock-market prototypes share the repository but are a separate project.
const fs = require('node:fs');
const path = require('node:path');
const { execFileSync } = require('node:child_process');
process.chdir(path.resolve(__dirname, '..'));

const git = (...args) => execFileSync('git', args, {
    encoding: 'utf8', windowsHide: true, maxBuffer: 32 * 1024 * 1024
}).trim();
const out = 'dist/실력겜-완료작업.html';
const mark = '실력겜 완료 목록 v1';
if (fs.existsSync(out) && (!fs.lstatSync(out).isFile() || !fs.readFileSync(out, 'utf8').includes('<!-- ' + mark + ' -->'))) {
    throw Error('확인되지 않은 파일을 덮어쓸 수 없습니다. ' + out);
}

const origin = 'b3e386b4567ed4fde21b0a148143b964764269e1';
const head = git('rev-parse', '--verify', 'origin/main^{commit}');
const range = origin + '^..' + head;
const codebase = 'https://github.com/sanu1227/MoneyTown';
const folder = 'docs/art-concepts/play/';
const portrait = 'unity/Assets/Fortune/ClosingCrew/GroupWin.png';
const font = 'unity/Assets/Resources/KoreanFont.otf';
if (git('diff', '--name-only', head, '--', folder, portrait, font)) {
    throw Error('로컬 화면 파일이 origin/main과 다릅니다. 작업 저장과 동기화 후 다시 실행하세요.');
}
const esc = s => String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const counts = (map, key) => map.set(key, (map.get(key) || 0) + 1);
const kinds = new Map(), dates = new Map(), releases = new Map();
const next = '다음 빌드';
// Visit every child before its parents. A release may live on the second
// parent of a merge. Date alone would put unrelated work from the other
// branch into that release. Carry the oldest reachable tag back per parent.
const versions = [next], included = new Map();
const lines = git('log','--date-order','--decorate=short','--decorate-refs=refs/tags/*',
    '--format=%H%x09%ct%x09%D%x09%P%x09%s',range).split('\n');
const history = lines.map(line => {
    const [sha, ts, refs, parents, ...subject] = line.split('\t');
    const title = subject.join(' ');
    const label = title.includes(': ') ? title.split(': ')[0] : '작업';
    const date = new Date(Number(ts) * 1000 + 9*3600000).toISOString().slice(0,16).replace('T',' ');
    const tag = refs.match(/tag: (v[0-9.]+(?:-preview)?)(?:,|$)/)?.[1];
    const index = tag ? versions.push(tag) - 1 : included.get(sha) ?? 0;
    const version = versions[index];
    for (const parent of parents.split(' ')) {
        if (index > (included.get(parent) ?? 0)) included.set(parent,index);
    }
    counts(kinds,label);
    counts(dates,date.slice(0,10));
    counts(releases,version);
    return {sha, date, version, label, title:title.replace(/^([^:]+): /,''), tag};
});
const latest = versions[1];
const tags = git('tag','--merged',head,'--contains',origin).split('\n').filter(t => /^v[0-9.]+(?:-preview)?$/.test(t));
if (history.length !== Number(git('rev-list','--count',range)) || history.at(-1)?.sha !== origin ||
    new Set(history.map(row => row.sha)).size !== history.length || !latest || tags.some(t => !releases.has(t))) {
    throw Error('기록 또는 버전 태그 누락. 커밋 이력과 태그를 확인하세요.');
}
const fmt = day => Number(day.slice(5,7))+'월 '+Number(day.slice(8,10))+'일';
const short = v => v.replace(/-preview$/,'');

// Show only the newest committed rendition of each screenshot, under the
// commit where that file last changed. Read only the headers of each capture.
const files = git('ls-tree','-r','--name-only',head,'--',folder).split('\n').filter(f => /\.(?:png|jpg)$/.test(f));
const images = new Set(files);
const spots = new Map(), captions = new Map(), dims = new Map();
const docs = ['README.md', ...['turns','play','expedition','clauses','broadcast','review','qa'].map(s => 'docs/fortune-'+s+'.md')];
const pattern = /(!?)\[([^\]\n]+)\]\((?:docs\/)?art-concepts\/play\/([a-zA-Z0-9_-]+\.(?:png|jpg))\)/g;
for (const doc of docs) {
    for (const [,isImage,caption,file] of git('show',head+':'+doc).matchAll(pattern)) {
        const name = folder+file, title = caption.replace(/[*_]/g,'');
        if (title.length <= 66 && title.length >= 3 && (isImage || !captions.has(name))) captions.set(name,title);
    }
}
function size(file) {
    if (!/^docs\/art-concepts\/play\/[a-zA-Z0-9_-]+\.(?:png|jpg)$/.test(file)) throw Error(file);
    const handle = fs.openSync(file,'r'), bytes = Buffer.alloc(24);
    try {
        if (fs.readSync(handle,bytes,0,24,0) !== 24) throw Error(file);
        if (file.endsWith('.jpg')) {
            // Unity's movie recorder exports JPEG. Skip metadata and tables to
            // the frame header, without reading the compressed pixels.
            if (bytes.readUInt16BE(0) !== 0xffd8) throw Error(file);
            let offset = 2;
            while (fs.readSync(handle,bytes,0,9,offset) === 9) {
                const marker = bytes.readUInt16BE(0), length = bytes.readUInt16BE(2);
                if (marker < 0xff01 || marker === 0xffda || marker === 0xffd9 || length < 2) break;
                if (marker === 0xffc0 || marker === 0xffc2) {
                    const w = bytes.readUInt16BE(7), h = bytes.readUInt16BE(5);
                    if (length < 8 || !w || !h) break;
                    return [w,h];
                }
                offset += 2+length;
            }
            throw Error('녹화 화면 크기를 읽을 수 없습니다. '+file);
        }
        if (bytes.readUInt32BE(0) !== 0x89504e47) throw Error(file);
        return [bytes.readUInt32BE(16),bytes.readUInt32BE(20)];
    } finally {
        fs.closeSync(handle);
    }
}
let commit = '';
const touched = git('log','--no-renames','--name-only','--diff-filter=AM','--format=@%H',range,'--',folder+'*.png',folder+'*.jpg');
for (const file of touched.split('\n')) {
    if (file.startsWith('@')) {
        commit = file.slice(1);
        continue;
    }
    if (!images.has(file) || dims.has(file)) continue;
    dims.set(file,size(file));
    if (!spots.has(commit)) spots.set(commit,[]);
    spots.get(commit).push(file);
}
if (dims.size !== images.size || history.filter(row => spots.has(row.sha)).length !== spots.size) {
    throw Error('게임 화면과 작업 연결 누락');
}
function gallery(sha) {
    const set = spots.get(sha);
    if (!set) return '';
    const parts = set.map((file,i) => {
        const label = esc(captions.get(file) || ('화면 '+(i+1)+' / '+set.length));
        const [w,h] = dims.get(file);
        return '<a target="_blank" rel="noreferrer" href="../'+file+'">' +
            '<img width="'+w+'" height="'+h+'" loading="lazy" decoding="async" src="../'+file+'" alt="'+label+'">' +
            '<span>'+label+'</span></a>';
    });
    return '<details><summary>게임 화면 '+set.length+'장</summary>' +
        '<template>'+parts.join('')+'</template><div class="gallery"></div></details>';
}

// Match dated entries by attribution, not by time of day. Never include the
// "next steps" bullet as a completed action. Fail before rewriting the index
// if a heading or a record belongs to an unexpected commit.
const books = new Map(history.map(item => [item.sha,[]]));
let bound = '', section = '', sections = 0;
for (const line of git('blame','--porcelain',head,'--','docs/development-log.md').split(/\r?\n/)) {
    if (/^[a-f0-9]{40} /.test(line)) {
        bound = line.slice(0,40);
        continue;
    }
    const book = books.get(bound);
    if (!line.startsWith('\t') || !book) continue;
    const sentence = line.slice(1).trim();
    if (!sentence) continue;
    if (sentence.startsWith('## ')) {
        section = bound;
        sections++;
        const title = sentence.replace(/^##\s+\d{4}-\d\d-\d\d\s+KST\s*[·—-]?\s*/,'').replace(/^## /,'');
        book.push({title, points:[]});
    } else {
        if (section !== bound || !sentence.startsWith('- ')) throw Error('기록 위치 확인 필요 '+bound);
        if (!sentence.startsWith('- 다음')) book.at(-1).points.push(sentence.slice(2));
    }
}
function rawRecord(sha) {
    const items = books.get(sha), chunks = [];
    if (!items.length) throw Error('개발 기록 없음 '+sha);
    for (const {title,points} of items) {
        if (!points.length) throw Error('기록 내용 없음 '+sha);
        if (items.length > 1) chunks.push('<h3>'+esc(title)+'</h3>');
        for (const point of points) {
            const match = point.match(/^(목표|변경|결정|검증)\.\s+/) ||
                point.match(/^([^:.—]{1,15})(?::\s| — | · )/);
            const label = match ? match[1] : '기록';
            const body = (match ? point.slice(match[0].length) : point).replace(/\[([^\]]+)\]\([^)\r\n]+\)/g,'$1');
            const note = esc(body).replace(/`([^`]+)`/g,'<code>$1</code>');
            chunks.push('<div class="line"><strong>'+esc(label)+'</strong><p>'+note+'</p></div>');
        }
    }
    return '<div class="record" id="task-'+sha+'" hidden>'+chunks.join('')+'</div>';
}

const items = history.map(({sha,date,version,label,title,tag}) => {
    const time = date.slice(5,10).replace('-','.')+' <small>'+date.slice(11)+'</small>';
    return '<li data-v="'+esc(version)+'" data-date="'+date.slice(0,10)+'" data-k="'+esc(label)+'">' +
        '<time datetime="'+date.replace(' ','T')+'+09:00">'+time+'</time><span class="kind">'+esc(label)+'</span>' +
        '<button type="button" class="topic" aria-expanded="false" aria-controls="task-'+sha+'">'+esc(title)+'</button>' +
        '<span class="ver">'+(tag?'<b>':'')+esc(short(version))+(tag?'</b>':'')+'</span>' +
        '<a href="'+codebase+'/commit/'+sha+'" target="_blank" rel="noreferrer" aria-label="GitHub에서 '+
        sha.slice(0,7)+' 열기">'+sha.slice(0,7)+'</a>'+rawRecord(sha)+gallery(sha)+'</li>';
}).join('\n');
const opts=(map,show=k=>k)=>[...map].map(([k,v])=>'<option value="'+esc(k)+'">'+esc(show(k))+' ('+v+')</option>').join('');
const day=history[0].date.slice(0,10);

// Existing local gameplay clips only. The output stays in dist alongside
// them, and the browser opens a single file after the user picks a video.
const clipTitles = {
    Gameplay:'플레이', Play:'플레이', Combat:'전투', Court:'경기장', Story:'도입부',
    Expedition:'막차 원정', Streets:'일반전', Turns:'턴제 전투', Gold:'금박표',
    Rides:'구역 장치', Signals:'특집 방송', Clauses:'약관', Final:'최종 촬영본',
    Opening:'첫 경기', Comeback:'역전 한 방', Crew:'폐장조의 결승전',
    Banter:'건우의 허세와 오발 · 한 방 컷이라며?',
    HeavyHits:'강타와 착지 · 네 동작과 여섯 합동기',
    Compare:'0.91과 0.92 비교 · 공격과 피격 동작 확대',
    Duets:'네 동작과 여섯 합동기',
    Fireworks:'네 무기의 타격 · 합동기와 마지막 한 방',
    Replay:'건우의 오발과 시후의 나눔 · 실제 전투와 느린 재생',
    ReviewBefore:'회복 경로 수정 전 · 건우의 오발과 시후의 나눔',
    Counter:'친구의 반격 · 1배, 1.5배, 2배', Reaction:'반격 연출 수정 전 · 세 가지 속도', Turn:'한 턴의 진행',
    Pace:'배속별 타격 비교', 'Pace-KO':'배속별 타격 비교 · 한국어 자막',
    Gesture:'네 직원의 네 가지 타격', 'Gesture-KO':'네 직원의 네 가지 타격 · 한국어 자막'
};
// Standalone comparisons have no release number. Only list the finished
// comparisons, not arbitrary renders dropped into the same directory.
const comparisons = new Map([
    ['Street-Replies','해나의 옆걸음과 시후의 두 발차기'],
    ['Street-Entries','일반전의 열쇠와 난입, 꼬리표와 회복'],
    ['Duet-Landings','합동기 오발과 직원별 착지'],
    ['Splash','한 번에 여러 마리 맞히기'],
    ['Rulings','칼퇴 승인 · 단체 해고 · 시간 초과'],
    ['Return-Compare','상대 · 동료 · 자신에게 돌아온 공격']
]);
const clips = [];
if (fs.existsSync('dist')) {
    for (const file of fs.readdirSync('dist',{withFileTypes:true})) {
        if (!file.isFile()) continue;
        if (file.name === '실력겜-금박표-0.20.0.mp4') {
            clips.push({file:file.name, version:'0.20.0', name:'금박표 · 한글 파일명'});
            continue;
        }
        const demo = /^Sillyeok-(.+?)(-KO)?\.mp4$/.exec(file.name);
        if (demo && comparisons.has(demo[1])) {
            const caption = demo[2] ? ' · 한국어 자막' : '';
            clips.push({file:file.name, version:'', compare:demo[1], name:comparisons.get(demo[1])+caption});
            continue;
        }
        const match = file.name.match(/^Sillyeok-PC-(?:(\d+\.\d+\.\d+)-)?([A-Za-z0-9-]+)\.mp4$/);
        if (!match) continue;
        const name = Object.hasOwn(clipTitles,match[2]) ? clipTitles[match[2]] : match[2];
        clips.push({file:file.name, version:match[1] || '', name});
    }
}
const recent = [...comparisons.keys()];
const latestClip = clips.reduce((v,c) => c.version.localeCompare(v,'en',{numeric:true})>0 ? c.version : v,'');
const order = c => c.version && c.version===latestClip ? -1 : c.compare ? recent.indexOf(c.compare) : recent.length;
const captioned = c => Number(c.file.endsWith('-KO.mp4'));
clips.sort((a,b) => order(a)-order(b) || b.version.localeCompare(a.version,'en',{numeric:true}) ||
    captioned(b)-captioned(a) || a.file.localeCompare(b.file,'en'));
// Keep captions local. Some browsers can play H.264 but cannot display
// the subtitle stream inside an MP4. Our SRT files use plain-text cues.
function movieCaptions(file) {
    // Explicit KO exports start with subtitles on. For an ordinary movie
    // only attach a matching optional guide, leaving the HUD clear by default.
    const ko = file.endsWith('-KO.mp4');
    const pathToText = path.join('docs','preview',ko ? file.replace(/-KO\.mp4$/,'.ko.srt')
        : file.replace(/\.mp4$/,'.guide.ko.vtt'));
    if (!fs.existsSync(pathToText)) return '';
    const text = fs.readFileSync(pathToText,'utf8').trim().replace(/\r\n?/g,'\n');
    const cues = ko ? 'WEBVTT\n\n'+text.replace(/^(\d\d:\d\d:\d\d),(\d{3} --> \d\d:\d\d:\d\d),(\d{3})$/gm,'$1.$2.$3') : text;
    // A guide may use "mm:ss.s  title" cue IDs for edit points.
    // A spoken caption can enter later than the first frame of its cut.
    const cuts = [...cues.matchAll(/^(\d\d):([0-5]\d\.\d)  [^\n]+\n(?=\d\d:\d\d:\d\d\.\d\d\d --> )/gm)]
        .map(([line,minutes,seconds]) => [Number(minutes)*60+Number(seconds),line.trim()]);
    const jumps = cuts.length ? ' data-cuts="'+esc(JSON.stringify(cuts))+'"' : '';
    return jumps+' data-captions="data:text/vtt;charset=utf-8,'+encodeURIComponent(cues+'\n\n')+'"';
}
const movies = clips.map(({file,version,name,compare}) => {
    const track = movieCaptions(file);
    const label = compare?'전투 비교':version?'v'+version:'버전 미표기';
    const guide = track && !file.endsWith('-KO.mp4') ? ' · 설명 자막' : '';
    return '<option value="'+encodeURIComponent(file)+'"'+track+'>'+label+' · '+esc(name)+guide+'</option>';
}).join('');
const html=`<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<!-- ${mark} --><title>실력겜 · 완료한 작업</title>
<style>
html{scroll-padding:60px 0 75px}
@font-face{font-family:Park;src:url("../${font}");font-display:swap}
*{box-sizing:border-box}body{margin:0;background:#fffefa;color:#141630;font:16px/1.52 "Malgun Gothic",sans-serif;word-break:keep-all;overflow-wrap:anywhere}
section,.inside{width:min(1200px,94%);margin:auto}
header{background:#19193c;color:#fff7db;border-bottom:6px solid #ffdc36}
.inside{position:relative;display:flex;gap:24px;align-items:flex-end;justify-content:space-between}
.brand{font:23px Park,"Malgun Gothic",sans-serif;display:inline-block;transform:skew(-10deg);background:#ffdb36;padding:2px 21px;color:#15152f}
h1{font:clamp(30px,4vw,50px)/1.2 Park,"Malgun Gothic",sans-serif;letter-spacing:-1px;margin:10px 0 4px}
header p{color:#cfd4ff;margin:0 0 21px;font-size:14px}.lead{padding-top:23px;flex-shrink:0}
.four{display:flex;justify-content:flex-end;align-self:flex-end;width:min(54%,580px);background:radial-gradient(#383869 1.5px,transparent 1.8px) 0 0/11px 11px}
.four i{display:block;background-size:200% 200%;aspect-ratio:1;flex:1;background-image:url("../${portrait}")}
.four i:nth-child(2){background-position:100% 0}.four i:nth-child(3){background-position:0 100%}.four i:last-child{background-position:100% 100%}
.overview{display:flex;align-items:center;gap:12px 32px;justify-content:space-between;padding:19px 0 14px;flex-wrap:wrap}
.overview p{margin:0;font-size:15px}strong{font-weight:800}a{color:#1952a8;text-decoration-thickness:1px;text-underline-offset:3px}
nav{display:flex;flex-wrap:wrap;gap:8px;align-items:center;padding-bottom:13px}
button,select,input{font:inherit;font-size:15px;border:1.6px solid #b8bdce;background:white;color:inherit;min-height:44px;padding:8px 12px;border-radius:6px;min-width:0}
button,select{cursor:pointer}input{flex:1 1 245px}select{max-width:100%}input:focus,select:focus,button:focus-visible,a:focus-visible{outline:3px solid #008485;outline-offset:2px}
button{color:white;background:#252454;border-color:#252454;font-weight:700}
button:hover{background:#3c3984}
.summary{display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px 15px;padding-bottom:12px}
.summary p{margin:0;color:#494e6c;font-size:14px}output{font:bold 18px "Malgun Gothic",sans-serif}
ul{margin:0;padding:0;list-style:none}li,.labels{display:grid;grid-template-columns:104px 96px minmax(100px,1fr) 108px 76px;align-items:center;column-gap:12px;padding:13px 14px}
.labels{background:#20224b;color:white;position:sticky;top:0;z-index:1;font:16px Park,"Malgun Gothic",sans-serif;padding-block:10px}
li{border-bottom:1px solid #d7d9e5}li:nth-child(even){background:#f3f6fc}li:hover{background:#fff3ca}
.kind{font:17px Park,"Malgun Gothic",sans-serif;color:#343679}
[data-k="전투"] .kind,[data-k="타격"] .kind{color:#b32c33}
[data-k="멀티"] .kind,[data-k="UI"] .kind,[data-k="원정"] .kind{color:#006b62}
li>a,time,.ver{font-variant-numeric:tabular-nums;font-size:14px}
li>a{font-weight:600}time,.ver{color:#4a5371}time small{font-size:13px;margin-left:2px}
.ver b{background:#60e3dc;color:#17193b;display:inline-block;padding:2px 7px;transform:skew(-7deg)}
.topic{font-family:inherit;font-weight:700;font-size:inherit;line-height:1.48;min-height:34px;min-width:0;letter-spacing:-.34px;text-align:left;display:flex;justify-content:space-between;align-items:center;gap:10px;background:none;color:#161d43;border:0;border-radius:3px;padding:4px 1px}
.topic:hover{color:#174baf;background:transparent;text-decoration:underline;text-underline-offset:3px}
.topic:after{content:'';width:8px;height:8px;border-bottom:2px solid currentColor;border-right:2px solid currentColor;transform:rotate(45deg);margin:-4px 8px 0 0;flex:none}
.topic[aria-expanded=true]{color:#1a50a2}
.topic[aria-expanded=true]:after{transform:rotate(225deg);margin-top:5px}
.record{grid-column:3/-1;margin:9px 0 8px;border-top:2px solid #8790bb;padding:6px 0 4px;min-width:0;overflow-wrap:anywhere;word-break:keep-all}
.line{display:grid;grid-template-columns:76px minmax(0,1fr);align-items:baseline;gap:12px;padding:7px 0;line-height:1.62;font-size:15px}
.line p{margin:0;white-space:pre-line}.line strong{font-size:14px;color:#3c4c79}
.line code{color:#213e7a;overflow-wrap:anywhere;font:14px Consolas,monospace;word-break:break-all}
.record h3{font-size:16px;margin:10px 0 0}
li:has(.record:not([hidden])){background:#ecf3ff}
@media(max-width:835px){.record{grid-column:1/-1}.line{grid-template-columns:60px minmax(0,1fr)}}
@media(max-width:640px){.topic{padding-block:6px}.line{display:block}.record{margin-top:2px}.line strong{display:block;margin-bottom:3px}.line p{font-size:14px}}
footer{padding:16px 0 65px;color:#555b79;font-size:14px}
[hidden]{display:none!important}#empty{padding:32px 0}#top{position:fixed;bottom:16px;right:14px;background:#ffdb36;border:2px solid #19193c;color:#19193c;min-width:84px}
@media(max-width:835px){li,.labels{grid-template-columns:96px 72px minmax(100px,1fr) 76px 64px;column-gap:9px;padding-inline:9px}.topic{font-size:15px}.inside{gap:8px}.four{max-width:46%}.lead{flex-shrink:1}nav select{flex:1}nav input{flex-basis:100%}}
@media(max-width:640px){.inside{display:block}.lead{padding-top:14px}.brand{font-size:17px}h1{margin-top:8px}header p{font-size:13px;margin-bottom:6px}.four{max-width:96%;width:335px;margin:auto}
.overview{padding:14px 0}.overview p{font-size:14px}nav{gap:7px}nav select{flex:1 1 46%;font-size:14px;padding:6px}
nav button{flex:1 1 44%;font-size:14px;padding-inline:4px}.labels{display:none}ul{border-top:3px solid #20224b}
li{display:grid;grid-template-columns:auto auto 1fr auto;row-gap:5px;padding:12px 8px;column-gap:10px}
.kind{grid-area:1/1;font-size:15px}time{grid-area:1/2}.topic{grid-area:2/1/3/5;font-size:16px}.ver{grid-area:1/3;text-align:right;padding-right:4px}li>a{grid-area:1/4}time,time small,.ver,li a{font-size:12px}}
details{grid-column:3/-1;padding:5px 0 0}
summary{font-size:14px;font-weight:bold;color:#13605d;cursor:pointer;width:fit-content;padding:3px 10px 4px;border-radius:4px;background:#d8f7ef}
summary:hover,details[open] summary{background:#194759;color:#fff}summary:focus-visible{outline:3px solid #008485;outline-offset:2px}
.gallery:empty{display:none}.gallery{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(322px,100%),1fr));gap:15px;margin:12px 0 6px}
.gallery a{display:block;color:#20224b;text-decoration:none;background:#fff;border:1px solid #c5cbe2;border-radius:5px;min-width:0}
.gallery a:hover{border-color:#1952a8;color:#1952a8}
.gallery img{display:block;width:100%;height:auto}.gallery span{display:block;padding:7px 10px;font-size:14px}
.gallery a:only-child{max-width:780px}.summary label{cursor:pointer;display:flex;gap:8px;align-items:center;font-weight:bold;font-size:14px}
#shots{flex:none;width:18px;height:18px;min-height:0;margin:0;accent-color:#15665f}
@media(max-width:835px){details{grid-column:1/-1}}
@media(max-width:640px){details{padding-top:2px}summary{padding:6px 9px}.gallery{gap:8px;margin-top:8px}}
.shortcuts{display:flex;gap:16px;align-items:center;flex-wrap:wrap}
#watch{background:#00665d;border-color:#00665d;display:flex;gap:8px;align-items:center;font-weight:bold}
#watch:before{content:"";border:6px solid transparent;border-left:10px solid currentColor;border-right:none}
#watch:hover{background:#004b45}
dialog{border:0;background:#19193c;color:#fff;max-width:94vw;width:min(1024px,94vw);max-height:94vh;padding:18px;border-radius:10px}
dialog::backdrop{background:#0d0e27bd}
dialog header,dialog footer{display:flex;gap:12px;align-items:center;justify-content:space-between;flex-wrap:wrap;padding:0;color:#eef;border:none}
dialog h2{margin:0;font:23px Park,"Malgun Gothic",sans-serif}
dialog button{color:#161634;background:#ffdb36;border-color:#ffdb36}dialog button:hover{background:#fbefae}
dialog select{background:white;color:#20224b;max-width:100%;min-width:0;flex:auto;padding:7px}
dialog video{display:block;width:100%;aspect-ratio:16/9;max-height:min(62vh,555px);margin:14px 0;background:#080815}
dialog a{color:#7ef3e4;font-weight:bold}
#scene{flex:0 1 320px;font:inherit}#scene[hidden]{display:none}
@media(max-width:640px){.shortcuts{width:100%;justify-content:space-between;gap:6px;font-size:14px}
#watch{font-size:14px;padding-inline:9px}dialog{padding:12px}dialog h2{font-size:20px}dialog select{order:3;width:100%}}
@media print{nav,.four,#top,#watch,dialog{display:none}li{break-inside:avoid}.labels{position:static}a{color:inherit}}
</style></head>
<body><header id="start"><div class="inside"><div class="lead"><span class="brand">실력겜</span>
<h1>완료한 작업 ${history.length}건</h1><p>${history.at(-1).date.slice(0,4)}년 ${fmt(history.at(-1).date)} 첫 기획부터 ${fmt(day)} ${history[0].date.slice(11)}까지 · 한국 시간</p></div>
<div class="four" aria-hidden="true"><i></i><i></i><i></i><i></i></div></div></header><main><section>
<div class="overview"><p><strong>최근 빌드 ${short(latest)}</strong> ${releases.has('다음 빌드') ? '이후 저장한 작업 '+releases.get('다음 빌드')+'건은 ‘다음 빌드’에서 볼 수 있어.' : '까지의 작업을 모두 담았어.'}</p>
<div class="shortcuts"><button id="watch" aria-haspopup="dialog" ${clips.length?"":"hidden"}>플레이 영상 ${clips.length}편</button>
<a target="_blank" rel="noreferrer" href="${codebase}/tree/${head}">GitHub에서 코드 보기</a></div></div>
<nav aria-label="완료한 작업 찾기">
<input type="search" id="search" placeholder="작업명, 상세 기록, 버전 검색" aria-label="작업 검색">
<select id="date" aria-label="날짜"><option value="">날짜 전체</option>${opts(dates,fmt)}</select>
<select id="build" aria-label="처음 포함된 버전"><option value="">버전 전체</option>${opts(releases,short)}</select>
<select id="kind" aria-label="분류"><option value="">분류 전체</option>${opts(new Map([...kinds].sort((a,b)=>b[1]-a[1])))}</select>
<button id="reset">초기화</button></nav>
<div class="summary"><output aria-live="polite" id="count">${history.length}건</output><label><input type="checkbox" id="shots">게임 화면 있는 작업만 (${spots.size}건)</label><p>한 줄이 커밋 하나야. 제목을 누르면 당시 작업과 검사 결과가 보여.</p></div>
<div class="labels"><span>저장 시각</span><span>분류</span><span>완료한 작업</span><span>첫 버전</span><span>커밋</span></div>
<ul id="tasks">${items}</ul><p id="empty" hidden>조건에 맞는 작업이 없어. 검색어를 줄이거나 초기화를 눌러 봐.</p>
<footer>처음 기획한 날부터 문서 정리와 검증까지 담았어. 각 작업에서 당시의 다음 계획은 뺐어. 게임 화면 ${images.size}장은 각 파일이 마지막으로 바뀐 작업에 연결했어. 사진을 누르면 원본 크기로 열려. 버전은 각 커밋을 처음 포함한 태그 기준이야. 과거 설정은 이후 바뀌었을 수 있어. 커밋 번호를 누르면 GitHub에서 변경 내용을 볼 수 있어.</footer></section></main>
<dialog id="theatre" aria-labelledby="filmTitle">
    <header><h2 id="filmTitle">플레이 영상</h2>
        <select id="movie" aria-label="버전과 영상 선택" autofocus>${movies}</select>
        <button type="button" id="closeMovie">닫기</button>
    </header>
    <video id="screen" controls preload="metadata" playsinline aria-label="선택한 게임 영상"></video>
    <footer><span id="duration" role="status"></span>
        <select id="scene" aria-label="장면 바로 가기" hidden></select>
        <a id="source" target="_blank" rel="noreferrer">원본 영상 열기</a></footer>
</dialog>
<button id="top" hidden>맨 위로</button>
<script>
const by = id => document.getElementById(id);
const theatre = by('theatre'), movie = by('movie'), video = by('screen'), duration = by('duration');
const scene = by('scene');
function openMovie() {
    video.pause();
    video.replaceChildren();
    duration.textContent = '영상을 여는 중';
    video.src = by('source').href = movie.value;
    const { captions:src, cuts } = movie.selectedOptions[0].dataset;
    scene.disabled = true;
    scene.replaceChildren(new Option('장면 바로 가기',''));
    for (const [start, title] of JSON.parse(cuts || '[]')) scene.add(new Option(title, start));
    scene.hidden = scene.options.length === 1;
    if (src) {
        const track = document.createElement('track');
        const on = movie.value.endsWith('-KO.mp4');
        Object.assign(track,{kind:'subtitles',label:on?'한국어':'장면 설명 (한국어)',srclang:'ko',default:on,src});
        video.append(track);
    }
}
by('watch').onclick = () => {
    theatre.showModal();
    openMovie();
};
movie.onchange = openMovie;
scene.onchange = () => {
    if (!scene.value || scene.disabled) return;
    const start = Number(scene.value), source = video.src;
    scene.value = '';
    if (!(start >= 0 && start < video.duration)) return;
    video.currentTime = start;
    video.play().catch(() => {
        if (theatre.open && video.src === source && video.paused) duration.textContent = '재생 버튼을 눌러 봐.';
    });
};
video.onloadedmetadata = () => {
    scene.disabled = false;
    const secs = Math.round(video.duration*10)/10;
    duration.textContent = (secs<60 ? '' : Math.floor(secs/60)+'분 ') + (Math.round(secs%60*10)/10)+'초    ·    ' +
        video.videoWidth+' × '+video.videoHeight;
};
video.onerror = () => {
    scene.disabled = true;
    if (theatre.open) duration.textContent = '영상이 재생되지 않으면 원본을 열어 봐.';
};
by('closeMovie').onclick = () => theatre.close();
theatre.addEventListener('close',() => {
    if (theatre.open) return;
    video.pause();
    video.replaceChildren();
    video.removeAttribute('src');
    video.load();
});
const search = by('search'), date = by('date'), build = by('build'), kind = by('kind'), shots = by('shots');
const rows = Array.from(by('tasks').children, li => {
    const data = li.dataset, hash = li.querySelector('a').href.split('/').pop();
    const button = li.querySelector('.topic'), gallery = li.querySelector('details');
    const text = [li.textContent,data.date,data.v,hash].join(' ').normalize('NFC').toLowerCase();
    const record = by(button.getAttribute('aria-controls'));
    function expand(show) {
        button.setAttribute('aria-expanded',String(show));
        record.hidden = !show;
    }
    function collapse() {
        if (gallery?.open) gallery.open = false;
        if (!record.hidden) expand(false);
    }
    button.addEventListener('click',() => expand(record.hidden));
    li.addEventListener('keydown',event => {
        if (event.key !== 'Escape') return;
        if (gallery?.open) {
            gallery.open = false;
            gallery.querySelector('summary').focus();
        } else if (!record.hidden) {
            expand(false);
            button.focus();
        }
    });
    if (gallery) gallery.addEventListener('toggle',() => {
        const holder = gallery.querySelector('.gallery');
        if (gallery.open) holder.replaceChildren(gallery.querySelector('template').content.cloneNode(true));
        else holder.replaceChildren();
    });
    return {li, data, text, gallery, collapse};
});

function filter() {
    const words = search.value.trim().normalize('NFC').toLowerCase().split(/\\s+/);
    let count = 0;
    for (const {li, data, text, gallery, collapse} of rows) {
        const match = (!shots.checked || gallery) && (!date.value || date.value === data.date)
            && (!build.value || build.value === data.v) && (!kind.value || kind.value === data.k)
            && words.every(word => text.includes(word));
        li.hidden = !match;
        if (match) count++;
        else collapse();
    }
    by('count').textContent = count+'건';
    by('empty').hidden = count !== 0;
}
for (const el of [search,date,build,kind,shots]) el.addEventListener('input',filter);
by('reset').onclick = () => {
    for (const row of rows) row.collapse();
    shots.checked = false;
    search.value = date.value = build.value = kind.value = '';
    filter();
    search.focus();
};
by('top').onclick = () => {
    window.scrollTo(0,0);
    search.focus({preventScroll:true});
};
window.addEventListener('scroll',() => by('top').hidden = scrollY < 580,{passive:true});
filter();
</script></body></html>`;
fs.mkdirSync(path.dirname(out), {recursive:true});
fs.writeFileSync(out,html,'utf8');
console.log({out, rows:history.length, sections, screenshots:images.size, withScreens:spots.size, clips:clips.length,
    first:history.at(-1).sha.slice(0,7), last:head.slice(0,7), builds:tags.length,
    newSinceTag:releases.get(next) || 0, bytes:fs.statSync(out).size});
