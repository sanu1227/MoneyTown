'use strict';

// node docs/fortune-guide/check.cjs
// 도감 데이터와 추첨 규칙만 검산한다. 전투 엔진은 이 문서에 포함하지 않는다.
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const { join } = require('node:path');
const { runInNewContext } = require('node:vm');

const sources = ['parts', 'builds', 'stages', 'signs', 'tickets', 'rules'].map(f =>
  readFileSync(join(__dirname, f + '.js'), 'utf8')).join('\n');
const {
  families, familyNames, combinations, examples, sections, streetGoals, streetFloors, rivalSigns, slots, catalog,
  drawBuild, drawNights, drawFamily, drawGift, describe, tagWeight, expectedGear,
  expectedForm, giftOptions, rewards, turnTickets, ticketAt, drawTicket, blackStub, goldStub, signalStub, clauseStub, showSchedule, waiverSchedule, contract, measuredWins, measuredTenths, surveyTime, bandRoster, bandCase, laneAt, boarding, rideDraw, mixAt, mixRecipe, gearRoll, clothesOutlook, handoff, tapeFor, tapeForecast, maskStub, visitorStub, habitParts, habitForecast, detourAt, streetAt, paradeScene, dartScore, boothScene, secretMenu, secretChances, tieRibbon, dishAt, transferDraw, lastWeaponChance, transferFace, tandemFace, tandemPreview, bonusAt, outfitBill, bonusPreview, rescueAt, rescuePreview, drinkAt, drinkPreview, dodgeAt, dodgePreview, kickAt, kickPreview, repairAt, repairPreview, repairRate, charmAt, charmPreview
} = runInNewContext(sources + `
  ({families, familyNames, combinations, examples, sections, streetGoals, streetFloors, rivalSigns, slots, catalog,
    drawBuild, drawNights, drawFamily, drawGift, describe, tagWeight, expectedGear,
    expectedForm, giftOptions, rewards, turnTickets, ticketAt, drawTicket, blackStub, goldStub, signalStub, clauseStub, showSchedule, waiverSchedule, contract, measuredWins, measuredTenths, surveyTime, bandRoster, bandCase, laneAt, boarding, rideDraw, mixAt, mixRecipe, gearRoll, clothesOutlook, handoff, tapeFor, tapeForecast, maskStub, visitorStub, habitParts, habitForecast, detourAt, streetAt, paradeScene, dartScore, boothScene, secretMenu, secretChances, tieRibbon, dishAt, transferDraw, lastWeaponChance, transferFace, tandemFace, tandemPreview, bonusAt, outfitBill, bonusPreview, rescueAt, rescuePreview, drinkAt, drinkPreview, dodgeAt, dodgePreview, kickAt, kickPreview, repairAt, repairPreview, repairRate, charmAt, charmPreview})`);

function distinct(list, n) {
  assert.equal(list.length, n);
  assert.equal(new Set(list).size, n);
}

function near(actual, expected, tolerance = 1e-10) {
  assert.ok(Math.abs(actual - expected) <= tolerance, actual + ' vs ' + expected);
}

{
  const dishes = turnTickets.menu;
  const skills = catalog.filter(p => p.type === '스킬');
  distinct(dishes.names, 48);
  distinct(dishes.effects, 48);
  distinct(skills, 48);
  let pairs = 0;
  for (const first of skills) for (const second of skills) {
    const choice = secretMenu(first, second);
    if (first.family !== second.family || first === second) {
      assert.equal(choice, null);
      continue;
    }
    const index = dishes.pairs.findIndex(indices =>
      indices.includes(catalog.indexOf(first)) && indices.includes(catalog.indexOf(second)));
    assert.equal(choice.id, index);
    assert.equal(choice.name, dishes.names[index]);
    assert.equal(choice.effect, dishes.effects[index]);
    assert.equal(dishAt(index).family, first.family);
    pairs++;
  }
  assert.equal(pairs, 96);
  assert.equal(secretMenu(skills[0], catalog[0]), null);
  assert.equal(secretMenu({ ...skills[0] }, skills[1]), null);
  for (const id of [-1, 48, 1.5]) assert.throws(() => dishAt(id), /menu index/);
  for (const deck of examples) {
    const model = describe(deck);
    assert.equal(model.menu?.id, secretMenu(...model.skills)?.id);
    assert.throws(() => secretChances(deck, model.weapon), /first skill/);
    let total = 0;
    for (const first of skills) {
      const options = secretChances(deck, first);
      distinct(options.map(x => x.second), 2);
      const weight = first.family === model.innate.family ? 50 : first.family === deck.support ? 30 : 10 / 7;
      for (const { dish, second, rate } of options) {
        assert.notEqual(second, first);
        assert.equal(dish.id, secretMenu(first, second).id);
        near(rate, weight / 2);
        total += weight / 300 * rate / 100;
      }
    }
    near(total, 12 / 35);
  }
  console.log('48 menus, 96 ordered pairs, 12/35 before drawing, 2 candidates after drawing');
}

const pins = turnTickets.habit;
distinct(pins.names, 24);
distinct(pins.first, 6);
assert.equal(pins.steps.join(','), '3,11,16');
for (const deck of examples) {
  const parts = describe(deck).parts.slice(4, 7);
  assert.equal(habitParts(describe(deck)).join(','), parts.map(p =>
    turnTickets.work.group[familyNames.indexOf(p.family)]).join(','));
}
let combinationsChecked = 0;
for (let code = 0; code < 24; code++) for (let power = 0; power < 4; power++) for (let luck = 0; luck < 4; luck++) {
  for (const key of [3, 7, 10, 11, 12, 15, 16, 23]) for (const [first, low, charge] of [[1, false, 0],[4, true, 3],[80, true, 5]]) {
    const all = habitForecast(code, power, luck, key, first, low, charge);
    const index = code >> 2;
    const basic = code % 4 < 2 ? ['적','같은 동료','나'][index%3] : (index%3 ? '적' : '다음 자리 동료');
    const mag = key < 11 ? 3 : [Math.floor(key / 4) + 2,low ? 7 : 3,Math.min(8, first + 1),charge + 2][power];
    const signed = ((index < 3) !== (code % 2 === 1)) ? -mag : mag;
    assert.equal(all.reduce((a,b)=>a+b.chance,0), 100);
    assert.equal(all.map(v=>v.faces).join(','), key < 16 ? '256' : ['192,48,16','240,8,8','128,96,32','191,64,1'][luck]);
    for (const [i,row] of all.entries()) {
      assert.equal(row.amount, signed * (i === 2 ? [3,2,4,10][luck] : i ? -1 : 1));
      assert.equal(row.target, basic);
      assert.equal(row.good, (basic === '적') === (row.amount < 0));
    }
    combinationsChecked++;
  }
}
assert.equal(combinationsChecked,9216);
assert.equal(habitForecast(11, 3, 3, 20, 6, false, 1)[2].amount, 30);
for (const args of [[24,0,0,3,1,false,0],[1,-1,0,3,1,false,1],[0,0,4,3,1,false,0],[0,0,0,2,1,false,0],
  [0,0,0,24,1,false,1],[0,0,0,5,0,true,2],[0,0,0,5,1,1,0],[0,0,0,3,1,true,6]])
  assert.throws(() => habitForecast(...args), /직업병/);
console.log('Habit forecast OK · ' + combinationsChecked + ' cases');
distinct(turnTickets.tape.names, 16);
const tapes = familyNames.flatMap(w => familyNames.map(s => tapeFor(w, s))).filter(t => t >= 0);
assert.equal(tapes.length, 224);
assert.equal(new Set(tapes).size, 16);
assert.equal(tapeFor('?', '??'), -1);
for (const [w, s] of combinations) assert.equal(tapeFor(w, s), -1);
for (let code = 0; code < 16; ++code) {
  const part = code % 4;
  for (const ally of [true, false]) for (const low of [true, false]) {
    for (let raw = -8; raw <= 8; ++raw) {
      if (raw === 0) continue;
      const row = tapeForecast(code, raw, ally, low);
      const direction = [-1, 1, Math.sign(raw), ally ? 1 : -1][code >> 2];
      const values = [[3, -5], [low ? 5 : 2, -3], [2, -4, 8], [Math.abs(raw), -Math.abs(raw), 12]][part];
      const chances = [[75, 25], [87.5, 12.5], [50, 37.5, 12.5], [62.5, 31.25, 6.25]][part];
      assert.deepEqual(Array.from(row, r => r.chance), chances);
      near(row.reduce((sum, r) => sum + r.weight, 0), 16);
      assert.deepEqual(Array.from(row, r => r.net), values.map(n => raw + n * direction));
    }
  }
}
assert.equal(tapeForecast(7, -4, true, false)[2].net, 8);
assert.equal(tapeForecast(11, -4, false, false)[1].net, 0);
for (const args of [[-1, 2], [16, 2], [0, 0], [1, 2.5], [3, 513], [1.5, 4]]) {
  assert.throws(() => tapeForecast(...args, true, false), /테이프/);
}

for (const r of [0, 0.49999, 0.9999999]) {
  const signed = waiverSchedule(() => r);
  for (let i = 0; i < 6; i++) {
    assert.equal(signed.spare[0].length, 6 - i);
    const act = signed.next();
    assert.equal(act.title, turnTickets.clause.names[signed.rows[i]]);
    assert(!signed.spare[0].includes(signed.rows[i]));
  }
  assert.equal(signed.next(), null);
  distinct(signed.rows, 6);
  const schedule = showSchedule(() => r);
  for (let i = 0; i < 12; i++) {
    assert.equal(schedule.spare[i % 2].length, 6 - (i >> 1));
    assert.equal(schedule.next().title, turnTickets.signal.names[schedule.rows[i]]);
  }
  assert.equal(schedule.next(), null);
  for (const side of [0, 1]) distinct(schedule.rows.filter((_, i) => i % 2 === side), 6);
}
distinct(familyNames, 16);
distinct(families.map(f => f.suit), 16);
distinct(families.map(f => f.badge[0]), 16);
distinct(families.map(f => f.badge[1]), 16);
distinct(catalog.map(p => p.name), 224);
for (const f of families) {
  assert.ok(f.about && f.two && f.three);
  const counts = { 기질: 1, 무기: 2, 스킬: 3, 특성: 3, 머리: 1, 작업복: 1, 신발: 1, 궁극기: 1, 유물: 1 };
  for (const [key, count] of Object.entries(counts))
    assert.equal(catalog.filter(p => p.family === f.name && p.type === key && p.effect).length, count);
}
distinct(combinations.map(([w, s]) => w + '/' + s), 32);
distinct(combinations.map(row => row[2]), 32);
for (const tag of familyNames) {
  assert.equal(combinations.filter(([w]) => w === tag).length, 2);
  assert.equal(combinations.filter(([, s]) => s === tag).length, 2);
}
for (const [w, s, title, effect] of combinations)
  assert.ok(familyNames.includes(w) && familyNames.includes(s) && title && effect);

assert.deepEqual([...rewards.flat(2)].sort((a,b) => a-b), Array.from({length: 12}, (_, i) => i));
assert.deepEqual(Array.from(rewards, (_, i) => rewards.slice(0,i+1).flat(2).length), [4,6,8,10,11,12]);
function validate(build) {
  const view = describe(build);
  const { parts, innate, weapon, form, set, count } = view;
  distinct(build.items, 12);
  parts.forEach((part, i) => assert.equal(part.type, slots[i]));
  assert.ok(familyNames.includes(build.support) && innate.family !== build.support);
  if (innate.family !== weapon.family) assert.equal(build.support, weapon.family);
  const gifts = giftOptions(build);
  distinct(gifts, 3);
  assert.ok(gifts.includes(parts[11].name));
  assert.ok(!set || count === 2 || count === 3);
  assert.equal(Boolean(view.mix), !set);
  assert.equal(Boolean(view.bonus), count === 2);
  assert.equal(Boolean(view.rescue), count === 3);
  if (view.rescue) {
    assert.equal(view.rescue.family, parts[9].family);
    assert.equal(view.rescue.dept, turnTickets.work.group[familyNames.indexOf(weapon.family)]);
  }
  for (let known=examples.includes(build)?0:3;known<4;known++) {
    const outlook=clothesOutlook(build,known);
    assert.equal(outlook.mixed+outlook.pair+outlook.triple, outlook.total);
    if (known===0) assert.equal(Math.round(outlook.mixed/outlook.total*10000),2755);
    if (known===2) {
      const { count, probability } = expectedGear(build);
      assert.ok(Math.abs((count===3 ? outlook.triple : outlook.pair)*100/outlook.total-probability)<1e-10);
    }
    if (known===3) assert.equal(outlook.mixed, Number(!set));
  }
  const info = expectedForm(build);
  if (info.obtained) assert.equal(form, info.obtained);
  const shoe = expectedGear(build);
  assert.equal(shoe.targets.includes(parts[9].family), count === shoe.count);
  return view;
}
distinct(examples.map(b => b.title), 16);
distinct(examples.map(b => b.items[0]), 16);
for (const build of examples) {
  validate(build);
  assert.equal(build.scene.length, 3);
}

// 첫 스킬, 두 번째 스킬, 변형 안 됨, 세트 없이 이어지는 경우를 모두 보여 준다.
const views = examples.map(describe);
for (const i of [-1,0,1]) assert.ok(views.some(view => view.formIndex === i));
assert.ok(views.some(view => !view.form && !view.set));
assert.ok(views.some(view => view.form && !view.set));
assert.ok(views.some(view => !view.form && view.set));
assert.ok(views.some(view => view.form && view.count === 3));

// 기질과 무기가 같을 때도 가능한 보조 계열 15개를 모두 포함한다.
let forms = 0, both = 0, pair = 0, triple = 0, full = 0;
for (const a of familyNames) for (const w of familyNames) {
  const alternatives = w === a ? familyNames.filter(tag => tag !== a) : [w];
  const recipes = combinations.filter(([weapon]) => weapon === w).map(row => row[1]);
  for (const b of alternatives) {
    const prior = 1 / (16 * 16 * alternatives.length);
    const buckets = Array.from({ length: 70 }, (_, k) => drawFamily(a, b, () => (k + .5) / 70));
    const weights = familyNames.map(tag => {
      const n = buckets.filter(t => t === tag).length;
      assert.equal(n, tag === a ? 35 : tag === b ? 21 : 1);
      return n / 70;
    });
    const q = weights.reduce((sum, p, i) => sum + (recipes.includes(familyNames[i]) ? p : 0), 0);
    forms += prior * (1 - (1 - q) ** 2);
    both += prior * q * q;
    for (let i=0; i<16; i++) for (let j=0; j<16; j++) for (let k=0; k<16; k++) {
      const p = prior * weights[i] * weights[j] * weights[k];
      if (i === j && j === k) triple += p;
      else if (i === j || j === k || i === k) pair += p;
      full += p;
    }
    for (const friend of familyNames) {
      const tags = new Set();
      for (let k=0; k<14; k++) {
        const { bag } = drawGift(a, b, friend, () => (k + .5) / 14);
        distinct(bag,3);
        bag.forEach(item => tags.add(item));
      }
      assert.equal(tags.size,16);
    }
  }
}
near(full,1);
near(forms, 0.572142857142856);
near(both,0.1445238095238098);
near(triple,0.15204081632653058);
near(pair,0.5724489795918365);

distinct(sections.map(s => s.section), 6);
const zones = sections.flatMap(s => s.zones);
distinct(zones.map(z => z.name),30);
distinct(turnTickets.devices, zones.length);
distinct(turnTickets.names.slice(1), 12);
assert.equal(turnTickets.rules.length, 13);
for (let z = 0; z < zones.length; z++) {
  const range = Array.from({ length: 200 }, (_, k) => ticketAt(z, k + 1));
  assert.deepEqual([0,1,2,3,4,5,6,7,8,9,10,11].map(c => range.filter(t => t.color === c).length), [4,4,4,20,20,132,1,1,1,1,6,6]);
  for (const t of range) {
    assert.ok(t.title && t.rule && t.kind);
    assert.equal(t.rate, t.color === 9 ? 0.0000006 : t.color === 8 ? 0.000006 : t.color === 7 ? 0.00004 : t.color === 5 ? 67.4999534 : range.filter(b => b.title === t.title && b.kind === t.kind).length / 2);
  }
  assert.equal(range[12].rule, turnTickets.faces[2 * Math.floor(z / 5)]);
  assert.equal(range[51].rule, turnTickets.faces[2 * Math.floor(z / 5) + 1]);
}
for (const i of [-1, 0, 201, 6.1]) assert.throws(() => ticketAt(0,i));
for (const i of [-1, 12, 1.1]) assert.throws(() => blackStub(i));
for (const i of [-1, 4, 1.1]) assert.throws(() => goldStub(i));
for (const i of [-1, 6, 1.1]) assert.throws(() => signalStub(i));
for (const i of [-1, 6, 1.1]) assert.throws(() => clauseStub(i));
for (const i of [-1, 1000000000, 1.1]) assert.throws(() => drawTicket(0,i));
const costumes = Array(150).fill(0);
for (const i of [-1,150,.01]) assert.throws(()=>maskStub(i),/costume/);
distinct(turnTickets.masks.names,30);
distinct(turnTickets.masks.skills,30);
const visits = Array(24).fill(0);
distinct(turnTickets.visitors.names,24);
distinct(turnTickets.visitors.people,6);
for (const i of [-1,24,0.1]) assert.throws(()=>visitorStub(i),/visitor/);
const shows = Array(6).fill(0), clauses = Array(6).fill(0);
const gilt = [0,0,0,0], faces = Array(12).fill(0), stubs = Array(201).fill(0);
for (let i = 0; i < 10000000; i++) {
  const t = drawTicket(0, i);
  stubs[t.number]++;
  if (t.color === 11) costumes[5 * t.suit + t.fit]++;
  else if (t.color === 10) visits[(t.number - 191) * 4 + t.suffix.charCodeAt(0) - 65]++;
  else if (t.suffix) (t.number === 197 ? clauses : t.number === 198 ? shows : t.number === 199 ? gilt : faces)[t.suffix.charCodeAt(0) - 65]++;
}
for (const [i,n] of costumes.entries()) {
  const m=maskStub(i);
  assert.equal(n,[6000,3000,998,1,1][i%5]);
  assert.equal(m.rate,n/100000);
  assert.equal(m.given,n/100);
  assert.equal(m.kind,zones[Math.floor(i/5)].fights[3][0]);
  assert.equal(m.number,185+Math.floor(i/25));
  assert(m.quip && m.rule && !m.rule.includes('undefined'));
  assert.equal(drawTicket(0,990000000+Math.floor(i/5)%5*200+m.number-1).suit,m.suit);
}
for (const [i,n] of visits.entries()) {
  const v=visitorStub(i);
  assert.equal(n,[30000,15000,4500,500][i%4]);
  assert.equal(v.rate,n/100000);
  assert.equal(v.given,[60,30,9,1][i%4]);
  assert(v.quip && v.reply && v.rule && v.title);
}
assert.deepEqual(faces,[6000,6000,6000,6000,6000,6000,6000,6000,900,900,100,100]);
assert.deepEqual(gilt,[1,1,1,1]);
distinct(turnTickets.gold.names,4);
for (let i=0;i<4;i++) {
  assert.deepEqual(goldStub(i),drawTicket(0,198+i*100000));
  assert.equal(goldStub(i).rate,0.00001);
}
assert.equal(drawTicket(29,400198).rate,67.4999534);
distinct(turnTickets.signal.names,6);
assert.deepEqual(shows,[1,1,1,1,1,1]);
for (let i=0;i<500000;i++) {
  const t=drawTicket(29,197+i*200);
  if(i<6) assert.deepEqual(t,signalStub(i));
  else assert(!t.suffix && t.number===198 && t.rate===67.4999534);
}
for (let layer=1;layer<10;layer++) for (const i of [198,100198,200198,300198,400198,199,99999])
  assert.deepEqual(drawTicket(0,i),drawTicket(0,layer*10000000+i));
distinct(turnTickets.clause.names,6);
assert.deepEqual(clauses,[1,1,1,1,1,1]);
for (let i=0;i<5000000;i++) {
  const t=drawTicket(29,196+i*200);
  if(i<6) {
    assert.deepEqual(t,clauseStub(i));
    assert.equal(t.rate,0.0000001);
    assert(t.quip && !t.quip.includes('\n'));
  } else assert(!t.suffix && t.number===197 && t.rate===67.4999534);
}
for (let layer=1;layer<10;layer++) for (const i of [197, 397, 597, 797, 997, 1197, 1397, 99999999])
  assert.deepEqual(drawTicket(0,i), drawTicket(0,layer*100000000+i));
assert(stubs.slice(1).every(n=>n===50000));
distinct(turnTickets.black.names, 12);
for (const [i,f] of faces.entries()) assert.equal(blackStub(i).rate, f / 100000);
const { work, shifts } = turnTickets;
distinct(turnTickets.bands.jobs,6);
distinct(turnTickets.bands.pairs,6);
for(let z=0;z<30;z++) {
  const goal=sections[Math.floor(z/5)].zones[z%5].goals[1];
  const selected=new Set();
  for(let setup=0;setup<192;setup++) {
    const roster=bandRoster(z,setup);
    distinct(roster.map(m=>m.name),({Sweep:3,Rush:3,Waves:2,Keys:4,Burst:4})[goal]);
    assert.equal(roster.filter(m=>m.selected).length,1);
    assert.equal(roster.filter(m=>m.key).length,goal==='Keys'?2:0);
    const leader=roster.find(m=>m.selected);
    if(goal==='Keys') assert(leader.key);
    selected.add(leader.name);
  }
  assert.equal(selected.size,bandRoster(z,0).length);
}
for (let hp=1;hp<=80;hp++) {
  const counts={};
  for(let f=1;f<=256;f++) {
    const r=bandCase(f,hp);
    assert.equal(r.after, f<=192?Math.max(1,hp-20):f===256?80:hp);
    counts[r.title]=(counts[r.title]||0)+1;
  }
  assert.deepEqual(counts,{'꽝! 폭탄':192,'꽃가루 대포':63,'생일 케이크':1});
}
for(const f of [0,257,NaN,1.5]) assert.throws(()=>bandCase(f,20));
for(const z of [-1,30,2.5]) assert.throws(()=>bandRoster(z,3));
assert.throws(()=>bandRoster(1,1000000000));
assert.throws(()=>bandCase(1,0));
console.log('Armbands · 30 stations × 192 formations, 80 health values × 256 boxes');
distinct(shifts.order,6);
distinct(shifts.names,6);
assert.deepEqual(Array.from(shifts.order, i => shifts.names[i]),
  ['매우 쉬움','쉬움','보통','어려움','매우 어려움','극한']);
const playerGuide = ['../fortune-guide.html', 'guide.js', '../fortune-quick.txt', '../fortune-start.txt']
  .map(file => readFileSync(join(__dirname, file), 'utf8')).join('\n');
assert.doesNotMatch(playerGuide, /막차 원정|막차 탈출률|빠른 한판|예상 승률|예상 소요 시간|막차원정-도감/);
assert.match(playerGuide, /솔로 플레이/);
assert.match(playerGuide, /멀티 플레이/);
distinct(Array.from({length:30},(_,i) => work.schedule.slice(3*i,3*i+3).join('/')),30);
assert.ok(work.schedule.every((v,i) => !!work.jobs[v] && Math.floor(v/4)===i%3));
distinct(work.names,12);
distinct(work.skills,16);
assert.equal(measuredTenths.length,12);
for (const row of measuredTenths) {
  assert.equal(row.length,6);
  assert(row.every(n => Number.isInteger(n) && n>300 && n<20000));
}
assert.equal(surveyTime(measuredTenths[0][5]), '0:52');
assert.equal(surveyTime(measuredTenths[0][2]), '1:27');
assert.equal(measuredWins[2][2],5698);
assert.equal(surveyTime(measuredTenths[5][2]), '17:11');
assert.equal(surveyTime(measuredTenths[7][2]), '8:35');
assert.equal(surveyTime(measuredTenths[10][2]), '10:01');
assert.equal(measuredWins.length,12);
for (const [mode, row] of measuredWins.entries()) {
  assert.equal(row.length,6);
  assert(row.every(n => Number.isInteger(n) && n>0 && n<10000));
  // Guaranteed boss clauses dominate the damage modifier in waiver tours.
  if (mode < 9) assert(row.every((n,i) => !i || n < row[i-1]));
  else assert(row[0] > row[5]);
}
distinct(turnTickets.stunts.names,24);
distinct(turnTickets.stunts.local,30);
for (let zone=0;zone<30;zone++) {
  for (const build of examples) {
    const ride = boarding(zone, build), model = describe(build);
    const motor = turnTickets.stunts.motor[zone];
    const bonus = motor===4 ? 1 : model.contract.lead===motor ? 2 : 0;
    assert.equal(ride.power,2+model.contract.level+bonus);
    assert.equal(boarding(zone,build,ride.cap).power,ride.power+ride.cap);
    assert.throws(()=>boarding(zone,build,ride.cap+1),/extra/);
    const wheel = Array.from({length:8},(_, i) => rideDraw(ride.acts,i));
    assert.deepEqual(wheel,[0,0,0,0,1,1,2,3]);
    assert.equal(ride.acts.reduce((a,x)=>a+x.rate,0),100);
  }
}
assert.throws(()=>rideDraw([],8),/ride face/);
assert.throws(()=>boarding(-1,examples[0]),/zone/);
const parcel = turnTickets.carry;
distinct(parcel.names,25);
distinct(parcel.replies,25);
const recipients = new Set();
for (let zone=0; zone<25; zone++) {
  const leg = Math.floor(zone/5);
  for (const a of examples) for (const b of examples) {
    const m = describe(b), {lead} = describe(a).contract, {assist} = m.contract;
    const rank = 1 + Number(m.formIndex === 0 || (leg >= 1 && m.formIndex === 1)) +
      (leg < 1 ? 0 : leg < 3 ? Number(m.parts[7].family === m.parts[8].family) : Math.max(0, m.count - 1));
    const motor = turnTickets.stunts.motor[zone];
    const boost = motor === 4 ? 1 : motor === m.contract.lead ? 2 : 0;
    recipients.add(lead * 4 + assist);
    for (let first=0; first<4; first++) for (const heal of [false,true]) {
      const data = handoff(zone,a,b,first,heal,first,heal);
      const amount = 1+first+Number(heal)+rank+boost;
      const aim = lead===0 ? 0 : lead===1 ? 1 : lead===2 ? first : 2;
      const raw = (assist===1 || (assist===2 && heal) || (assist===3 && !heal)) ? amount : -amount;
      const bonus = leg===0 ? [aim,raw*3] : leg===1 ? [2,amount*2] : leg===2 ? [0,amount*2] : leg===3 ? [2,-amount*2] : [0,-amount*3];
      assert.equal(data.rank,rank);
      assert.equal(data.power,amount);
      assert.deepEqual(Array.from(data.acts, x=>[x.target,x.value]), [[aim,raw],[Number(aim===0),raw],[aim,-raw],bonus]);
      assert.deepEqual(Array.from(data.acts, x=>x.weight),[4,2,1,1]);
      const hits = Array.from({length:8},(_,f)=>data.acts[rideDraw(data.acts,f)]);
      assert.equal(data.favorable,hits.filter(h=>(h.target===0)===(h.value<0)).length*12.5);
    }
  }
}
assert.equal(recipients.size,16);
assert.throws(()=>handoff(25,examples[0],examples[1],1,true,0,false),/dispatch/);
assert.throws(()=>handoff(0,examples[0],examples[1],4,true,0,false),/parcel marks/);
assert.throws(()=>handoff(0,examples[0],examples[1],0,false,4,false),/first hit/);
console.log('인계품 25종 × 16×16 빌드 × 8가지 첫 타, 발송 및 개봉 검사 통과');
const combos = new Set();
for (const main of familyNames) for (const support of familyNames) if (main!==support) {
  for (let lev=1;lev<=4;lev++) {
    const effect=contract(main,support,lev);
    assert.equal(effect.amount,lev * [1,3,2,2][effect.assist]);
    combos.add(effect.name+'-'+lev);
  }
}
assert.equal(combos.size,64);
console.log('Turn checks · 10,000,000 base outcomes + 500,000 broadcast + 5,000,000 clause faces, 30 venues × 200 tickets, 12 rare, 12 black, 4 gold, 90 errands, 16 combos × 4 levels.');
distinct(zones.map(z => z.goals.join('/')), 30);
distinct(streetGoals.map(g => g[0]), 22);
for (const bad of [-1,3,1.5,NaN,false]) assert.throws(() => streetAt(zones[0], 1, bad));
for (const face of [-1,0,1.5,101,NaN]) assert.throws(() => streetAt(zones[0], face, 0));
for (const sign of [-1,0,3.5,7,NaN]) assert.throws(() => paradeScene(sign));
for (let sign=1;sign<=6;sign++) {
  const scenes=paradeScene(sign);
  assert.ok(scenes.length>=3 && scenes.every(([score,caption])=>score && caption));
}
assert.equal(paradeScene(1).at(-1)[0], '건우 · 3 / 3');
assert.equal(paradeScene(5).at(-1)[0], '3 · 3');
for (const zone of zones) {
  const bins = [0,0,0,0,0,0], booths=[0,0,0,0,0,0], parades=[0,0,0,0,0,0,0];
  for (let face = 1; face <= 100; face++) {
    const show=streetAt(zone,face,0);
    assert.equal(show.sign, [50,62,74,84,92,99,100].findIndex(end=>face<=end));
    assert.ok(show.range[0]<=face && show.range[1]>=face);
    assert.equal(show.goal[0],show.sign ? streetGoals[15+show.sign][0] : zone.goals[0]);
    if(show.sign) assert.ok(show.banner && show.goal[1] && show.goal[2]);
    parades[show.sign]++;
    const booth=detourAt(zone, face, true);
    assert.equal(booth.goal[0],booth.sign ? streetGoals[10+booth.sign][0] : zone.goals[1]);
    assert.equal(booth.sign,Math.max(0,Math.floor((face-1)/10)-4));
    assert.ok(booth.range[0] <= face && face <= booth.range[1]);
    if(booth.sign) assert.ok(booth.banner && booth.goal[1] && booth.goal[2]);
    booths[booth.sign]++;
    const card = detourAt(zone, face);
    assert.equal(card.goal[0], card.sign ? streetGoals[5+card.sign][0] : zone.goals[2]);
    assert.ok(card.range[0] <= face && face <= card.range[1]);
    assert.ok(card.banner && card.goal[1] && card.goal[2]);
    bins[card.sign]++;
  }
  assert.deepEqual(bins, [50,15,15,10,9,1]);
  assert.deepEqual(booths, [50,10,10,10,10,10]);
  assert.deepEqual(parades, [50,12,12,10,8,7,1]);
}
for(const face of [-1,0,100.5,101,NaN]) assert.throws(() => detourAt(zones[0], face, true));
for(let sign=1;sign<=5;sign++) {
  assert.ok(boothScene(sign).length>=3);
  assert.ok(boothScene(sign).every(([score,caption])=>score && caption));
}
for(let start=0;start<=6;start++) {
  let score=start, direction=1;
  for(let hit=0;hit<=256;hit++) {
    assert.equal(dartScore(start,hit),score);
    if(score===0) direction=1;
    if(score===7) direction=-1;
    score+=direction;
  }
}
assert.equal(dartScore(6,4),4);
for(const [start,damage] of [[-1,1],[7,1],[1,1.5],[1,-1]]) assert.throws(()=>dartScore(start,damage));
console.log('첫길 퍼레이드와 부스, 샛길 · 30구역 × 3길 × 100칸, 다트 점수 1,799건 확인');
for(const face of [-1,0,100.5,101,NaN]) assert.throws(() => detourAt(zones[0], face));
distinct(streetFloors.map(f => f[0]), 6);
for (const [id] of streetFloors) assert.ok(zones.some(z => z.floor === id));
for (const [id] of streetGoals.slice(0, 5)) assert.ok(zones.some(z => z.goals.includes(id)));
for (const zone of zones) {
  distinct(zone.goals, 3);
  assert.ok(streetFloors.some(f => f[0] === zone.floor));
  for (const goal of zone.goals) assert.ok(streetGoals.slice(0, 5).some(g => g[0] === goal));
}
function photo(directory, id) {
  const bytes = readFileSync(join(__dirname, directory, id + '.jpg'));
  assert.ok(bytes.length > 10000, id);
  assert.equal(bytes.readUInt16BE(0), 0xffd8, id);
  assert.equal(bytes.readUInt16BE(bytes.length - 2), 0xffd9, id);
  return bytes.toString('base64');
}
const shots = zones.flatMap((z, i) => z.fights.map((_, j) =>
  photo('screens', String(i*4+j).padStart(3,'0'))));
distinct(shots, 120);
distinct(turnTickets.stunts.names.map((_, i) => photo('strips', String(i).padStart(2,'0'))), 24);
distinct(zones.flatMap(z => z.fights.map(f => f[0])),120);
distinct(zones.flatMap(z => z.fights.map(f => f[1])),120);
distinct(zones.flatMap(z => z.fights.map(f => f[2])),120);
distinct(zones.flatMap(z => z.fights.map(f => f[3])),120);
distinct(rivalSigns.entries.map((e,id) => {
  assert.equal(e.name,zones[id >> 2].fights[id % 4][0]);
  const icon=rivalSigns.svg(id,42);
  assert(icon.startsWith('<svg ') && !/undefined|NaN/.test(icon));
  return icon;
}),120);
for (const z of zones) assert.ok(z.landmark && z.intro && z.fights.length === 4 && z.fights.every(f => f[0] && f[1]));
let routes = [''];
for (const stage of sections) {
  assert.equal(stage.zones.length, 5);
  routes = routes.flatMap(r => stage.zones.map(z => r + '/' + z.name));
}
distinct(routes,15625);

// 첫 구역 5가지와 나머지 네 곳을 섞는 모든 경우를 구간마다 검사한다.
const orders = sections.map(() => new Set());
for (let first=0; first<5; first++) for (let h=0; h<4; h++) for (let j=0; j<3; j++) for (let k=0; k<2; k++) {
  const draws = [(first+.5)/5, (h+.5)/4, (j+.5)/3, (k+.5)/2];
  let n=0;
  const nights = drawNights(() => draws[n++ % 4]);
  distinct(nights.flat(),30);
  sections.forEach((s,i) => orders[i].add(nights.map(row => row[i].name).join('/')));
}
orders.forEach(set => assert.equal(set.size,120));

let state = 1719;
function rng() {
  state = (Math.imul(1664525, state) + 1013904223) >>> 0;
  return state / 4294967296;
}
let last = [];
for (let i=0; i<500; i++) {
  const nights = drawNights(rng, last);
  distinct(nights.flat(),30);
  nights[0].forEach((z,j) => assert.notEqual(z,last[j]));
  last = nights[4];
}

const samples = 30000;
const seen = new Set(), changed = new Set(), suits = new Set();
let gotForm = 0, gotSet = 0, gotBoth = 0, guessedShoes = 0, gotShoes = 0;
for (let i=0; i<samples; i++) {
  const b = drawBuild(rng);
  const { form, set, innate } = validate(b);
  b.items.forEach(name => seen.add(name));
  if (form) { gotForm++; changed.add(form[2]); }
  if (set) { gotSet++; suits.add(set.name); }
  if (form && set) gotBoth++;
  const shoe = expectedGear(b);
  guessedShoes += shoe.probability / 100;
  if (shoe.targets.includes(describe(b).parts[9].family)) gotShoes++;
  assert.equal(tagWeight(b,innate.family),50);
}
assert.equal(seen.size,224);
assert.equal(changed.size,32);
assert.equal(suits.size,16);
near(gotForm/samples,forms,.015);
near(gotSet/samples,pair+triple,.015);
near(gotBoth/samples,forms*(pair+triple),.015);
near(gotShoes/samples, guessedShoes/samples,.015);
const pct = v => (100*v).toFixed(4)+'%';
console.log('PASS · 16 examples / 224 parts / 32 transformations / 16 sets / 120 encounters');
console.log('15,625 routes · 120 permutations per segment · 500 five-night blocks');
console.log('exact · form',pct(forms),'two eligible',pct(both),'2pc only',pct(pair),'3pc',pct(triple),'form or set',pct(1-(1-forms)*(1-pair-triple)));
console.log('seeded draws',samples,'· form',gotForm,'set',gotSet,'both',gotBoth);

distinct(turnTickets.mix.names,16);
distinct(turnTickets.mix.lines,16);
const layouts = new Set();
let assembled = 0, rollFaces = 0;
for (const head of familyNames) for (const body of familyNames) for (const shoe of familyNames) {
  const recipe = mixRecipe(head, body, shoe);
  if (head === body || body === shoe || head === shoe) { assert.equal(recipe, null); continue; }
  assembled++;
  const [a,b,c] = [head, body, shoe].map(name => work.group[familyNames.indexOf(name)]);
  assert.equal(recipe.index, a * 16 + b * 4 + c);
  layouts.add(recipe.index);
}
assert.equal(layouts.size, 64);
assert.equal(assembled,3360);
for (let index=0; index<64; index++) {
  const {head,coat,shoe} = mixAt(index);
  for (let last=0; last<4; last++) for (const delta of [-80,-5,-2,-1,1,2,5,80]) for (const low of [false,true]) {
    const rows=gearRoll(index,last,delta,low);
    const total = test => rows.filter(test).reduce((sum,row) => sum + row.faces, 0);
    const hurt = [24,8,delta<0?24:8,delta<0?8:24][coat];
    const target = [0,1,last,2][head];
    assert.equal(total(()=>true),32);
    assert.equal(total(row=>row.delta<0),hurt);
    assert.equal(total(row=>row.to!==target),shoe===3?8:0);
    assert.equal(total(row=>row.to!==target && row.delta<0),shoe===3?hurt/4:0);
    assert.equal(total(row=>Math.abs(row.delta)===6),shoe===0?4:0);
    for (const row of rows) {
      assert.ok(row.to===target || row.to===(target?0:1));
      if (shoe!==0) assert.equal(Math.abs(row.delta),[0,low?4:2,Math.min(5, Math.abs(delta)),3][shoe]);
    }
    rollFaces+=32;
  }
}
assert.throws(()=>gearRoll(64));
assert.throws(()=>gearRoll(0,1,0));
assert.throws(()=>clothesOutlook(examples[0],4));
console.log('Gear guide · 4,096 outfits / 3,360 valid mixes / 64 recipes / '+rollFaces+' faces.');

// Match each repair output against the C# contact BEFORE live redirection.
{
  const verify=process.argv.includes('--unity-repairs');
  const oracle=verify?require('node:child_process').execFileSync('dotnet',['run','--project',
    join(__dirname,'../../tests/fortune-night/NightChecks.csproj'),'-c','Release','--','--tune-guide'],
    {encoding:'utf8',windowsHide:true,maxBuffer:20*1024*1024}).split(/\r?\n/).filter(line=>/^\d+,/.test(line)):null;
  if(verify) assert.equal(oracle.length,320);
  const {repairs:r}=turnTickets;
  distinct(r.devices,5); distinct(r.names,29); distinct(r.jobs,8);
  assert.equal(r.films.length,320);
  assert.equal(new Set(r.films).size,320);
  assert(r.films.every(f=>Number.isInteger(f) && (f>=1070 && f<=1133 || f>=1158 && f<=1413)));
  assert.equal(repairRate(1),'0.0000001%');
  assert.equal(repairRate(998),'0.0000998%');
  assert.equal(repairRate(500000000),'50%');
  let tests=0;
  for(let id=0;id<320;id++) {
    const b=repairAt(id);
    const row=verify?oracle[id].split(',').map(Number):null;
    let pos=0;
    function same(i) {if(row) assert.equal(i,row[pos++]);}
    same(id); same(b.x); same(r.films[id]);
    assert.equal(b.weights.reduce((s,x)=>s+x,0),1000000000);
    for(let j=0;j<8;j++) {
      same(b.weights[j]); same(b.recipes[j].code);
      assert.equal(Math.round(parseFloat(repairRate(b.weights[j]))*10000000),b.weights[j]);
    }
    for(let count=2;count<=4;count++) for(let lead=0;lead<count;lead++) for(let mate=0;mate<count;mate++) {
      if(lead===mate) continue;
      for(let to=-1;to<count;to++) for(let sign=b.device===0?1:-1;sign<=1;sign+=2)
      for(const turn of verify?[1,2,11]:[1]) {
        const raw=sign*b.strength;
        const {rows}=repairPreview(id,count,lead,mate,turn,to,raw);
        assert.equal(rows.length,8);
        assert.equal(rows[0].target,to); assert.equal(rows[0].amount,raw);
        assert.equal(rows[6].target,-1); assert.equal(rows[7].target,lead);
        for(const a of rows) {
          assert(a.target>=-1 && a.target<count && a.amount!==0 && Math.abs(a.amount)<=99);
          same((a.target+1)*65536+(a.amount+99)*256+a.meter+99); tests++;
        }
      }
    }
    if(row) assert.equal(pos,row.length);
  }
  for(const item of [-1,320,.5]) assert.throws(()=>repairAt(item),/repair item/);
  for(const args of [[1,0,1,1,0,2],[2,0,0,1,0,2],[2,0,1,1,0,-2],[3,0,1,12001,0,2],
    [4,0,1,1,4,2],[2,0,2,1,-1,2],[2,0,1,2,-1,4]])
    assert.throws(()=>repairPreview(0,...args),/repair input/);
  console.log('Repair guide · 320 combinations · '+tests+' pulses'+(verify?' matched Unity':''));
}

// node docs/fortune-guide/check.cjs --unity-kicks
{
  const oracle=process.argv.includes('--unity-kicks') ?
    require('node:child_process').execFileSync('dotnet',['run','--project',
      join(__dirname,'../../tests/fortune-night/NightChecks.csproj'),'-c','Release','--','--kick-guide'],
      {encoding:'utf8',windowsHide:true,maxBuffer:16*1024*1024}).split(/\r?\n/).filter(line=>/^\d+,/.test(line)) : null;
  const k=turnTickets.kicks;
  distinct(k.names,7); distinct(k.paths,4); distinct(k.offices,4);
  assert.equal(k.firstFilm,990);
  const names=new Set();
  let tests=0;
  for(let id=0;id<64;id++) {
    const item=kickAt(id);
    names.add(item.name);
    assert.equal(item.shoe,id>>2);
    assert.equal(item.dept,id%4);
    assert.equal(item.weights.join(','),[
      '75000000,10000000,5000000','40000000,10000000,40000000',
      '50000000,30000000,10000000','55000000,15000000,20000000'
    ][id%4]+',9990000,9998,1,1');
    for(let seats=2;seats<=4;seats++) for(const turn of [1,2,3,6,7,8,19,12000])
    for(let fallen=1;fallen<=6;fallen++) for(const hit of [1,2,3,4,7,8,9,20*seats]) {
      const owner=(id+fallen+turn+hit)%seats;
      const {x,rows}=kickPreview(id,seats,owner,turn,fallen,hit);
      assert(x>=1 && x<=8);
      assert.equal(rows.length,7);
      assert.equal(rows.reduce((sum,row)=>sum+row.faces,0),100000000);
      assert.equal(rows[2].target,(owner+1)%seats);
      assert.equal(rows[3].name,item.office);
      assert.equal(rows[4].amount,4*x);
      assert.equal(rows[5].meter,1);
      assert.equal(rows[6].meter,-1);
      const row=[id,seats,owner,turn,fallen,hit,x,...rows.flatMap(r=>[r.target,r.amount,r.meter]),k.firstFilm+id];
      if(oracle) assert.equal(row.join(','),oracle[tests]);
      tests++;
    }
  }
  assert.equal(names.size,16);
  if(oracle) assert.equal(tests,oracle.length);
  for(const i of [-1,64,.5]) assert.throws(()=>kickAt(i),/kick item/);
  for(const args of [[1,0,1,1,2],[3,3,1,1,1],[3,2,0,1,1],[2,0,1,1,41],[2,1,2,7,1],[2,1,2,1,NaN]])
    assert.throws(()=>kickPreview(0,...args),/kick input/);
  console.log('Kick · 16 shoes × 4 departments, '+(tests*7)+' outcomes'+(oracle?' matched NightKick.Shoot':''));
}

// node docs/fortune-guide/check.cjs --unity-dodges
{
  const oracle=process.argv.includes('--unity-dodges') ?
    require('node:child_process').execFileSync('dotnet',['run','--project',
      join(__dirname,'../../tests/fortune-night/NightChecks.csproj'),'-c','Release','--','--dodge-guide'],
      {encoding:'utf8',windowsHide:true,maxBuffer:8*1024*1024}).split(/\r?\n/).filter(line=>/^\d+,/.test(line)) : null;
  const d=turnTickets.dodges;
  assert.equal(d.loose.join(','),'6000000,3000000,900000,99998,1,1');
  assert.equal(d.paired.join(','),'8000000,1000000,900000,99998,1,1');
  distinct(d.balls,16); distinct(d.shots,4);
  let tests=0, same=0;
  for(let id=0;id<64;id++) {
    const item=dodgeAt(id);
    assert.equal(item.ball,id>>2);
    assert.equal(item.coat,id%4);
    if(item.same) same++;
    for(let seats=2;seats<=4;seats++) for(const turn of [1,2,3,6,7,8,19,20])
    for(const change of [1-20*seats,-8,-6,-5,-4,-3,-2,-1,0,1,2,3,4,5,6,8,20*seats-1]) {
      const first=(change+20*seats+turn)%seats,second=(first+1+id%(seats-1))%seats;
      const {x,strength,rows}=dodgePreview(id,seats,first,second,turn,change);
      assert.equal(x,Math.min(6,Math.abs(change)));
      assert.equal(rows.length,6);
      assert.equal(rows.reduce((sum,row)=>sum+row.faces,0),10000000);
      assert.equal(rows[0].faces,item.same?8000000:6000000);
      assert.notEqual(rows[0].target<0,rows[1].target<0);
      assert.equal(rows[0].amount,rows[1].amount);
      assert.equal(rows[4].target,second);
      assert(rows[5].foeGuard && rows[5].target===first);
      const values=[id,seats,turn,change,strength,+item.same,...rows.flatMap(r=>[r.target,r.amount,r.shield])];
      if(oracle) assert.equal(values.join(','),oracle[tests]);
      tests++;
    }
  }
  assert.equal(same,16);
  if(oracle) assert.equal(tests,oracle.length);
  for(const i of [-1,64,.5]) assert.throws(()=>dodgeAt(i),/court item/);
  for(const args of [[1,0,1,1,2],[2,0,0,1,1],[3,3,0,1,1],[2,0,1,1,41],[2,1,0,0,0],[2,1,0,2,NaN]])
    assert.throws(()=>dodgePreview(0,...args),/court input/);
  console.log('Dodgeball · 16 skills × 4 jerseys, '+(tests*6)+' outcomes'+(oracle?' matched NightDodge.Throw':''));
}

// node docs/fortune-guide/check.cjs --unity-charms
{
  const oracle=process.argv.includes('--unity-charms') ?
    require('node:child_process').execFileSync('dotnet',['run','--project',
      join(__dirname,'../../tests/fortune-night/NightChecks.csproj'),'-c','Release','--','--charm-guide'],
      {encoding:'utf8',windowsHide:true,maxBuffer:16*1024*1024}).split(/\r?\n/).filter(line=>/^\d+,/.test(line)) : null;
  const d=turnTickets.charms;
  assert.equal(d.win.join(','),'7000000,2000000,990000,9998,1,1');
  assert.equal(d.loss.join(','),'5000000,4000000,990000,9998,1,1');
  assert.equal(new Set(d.names).size,25);
  assert.equal(new Set(d.rings).size,16);
  let tests=0;
  for (let id=0;id<400;id++) {
    const item=charmAt(id);
    assert.equal(item.zone,id>>4);
    assert.equal(item.ring,id%16);
    assert.equal(item.family,familyNames[id%16]);
    for(let size=2;size<=4;size++) for(const won of [true,false])
      for(const turn of [1,2,3,4,5,6,7,14]) for(const paid of [1,2,3,4,7,8,9,20*size]) {
        const owner=(turn+paid)%size;
        const faces=charmPreview(id,won,size,owner,turn,paid);
        assert.equal(faces.length,6);
        assert.equal(faces.reduce((sum,f)=>sum+f.faces,0),10000000);
        assert.equal(faces[2].amount,paid);
        assert.equal(faces[2].target,owner);
        assert.equal(faces[3].target,won?-1:owner);
        assert.equal(faces[4].amount,-99);
        assert.equal(faces[5].target,owner);
        if (oracle) assert.equal([item.zone,item.ring,...faces.flatMap(f=>[f.target,f.amount])].join(','),oracle[tests]);
        tests++;
      }
  }
  if (oracle) assert.equal(tests,oracle.length);
  for (const id of [-1,400,2.5]) assert.throws(()=>charmAt(id),/pendant item/);
  for (const args of [[0,4,1,1,4],[true,5,1,1,4],[false,2,2,1,1],[true,3,2,0,4],[true,3,1,1,61]])
    assert.throws(()=>charmPreview(0,...args),/pendant input/);
  console.log('Keyrings · 25 bosses × 16 archetypes, '+(tests*6)+' outcomes'+(oracle?' matched NightCharm.Cast':''));
}

// node docs/fortune-guide/check.cjs --unity-drinks
{
  const oracle = process.argv.includes('--unity-drinks') ?
    require('node:child_process').execFileSync('dotnet', ['run','--project',
      join(__dirname,'../../tests/fortune-night/NightChecks.csproj'),'-c','Release','--','--drink-guide'],
      { encoding:'utf8', windowsHide:true, maxBuffer:8*1024*1024 }).split(/\r?\n/).filter(line=>/^\d+,/.test(line)) : null;
  const weights = turnTickets.drinks.weights;
  assert.equal(weights.join(','),'650000,250000,99998,1,1');
  let tested = 0;
  for (let id=0;id<64;id++) {
    const item=drinkAt(id);
    assert.equal(item.family,familyNames[id>>2]);
    assert.equal(item.cup,id%4);
    for (let size=2;size<=4;size++) for (let anchor=-1;anchor<size;anchor++)
    for (const waste of [1,2,3,4,5,6,7,8,9,80]) for (let energy=0;energy<=size+1;energy++) {
      const rows=drinkPreview(id,size,anchor,waste,energy);
      assert.equal(rows.length,5);
      assert.equal(rows[0].name,item.name);
      assert.equal(rows[1].name,item.lid);
      for (const [i,row] of rows.entries()) {
        assert.equal(row.faces,weights[i]);
        assert.ok(row.name && row.target>=-1 && row.target<size && Math.abs(row.amount)<=99 && row.amount);
        assert.ok(row.meter>=0 && row.meter<=size+1);
      }
      assert.equal(rows[1].meter,rows[0].meter);
      assert.equal(rows[3].meter,size+1);
      assert.equal(rows[4].meter,0);
      if (oracle) assert.equal([id,size,anchor,waste,energy,...rows.flatMap(r=>[r.target,r.amount,r.meter])].join(','),oracle[tested]);
      tested++;
    }
  }
  if (oracle) assert.equal(tested,oracle.length);
  for (const build of examples) {
    const model=describe(build);
    assert.equal(model.cup.family,model.innate.family);
    assert.equal(model.cup.cup,turnTickets.work.group[familyNames.indexOf(model.skills[0].family)]);
  }
  for (const id of [-1,64,1.2]) assert.throws(()=>drinkAt(id),/drink item/);
  for (const args of [[1,0,4,2],[5,0,4,2],[2,2,4,2],[2,-2,4,2],[2,1,0,2],[3,0,81,3],[2,1,4,4],[2,-1,3,-1]])
    assert.throws(()=>drinkPreview(0,...args),/drink input/);
  console.log('Drinks · 64 recipes, '+(tested*5)+' outcomes'+(oracle?' matched NightFizz.Serve and Power':''));
}

// node docs/fortune-guide/check.cjs --unity-rescues
// Compare every legal 1P helper / 2P starter preview with NightRescue.Apply.
{
  const oracle = process.argv.includes('--unity-rescues') ?
    require('node:child_process').execFileSync('dotnet', ['run','--project',
      join(__dirname,'../../tests/fortune-night/NightChecks.csproj'),'-c','Release','--','--rescue-guide'],
      { encoding:'utf8', windowsHide:true, maxBuffer:8*1024*1024 }).split(/\r?\n/).filter(line=>/^\d+,/.test(line)) : null;
  const weights = turnTickets.rescue.weights;
  assert.equal(weights.join(','),'65000,20000,14998,1,1');
  let tested = 0;
  for (let id=0;id<64;id++) {
    const item=rescueAt(id);
    assert.equal(item.family,familyNames[id>>2]);
    assert.equal(item.dept,id%4);
    for (let size=2;size<=4;size++) for (let anchor=-1;anchor<size;anchor++) for (let n=1;n<=80;n++) {
      const change=anchor<0?n:-n;
      const rows=rescuePreview(id,size,anchor,change);
      assert.equal(rows.length,5);
      assert.equal(rows[0].name,item.name);
      assert.equal(rows[2].name,item.special);
      for (const [i,row] of rows.entries()) {
        assert.equal(row.faces,weights[i]);
        assert.ok(row.name && row.target>=-1 && row.target<size && Math.abs(row.amount)<=99 && row.amount);
      }
      assert.equal(rows[1].target,anchor);
      assert.equal(rows[1].amount,Math.sign(change)*Math.min(n,6)*2);
      assert.equal(rows[3].amount,99);
      assert.equal(rows[4].amount,-99);
      if (oracle) assert.equal([id,size,anchor,change,...rows.flatMap(r=>[r.target,r.amount])].join(','),oracle[tested]);
      tested++;
    }
  }
  assert.equal(tested,61440);
  if (oracle) assert.equal(tested,oracle.length);
  for (const id of [-1,64,1.2]) assert.throws(()=>rescueAt(id),/rescue item/);
  for (const args of [[1,0,-1],[5,2,-1],[2,-2,1],[2,2,-1],[4,3,0],[4,0,-81],[4,-1,81],
    [4,1,1],[3,-1,-1],[3,0,-2.5],[3,1.5,-1],[2.5,-1,1]])
    assert.throws(()=>rescuePreview(0,...args),/rescue input/);
  console.log('Rescues · 64 outfits, 2–4 players, 307,200 outcomes' + (oracle?' matched NightRescue.Apply':''));
}

// Cover all family triples, including two different families within a department.
{
  const ways = Array(48).fill(0);
  const bins = turnTickets.bonus.weights;
  assert.equal(bins.join(','),'75000,24000,998,1,1');
  for (const a of familyNames) for (const b of familyNames) for (const c of familyNames) {
    const choice = outfitBill(a,b,c);
    if (new Set([a,b,c]).size !== 2) { assert.equal(choice,null); continue; }
    const slot = a === b ? 2 : a === c ? 1 : 0;
    const job = name => turnTickets.work.group[familyNames.indexOf(name)];
    assert.equal(choice.index, slot*16 + job(slot === 0 ? b : a)*4 + job([a,b,c][slot]));
    ways[choice.index]++;
  }
  assert.equal(ways.reduce((a,b)=>a+b),720);
  assert(ways.every(v=>v===12 || v===16));
  assert.throws(()=>outfitBill(familyNames[0],familyNames[0],'없는 계열'),/unknown clothing/);
  for (const id of [-1,48,1.2]) assert.throws(()=>bonusAt(id),/bonus item/);
  for (const [to,qty] of [[-2,1],[4,1],[0,0],[0,-81],[1,2.5]])
    assert.throws(()=>bonusPreview(0,to,qty),/bonus input/);
  let outcomes=0;
  for(let id=0;id<48;id++) for(let anchor=-1;anchor<4;anchor++) for(const hp of [-68,-2,1,5,9]) {
    const rows=bonusPreview(id,anchor,hp);
    const desired=[-1,0,anchor,1][(id>>2)%4], copy=Math.sign(hp)*Math.min(Math.abs(hp),5);
    const raw=[-3,3,copy,-copy][id%4];
    assert.equal(rows.length,5);
    rows.forEach((row,i)=>{
      assert(row.name && row.faces===bins[i]);
      assert.equal(row.target,i>2?-1:i===1&&id<16?desired<0?0:-1:desired);
      assert.equal(row.amount,[raw,id<16?raw:id<32?-raw:raw*2,raw*10,-100,100][i]);
      outcomes++;
    });
  }
  console.log('2+1 guide · 720 pairs, 48 combinations, '+outcomes+' outcomes');
}


distinct(turnTickets.road.vehicles, 30);
assert.equal(turnTickets.road.talk.length, 60);
const patterns = [[8,0,0], [6,2,0], [4,2,2]];
const surfaces = new Set();
for (let zone = 0; zone < 30; zone++) for (let street = 0; street < 3; street++) {
  const hits = [0,0,0];
  for (let draw = 1; draw <= 8; draw++) {
    const pick = laneAt(zone,street,draw);
    hits[pick.dir]++;
    surfaces.add(pick.effect);
    assert.equal(pick.vehicle, turnTickets.road.vehicles[zone]);
    assert.equal(pick.title, sections[Math.floor(zone / 5)].zones[zone % 5].name);
    assert.equal(pick.talk.length, 2);
    assert.equal(pick.percent, 12.5 * patterns[street][pick.dir]);
    assert(pick.talk.every(Boolean) && pick.rule && pick.quip && pick.chance && pick.direction);
    assert.equal(pick.effect==='안전판', street===0);
  }
  assert.deepEqual(hits,patterns[street]);
}
for (const v of [[-1,0,1],[30,0,1],[0,-1,1],[0,3,1],[0,1,0],[0,1,9],[0,2,2.5]])
  assert.throws(()=>laneAt(...v),/street roll/);
assert.equal(surfaces.size,7);
console.log('긴급 출동 30대 × 3길 × 8칸, 효과 7종과 잘못된 입력 검사 통과');

{
  const bins = Array(6).fill(0);
  for (let i = 0; i < 100000; i++) bins[transferFace(i)]++;
  assert.equal(bins.join(','), '40000,40000,15000,4998,1,1');
  assert.equal(new Set(turnTickets.transfers.names).size, 6);
  for (const i of [-1,100000,2.7]) assert.throws(() => transferFace(i), /transfer face/);
  for (const bad of [[0], [4], [1,1], null, [1,3,2,1]]) assert.throws(() => lastWeaponChance(bad), /hand/);
  let last = 0;
  const orders = new Set();
  for (const a of [.05,.39,.95]) for (const b of [.15,.85]) {
    const stream = [a,b,.63,.999991];
    const draw = () => stream.shift();
    let cards = [];
    for (let i = 0; i < 3; i++) {
      const next = transferDraw(cards, draw);
      assert.equal(cards.length, i);
      assert.equal(lastWeaponChance(cards), cards.includes(1) ? 0 : 1 / (3 - i));
      assert.equal(next.result, i === 2 && next.cards[2] === 1 ? 5 : -1);
      cards = next.cards;
    }
    assert.equal(new Set(cards).size, 3);
    orders.add(cards.join(''));
    if (cards[2] === 1) last++;
    assert.equal(stream.length, cards[2] === 1 ? 0 : 1);
    assert.equal(lastWeaponChance(cards), 0);
    assert.throws(() => transferDraw(cards), /empty bag/);
  }
  assert.equal(last, 2);
  assert.equal(orders.size, 6);
  console.log('Transfer checks · six orders, six tickets, 100000 faces');
}
{
  const bins = Array(6).fill(0);
  for (let i=0; i<10000; i++) bins[tandemFace(i)]++;
  assert.deepEqual(bins,[7000,2000,800,198,1,1]);
  for (const face of [-1, 0.5, 10000]) assert.throws(() => tandemFace(face),/tandem face/);
  for (const a of [[-1,0,1,6,true], [0,6,0,4,true], [0,0,4,-4,false], [3,1,2,-2,true], [4,0,1,4,0]])
    assert.throws(() => tandemPreview(...a), /tandem setup/);
  const { tandem } = turnTickets;
  assert.equal(new Set(tandem.names).size, 16);
  let cases = 0;
  for (let id=0;id<16;id++) for(let t=0;t<4;t++) for(const power of [-6,-4,4,6]) for(const clinic of [false,true]) {
    const ways = bins.map((_,k)=>tandemPreview(id,k,t,power,clinic));
    assert.equal(ways.flat().reduce((n,a)=>n+Math.round(a.chance*100),0),10000);
    for (const [k, rows] of ways.entries()) for (const a of rows) {
      const attack = k === 3 ? id % 4 : id >> 2;
      const effect = k === 3 ? id >> 2 : id % 4;
      assert.equal(a.roles, attack*4+effect);
      assert.equal(rows.length, k < 4 && attack === 3 ? 2 : 1);
      assert.equal(a.to, k===4?1:k===5?2:attack===2?t:attack===3 && a.to===2?2:attack===1?1:0);
      const mag = effect <= 1 ? Math.abs(power)+2 : Math.abs(power)*(effect===2?2:1);
      const harm = effect===0 || effect===2 && power<0 || effect===3 && a.to===0;
      assert.equal(a.raw,k>=4?(k===4?77:-77):mag*(harm !== (k===1)?-1:1)*(k===2?2:1));
      assert.equal(a.value, a.raw*(clinic && a.raw>0?2:1));
    }
    cases+=ways.length;
  }
  assert.equal(tandemPreview(13,4,2,4,true)[0].value,154);
  assert.equal(tandemPreview(13,5,2,-6,true)[0].value,-77);
  console.log('Tandem checks · 10000 faces, '+cases+' scripts, 2 roles, clinic and overrides');
}
const ribbons = turnTickets.ribbon;
assert.equal(ribbons.names.length, 64);
assert.equal(new Set(ribbons.names).size, 64);
assert.equal(ribbons.rates.map(s => Math.round(parseFloat(s) * 100)).join(','), '9500,498,1,1');
assert.equal(ribbons.conditions.length, 16);
const ribbonIds = new Set();
for (let a = 0; a < 16; a++) for (let b = 0; b < 16; b++) {
  const group = [0,2,1,1,3,2,0,3,3,2,2,1,0,3,0,1][b];
  for (const raw of [-9,-3,-1,1,3,9]) for (const to of [-1,0]) for (const ready of [false,true]) {
    const t = tieRibbon(a,b,ready,raw,to);
    const force = 2 + Number(a === b) + 2 * Number(ready);
    const same = raw < 0 ? raw - force : raw + force;
    const value = [raw - force, raw + force, same, -same][group];
    assert.equal(t.id, 4*a+group);
    assert.equal(t.power, force);
    assert.equal(t.hits.join(','), [value, -value, to < 0 ? -32 : 32, to < 0 ? 32 : -32].join(','));
    ribbonIds.add(t.id);
  }
}
assert.equal(ribbonIds.size, 64);
for (const input of [[-1,0],[0,16],[0,0,false,0],[1,2,true,0.5,1],[2,3,true,512,4]])
  assert.throws(() => tieRibbon(...input));
console.log('Ribbon checks · 16 ultimates × 16 gifts, 64 ribbons, 6,144 contacts, 4 results');
