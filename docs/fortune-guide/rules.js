'use strict';

// 기획 도감에서만 쓰는 추첨 규칙. 전투 결과나 승률을 계산하지 않는다.
const slots = ['기질', '무기', '스킬', '스킬', '특성', '특성', '특성', '머리', '작업복', '신발', '궁극기', '유물'];
const catalog = families.flatMap(f => f.parts.map(([name, effect], i) =>
  ({ name, effect, family: f.name, type: partTypes[i] })));
const findPart = new Map(catalog.map(item => [item.name, item]));
const familyNames = families.map(f => f.name);

function describe(build) {
  const parts = build.items.map(name => findPart.get(name));
  const [innate, weapon] = parts;
  const skills = parts.slice(2, 4);
  const forms = skills.map(skill =>
    combinations.find(([w, s]) => w === weapon.family && s === skill.family));
  const formIndex = forms.findIndex(Boolean);
  const clothes = parts.slice(7, 10).map(item => item.family);
  const match = clothes.find((tag, i) => clothes.indexOf(tag) !== i);
  const set = families.find(f => f.name === match);
  const count = clothes.filter(tag => tag === match).length;
  return {
    parts, innate, weapon, skills, menu: secretMenu(skills[0], skills[1]),
    form: forms[formIndex], formIndex, set, count,
    tape: formIndex >= 0 ? [] : skills.map(skill => tapeFor(weapon.family, skill.family)),
    mix: set ? null : mixRecipe(...clothes),
    bonus: count === 2 ? outfitBill(...clothes) : null,
    clasp: familyNames.indexOf(parts[4].family),
    cup: drinkAt(4*familyNames.indexOf(innate.family) + turnTickets.work.group[familyNames.indexOf(skills[0].family)]),
    rescue: count === 3 ? rescueAt(4*familyNames.indexOf(match) + turnTickets.work.group[familyNames.indexOf(weapon.family)]) : null,
    contract: contract(innate.family, build.support, 1 + Number(formIndex >= 0) + Math.max(0, count - 1))
  };
}

function pick(list, rng) {
  return list[Math.floor(rng() * list.length)];
}

// One shared draw per turn. The guide exposes the public ticket ranges
// only, without simulating party equipment, targeting or a combat roll.
function ticketAt(zone, number) {
  if (!Number.isInteger(zone) || zone < 0 || zone >= turnTickets.devices.length ||
      !Number.isInteger(number) || number < 1 || number > 200) throw new RangeError('ticket');
  const { names, rules, categories, devices, faces } = turnTickets;
  if (number <= 12) return {
    number, kind: categories[1 + Math.floor((number - 1) / 4)], title: names[number],
    rule: rules[number], rate: 0.5, color: Math.floor((number - 1) / 4)
  };
  if (number <= 52) {
    const side = number <= 32 ? 0 : 1;
    return {
      number, kind: side ? '상대 편' : '우리 편', title: devices[zone], rate: 10,
      rule: faces[2 * Math.floor(zone / 5) + side], color: 3 + side
    };
  }
  if (number === 200) return {
    number, kind: categories[5], title: '12가지 중 하나', rate: 0.5, color: 6,
    rule: '검은 표 안의 사건을 골라 봐. 적힌 확률은 한 턴에 바로 나올 확률이야.'
  };
  if (number === 199) return {
    number, kind: turnTickets.categories[6], title: '4가지 중 하나', rate: 0.00004, color: 7,
    rule: '199번도 보통은 평소대로야. 같은 번호 5만 장 중 4장만 금박이야.'
  };
  if (number === 198) return {
    number, kind: categories[7], title: '6가지 중 하나', rate: 0.000006, color: 8,
    rule: '198번 50만 장 중 단 6장. 특집을 켜면 첫 길과 보스전의 첫 턴에 꼭 등장해.'
  };
  if (number === 197) return {
    number, kind: categories[8], title: '6가지 중 하나', rate: 0.0000006, color: 9,
    rule: '197번 500만 장 중 딱 6장. 약관 체험을 켜면 각 보스전의 첫 턴에 한 장씩 서명해.'
  };
  if (number >= 185 && number <= 190) return {
    number, kind: categories[10], title: turnTickets.masks.groups[number - 185], rate: 0.5, color: 11,
    rule: '탈 다섯 개 중 한 개를 첫 직원에게 씌워. 한 종류가 나올 확률은 매 턴 0.1%야.'
  };
  if (number >= 191 && number <= 196) return {
    number, kind: categories[9], title: turnTickets.visitors.people[number - 191], rate: 0.5, color: 10,
    rule: '이 손님의 주문 네 가지 중 하나가 나와. 아래에서 결과별 확률과 한 턴 효과를 비교해 봐.'
  };
  return ordinary(number);
}

function ordinary(number) {
  return { number, kind: turnTickets.categories[0], title: '평소대로', rate: 67.4999534,
    rule: '추가 사건 없이 각자 행동해. 보스전에는 부업 도장도 여기서 써.', color: 5 };
}

function maskStub(index) {
  const m = turnTickets.masks;
  if (!Number.isInteger(index) || index < 0 || index >= m.names.length * 5) throw new RangeError('costume');
  const suit = Math.floor(index / 5), fit = index % 5, tag = m.tags[m.props[suit]];
  return { number: 185 + Math.floor(suit / 5), suffix: String.fromCharCode(65 + suit % 5) + (fit + 1),
    kind: m.names[suit], title: m.modes[fit], color: 11, rate: m.weights[fit] / 100000,
    rule: (fit < 3 ? m.skills[suit] + ' · ' + m.rules[suit] + ' / ' : '') + m.effects[fit] + ' · 전투가 이어지면 ' + tag,
    given: m.weights[fit] / 100, suit, fit, quip: m.lines[suit] };
}

function visitorStub(index) {
  const { people, names, rules, weights, lines, replies } = turnTickets.visitors;
  if (!Number.isInteger(index) || index < 0 || index >= names.length) throw new RangeError('visitor');
  const guest = Math.floor(index / 4), outcome = index % 4;
  return { number: 191 + guest, suffix: String.fromCharCode(65 + outcome), kind: people[guest],
    title: names[index], rule: rules[index], color: 10, rate: weights[outcome] / 200,
    given: weights[outcome], quip: lines[index], reply: replies[index] };
}

function blackStub(index) {
  const { names, rules, counts } = turnTickets.black;
  if (!Number.isInteger(index) || index < 0 || index >= names.length) throw new RangeError('face');
  return { number: 200, suffix: String.fromCharCode(65 + index), kind: turnTickets.categories[5],
    title: names[index], rule: rules[index], color: 6, rate: counts[index] / 1000 };
}

function goldStub(index) {
  const { names, rules, quips } = turnTickets.gold;
  if (!Number.isInteger(index) || index < 0 || index >= names.length) throw new RangeError('gold');
  return { number: 199, suffix: String.fromCharCode(65 + index), kind: turnTickets.categories[6],
    title: names[index], rule: rules[index], quip: quips[index], color: 7, rate: 0.00001 };
}

function signalStub(index) {
  const { names, rules, quips } = turnTickets.signal;
  if (!Number.isInteger(index) || index < 0 || index >= names.length) throw new RangeError('signal');
  return { number: 198, suffix: String.fromCharCode(65 + index), kind: turnTickets.categories[7],
    title: names[index], rule: rules[index], quip: quips[index], color: 8, rate: 0.000001 };
}

function clauseStub(index) {
  const { names, rules, employee, reply } = turnTickets.clause;
  if (!Number.isInteger(index) || index < 0 || index >= names.length) throw new RangeError('clause');
  return { number: 197, suffix: String.fromCharCode(65 + index), kind: turnTickets.categories[8],
    title: names[index], rule: rules[index], color: 9, rate: 0.0000001,
    quip: [employee[index], reply[index]].map(text => text.replace(/\n/g,' ')).join('”　“') };
}

// Each venue draws from its own bag. A show has two venues, a waiver one.
function tourSchedule(names, venues, stub, rng) {
  const spare = Array.from({length:venues}, () => names.map((_, i) => i));
  const rows = [];
  function next() {
    const pool = spare[rows.length % venues];
    if (pool.length === 0) return null;
    const act = pool.splice(Math.floor(rng() * pool.length), 1)[0];
    rows.push(act);
    return stub(act);
  }
  return { next, rows, spare };
}

function showSchedule(rng = Math.random) {
  return tourSchedule(turnTickets.signal.names, 2, signalStub, rng);
}

function waiverSchedule(rng = Math.random) {
  return tourSchedule(turnTickets.clause.names, 1, clauseStub, rng);
}

// Flatten the nested reels only in the field guide. Each of the 5,000,000
// copies of 197 has one distinct index. All older weights repeat ten times.
function drawTicket(zone, slot) {
  if (!Number.isInteger(slot) || slot < 0 || slot >= 1000000000) throw new RangeError('wheel');
  const ticket = ticketAt(zone, 1 + slot % 200);
  if (ticket.color === 11) {
    const inner = Math.floor(slot / 200) % 50000;
    const suit = 5 * (ticket.number - 185) + inner % 5;
    let face = Math.floor(inner / 5);
    for (const [i, weight] of turnTickets.masks.weights.entries()) {
      if (face < weight) return maskStub(5 * suit + i);
      face -= weight;
    }
    throw new RangeError('costume weight');
  }
  if (ticket.color === 10) {
    let face = Math.floor(slot / 200) % 100;
    for (const [i, weight] of turnTickets.visitors.weights.entries()) {
      if (face < weight) return visitorStub((ticket.number - 191) * 4 + i);
      face -= weight;
    }
    throw new RangeError('visitor ticket weight');
  }
  if (ticket.number === 197) {
    const face = Math.floor(slot / 200);
    return face < 6 ? clauseStub(face) : ordinary(197);
  }
  if (ticket.number === 198) {
    const face = Math.floor(slot / 200) % 500000;
    return face < 6 ? signalStub(face) : ordinary(198);
  }
  const layer = Math.floor(slot / 100000) % 100, sub = slot % 100000;
  if (ticket.number === 199)
    return sub === 198 && layer < 4 ? goldStub(layer) : ordinary(199);
  if (ticket.number !== 200) return ticket;
  let face = Math.floor(sub / 200);
  for (const [i, count] of turnTickets.black.counts.entries()) {
    if (face < count) return blackStub(i);
    face -= count;
  }
  throw new RangeError('black ticket weight');
}

// The same 10,000 full runs as F4. Group by mode and 2/3/4 seats in Shift.Order.
const surveyRows = flat => Array.from({length: 12}, (_, row) => flat.slice(6*row, 6*row + 6));
const measuredWins = surveyRows(turnTickets.survey.wins);
const measuredTenths = surveyRows(turnTickets.survey.tenths);
function surveyTime(tenths) {
  const seconds = Math.round(tenths/10);
  return Math.floor(seconds/60) + ':' + String(seconds%60).padStart(2, '0');
}

// A fresh setup belongs only to this illustration. A match keeps its box roll
// private until the armband is dropped. Only the starting squad is eligible.
function bandRoster(zone, setup) {
  if (!Number.isInteger(zone) || zone < 0 || zone >= 30 ||
      !Number.isInteger(setup) || setup < 0 || setup >= 1000000000) throw new RangeError('street setup');
  const s = sections[Math.floor(zone / 5)].zones[zone % 5];
  const goal = s.goals[1];
  const count = ({ Sweep: 3, Waves: 2, Rush: 3, Keys: 4, Burst: 4 })[goal];
  const keys = goal === 'Keys' ? turnTickets.bands.pairs[setup % 6] : 0;
  const names = Array.from({ length: count }, (_, i) => s.fights[(i + (i >= 3 ? 2 : 1)) % 3][0]);
  const candidates = names.map((_, i) => i).filter(i => !keys || keys & (1 << i));
  const n = candidates.length;
  let x = ((Math.imul(setup, 2654435761) + 0x9a6081b5) >>> 0) || 0x1a2b3c4d;
  do {
    x ^= x << 13;
    x ^= x >>> 17;
    x ^= x << 5;
  } while ((x >>> 0) < 4294967296 % n);
  return names.map((name, i) => ({
    name: name + (names.indexOf(name) === names.lastIndexOf(name) ? '' : i === names.indexOf(name) ? 'A' : 'B'),
    key: Boolean(keys & (1 << i)), selected: candidates[(x >>> 0) % n] === i
  }));
}

function bandCase(face, hp, max = 80) {
  if (!Number.isInteger(face) || face < 1 || face > 256 ||
      !Number.isInteger(hp) || !Number.isInteger(max) || hp < 1 || hp > max) throw new RangeError('box result');
  return { face, title: face <= 192 ? '꽝! 폭탄' : face === 256 ? '생일 케이크' : '꽃가루 대포',
    before: hp, after: face <= 192 ? Math.max(1, hp - Math.floor(max / 4)) : face === 256 ? max : hp };
}

// The eight equally likely outcomes start AFTER a normal enemy attack
// makes contact. No roll for a boss or a lethal hit.
function laneAt(zone, street, draw) {
  const { road } = turnTickets;
  if (!Number.isInteger(zone) || zone < 0 || zone >= road.vehicles.length ||
      !Number.isInteger(street) || street < 0 || street >= 3 ||
      !Number.isInteger(draw) || draw < 1 || draw > 8) throw new RangeError('street roll');
  const location = sections[Math.floor(zone / 5)].zones[zone % 5];
  const effect = street === 0 ? 6 : streetFloors.findIndex(([name]) => name === location.floor);
  const deck = street === 0 ? [8, 0, 0] : street === 1 ? [6, 2, 0] : [4, 2, 2];
  const dir = draw <= deck[0] ? 0 : draw <= deck[0] + deck[1] ? 1 : 2;
  return {
    dir, draw, deck, percent: deck[dir] * 12.5,
    vehicle: road.vehicles[zone], title: location.name,
    direction: road.directions[dir], chance: road.chances[street],
    effect: road.effects[effect], rule: road.rules[effect], quip: road.voices[effect],
    talk: road.talk.slice(2 * zone, 2 * zone + 2)
  };
}

function boarding(zone, build, extra = 0) {
  const { work, stunts } = turnTickets;
  if (!Number.isInteger(zone) || zone < 0 || zone >= stunts.motor.length) throw new RangeError('zone');
  const leg = Math.floor(zone / 5);
  const cap = leg === 3 ? 4 : leg === 5 ? 5 : 0;
  if (!Number.isInteger(extra) || extra < 0 || extra > cap) throw new RangeError('extra');
  const { lead, level } = describe(build).contract;
  const motor = stunts.motor[zone];
  const bonus = motor === 4 ? 1 : lead === motor ? 2 : 0;
  const power = 2 + level + bonus + extra;
  const acts = [4, 2, 1, 1].map((weight, step) => {
    const i = leg * 4 + step;
    const target = stunts.to[i];
    const value = power * stunts.force[i];
    return { name: stunts.names[i], quote: stunts.lines[i], weight, rate: weight * 12.5,
      text: ['적', '자신', '옆 동료'][target] + (value < 0 ? ' 피해 ' : ' 회복 ') + Math.abs(value),
      good: target === 0 ? value < 0 : value > 0, value };
  });
  return { power, level, bonus, cap, acts, dept: work.dept[lead],
    prop: stunts.props[leg], name: stunts.local[zone], effect: stunts.extra[leg],
    local: motor === 4 ? '과부하 · 모두 +1' : work.dept[motor] + ' +2' };
}

function rideDraw(acts, face) {
  if (!Number.isInteger(face) || face < 0 || face >= 8) throw new RangeError('ride face');
  return acts.findIndex(act => (face -= act.weight) < 0);
}

function contract(main, support, level) {
  const work = turnTickets.work;
  const lead = work.group[familyNames.indexOf(main)], assist = work.group[familyNames.indexOf(support)];
  if (lead == null || assist == null || !Number.isInteger(level) || level < 1 || level > 4)
    throw new RangeError('contract');
  const amount = level * [1, 3, 2, 2][assist];
  return { main, support, level, lead, assist, amount, name: work.skills[lead * 4 + assist],
    info: work.lead[lead] + ' · ' + work.assist[assist] + amount };
}

function shuffled(list, rng) {
  const copy = list.slice();
  for (let end = copy.length - 1; end > 0; end--) {
    const j = Math.floor(rng() * (end + 1));
    [copy[end], copy[j]] = [copy[j], copy[end]];
  }
  return copy;
}

function drawFamily(a, b, rng) {
  const roll = Math.floor(rng() * 70);
  if (roll < 35) return a;
  if (roll < 56) return b;
  return familyNames.filter(tag => tag !== a && tag !== b)[roll - 56];
}

function drawGift(a, b, friend, rng) {
  const second = friend === a ? b : friend;
  const third = pick(familyNames.filter(tag => tag !== a && tag !== second), rng);
  const bag = shuffled([a, second, third], rng).map(tag =>
    catalog.find(item => item.family === tag && item.type === '유물').name);
  return { bag, won: pick(bag, rng) };
}

function drawBuild(rng = Math.random) {
  const a = pick(familyNames, rng);
  const weapon = pick(catalog.filter(part => part.type === '무기'), rng);
  const support = weapon.family !== a ? weapon.family : pick(familyNames.filter(tag => tag !== a), rng);
  const items = [catalog.find(part => part.type === '기질' && part.family === a).name, weapon.name];
  for (const type of slots.slice(2, 11)) {
    const tag = drawFamily(a, support, rng);
    const choices = catalog.filter(part => part.family === tag && part.type === type && !items.includes(part.name));
    items.push(pick(choices, rng).name);
  }
  // 도감은 추첨을 맡은 친구 한 명의 기질도 독립적으로 뽑는다.
  const friend = pick(familyNames, rng);
  const gift = drawGift(a, support, friend, rng);
  items.push(gift.won);
  const build = { items, support, friend, gift };
  const { innate, form, set, mix } = describe(build);
  build.title = form?.[2] || set?.suit || mix?.name || innate.name;
  build.story = families.find(f => f.name === a).about;
  return build;
}

// 다섯 판 묶음을 새로 시작할 때는 바로 직전 판의 구역만 첫 후보에서 제외한다.
function drawNights(rng = Math.random, last = []) {
  const decks = sections.map((s, i) => {
    const first = pick(s.zones.filter(z => z !== last[i]), rng);
    return [first, ...shuffled(s.zones.filter(z => z !== first), rng)];
  });
  return Array.from({ length: 5 }, (_, i) => decks.map(deck => deck[i]));
}

// 각 칸의 번호는 slots와 일치한다. 앞쪽은 입장, 뒤쪽은 보스전 직전이다.
const rewards = [
  [[0, 1, 2], [4]],
  [[7], [3]],
  [[8], [5]],
  [[10], [9]],
  [[6], []],
  [[11], []]
];

// 인계품은 다음 구역의 일반전에서 열리므로 그때 받은 슬롯만 센다.
function handoff(zone, sender, opener, jobs, won, first, heal) {
  const { carry, work, stunts } = turnTickets;
  if (!Number.isInteger(zone) || zone < 0 || zone >= carry.names.length) throw new RangeError('dispatch');
  if (!Number.isInteger(jobs) || jobs < 0 || jobs > 3 || typeof won !== 'boolean') throw new RangeError('parcel marks');
  if (!Number.isInteger(first) || first < 0 || first > 3 || typeof heal !== 'boolean') throw new RangeError('first hit');
  const line = Math.floor(zone / 5);
  const kit = describe(opener), from = describe(sender).contract, to = kit.contract;
  const owned = new Set([...rewards.slice(0, line + 1).flat(2), ...rewards[line + 1][0]]);
  const form = kit.formIndex >= 0 && owned.has(kit.formIndex + 2);
  const pieces = [7, 8, 9].filter(i => owned.has(i) && kit.parts[i].family === kit.set?.name).length;
  const rank = 1 + Number(form) + Math.max(0, pieces - 1);
  const motor = stunts.motor[zone];
  const bonus = motor === 4 ? 1 : to.lead === motor ? 2 : 0;
  const base = 1 + jobs + Number(won);
  const power = base + rank + bonus;
  const aim = [0, 1, first, 2][from.lead];
  const raw = [false, true, heal, !heal][to.assist] ? power : -power;
  const burst = [[aim, 3*raw], [2, 2*power], [0, 2*power], [2, -2*power], [0, -3*power]][line];
  const acts = [[aim, raw], [aim === 0 ? 1 : 0, raw], [aim, -raw], burst].map(([target, value], i) => ({
    target, value, weight: [4, 2, 1, 1][i], good: target === 0 ? value < 0 : value > 0,
    title: i === 3 ? carry.specials[line] : carry.labels[i],
    why: i === 3 ? carry.bonus[line] : carry.rules[i],
    text: ['적', '받은 직원', '보낸 직원', '다른 동료'][target] + (value < 0 ? ' 피해 ' : ' 회복 ') + Math.abs(value)
  }));
  return { name: carry.names[zone], reply: carry.replies[zone], from, to, form, pieces, rank, base, power, bonus,
    address: carry.addresses[from.lead], effect: carry.effects[to.assist],
    local: motor === 4 ? '과부하 · 모두 +1' : work.dept[motor] + ' +2', acts,
    favorable: acts.reduce((sum, act) => sum + (act.good ? act.weight * 12.5 : 0), 0) };
}

function tagWeight(build, family) {
  const first = findPart.get(build.items[0]).family;
  return family === first ? 50 : family === build.support ? 30 : 20 / (familyNames.length - 2);
}

// A matching family gets a suit. Otherwise the three independent
// department codes fix the destination, polarity bias and shoe power.
// A matching pair fixes a department. Exactly one odd garment adds a rule.
function outfitBill(head, coat, shoe) {
  const items = [head, coat, shoe].map(part => familyNames.indexOf(part));
  if (items.includes(-1)) throw new RangeError('unknown clothing family');
  if (new Set(items).size !== 2) return null;
  const odd = items.findIndex(n => items.indexOf(n) === items.lastIndexOf(n));
  const group = turnTickets.work.group;
  return bonusAt(odd*16 + group[items[(odd+1)%3]]*4 + group[items[odd]]);
}

function bonusAt(index) {
  if (!Number.isInteger(index) || index < 0 || index >= 48) throw new RangeError('bonus item');
  const data = turnTickets.bonus;
  const slot = index >> 4, set = (index >> 2) & 3, extra = index & 3;
  return { index, slot, set, extra, name:data.names[index%16], target:data.targets[set],
    effect:data.effects[extra], exchange:data.extras[slot], rule:data.changes[slot] };
}

// Targets in the guide use the game's convention. The boss is -1.
// The reader owns seat zero. A preview stops before defences.
function bonusPreview(index, anchor, change) {
  const item = bonusAt(index);
  if (!Number.isInteger(anchor) || anchor < -1 || anchor > 3 ||
      !Number.isInteger(change) || !change || Math.abs(change) > 80) throw new RangeError('bonus input');
  const data = turnTickets.bonus;
  const to = [-1,0,anchor,1][item.set], copy = Math.min(5,Math.max(-5,change));
  const strength = [-3,3,copy,-copy][item.extra];
  return data.weights.map((faces,outcome) => {
    let target=to, amount=strength;
    if (outcome === 1) {
      if (!item.slot) target = to === -1 ? 0 : -1;
      else amount *= item.slot === 1 ? -1 : 2;
    } else if (outcome === 2) amount *= 10;
    else if (outcome > 2) { target=-1; amount=outcome === 3 ? -100 : 100; }
    return { name:outcome === 1 ? item.exchange : data.outcomes[outcome], faces, target, amount };
  });
}

// One comparison per machine, hat and partner department. The caller
// supplies the ordinary machine pulse. No die is thrown by the guide.
function repairAt(index) {
  if (!Number.isInteger(index) || index<0 || index>=320) throw new RangeError('repair item');
  const device=index>>6, cap=(index>>2)%16, dept=index%4;
  const {work,repairs:r}=turnTickets;
  const family=familyNames[cap], same=work.group[cap]===dept;
  const strength=device===4?4:2;
  const codes=[29+device,cap,16+dept,20+device,25,26,27,28];
  return {index,device,cap,dept,family,same,strength,x:strength+(same?2:0),
    hat:catalog.find(p=>p.family===family && p.type==='머리').name,
    machine:r.devices[device], department:work.dept[dept], weights:r.weights[dept],
    recipes:codes.map((code,i)=>({code,name:code<29?r.names[code]:r.devices[device],
      rule:code<29?r.rules[code]:r.stock[device],job:r.jobs[i],faces:r.weights[dept][i]}))};
}

function repairPreview(index,seats,owner,mate,turn,input,raw) {
  const item=repairAt(index);
  if(![seats,owner,mate,turn,input,raw].every(Number.isInteger) ||
    seats<2 || seats>4 || owner<0 || owner>=seats || mate<0 || mate>=seats || owner===mate ||
    turn<1 || turn>12000 || input< -1 || input>=seats || Math.abs(raw)!==item.strength ||
    item.device===0 && raw<0) throw new RangeError('repair input');
  const x=item.x, sign=Math.sign(raw);
  const rows=item.recipes.map(row=>{
    let target=input,amount=raw,meter=0;
    switch(row.code) {
      case 0: target=-1; amount=-x-2; break;
      case 1: target=input<0?owner:-1; amount=sign*x; break;
      case 2: target=owner; amount=x+1; break;
      case 3: target=mate; amount=x+2; break;
      case 4: amount=-sign*(x+1); break;
      case 5: amount=sign*x*2; break;
      case 6: target=owner; amount=-x; meter=99; break;
      case 7: target=-1; amount=-Math.min(10,x+turn); break;
      case 8: target=input===owner?mate:owner; amount=x; break;
      case 9: target=turn%2?-1:mate; amount=(target<0?-1:1)*(x+1); break;
      case 10: target=-1; amount=-1; meter=x; break;
      case 11: target=mate; amount=x; meter=2; break;
      case 12: amount=-x-1; break;
      case 13: amount=sign; meter=x; break;
      case 14: target=-1; amount=-x*2; meter=-99; break;
      case 15: target=owner; amount=x*2; meter=-99; break;
      case 16: target=-1; amount=-x-3; break;
      case 17: target=mate; amount=x+3; break;
      case 18: amount=sign*x; meter=2; break;
      case 19: target=-1; amount=-x; meter=1; break;
      case 20: amount=x*3; break;
      case 21: amount=sign*x*3; break;
      case 22: amount=-sign*x*3; break;
      case 23: target=input<0?mate:-1; amount=-x*2; break;
      case 24: target=owner; amount=-x*2; meter=99; break;
      case 25: amount=-sign*x; break;
      case 26: target=mate; amount=12; meter=99; break;
      case 27: target=-1; amount=-99; meter=99; break;
      case 28: target=owner; amount=-99; meter=-99; break;
    }
    return {name:row.name,job:row.job,faces:row.faces,target,amount,meter};
  });
  return {item,rows};
}

function repairRate(faces) {
  // The last two outcomes are exactly one part per billion. Keep the
  // seventh decimal and never emit scientific notation in a label.
  return (faces/10000000).toFixed(7).replace(/\.?0+$/,'')+'%';
}

function kickAt(index) {
  if(!Number.isInteger(index) || index<0 || index>=64) throw new RangeError('kick item');
  const {work,kicks:k}=turnTickets;
  const shoe=index>>2,dept=index%4,family=familyNames[shoe];
  return {index,shoe,dept,family,name:catalog.find(p=>p.family===family && p.type==='신발').name,
    same:dept===work.group[shoe],path:k.paths[dept],office:k.offices[dept],department:work.dept[dept],
    power:k.power[shoe],weights:k.weights[dept]};
}

// Basic effects before a redirect, armour, overflow or splash.
function kickPreview(index,seats,owner,turn,fallen,hit) {
  if(![seats,owner,turn,fallen,hit].every(Number.isInteger) || seats<2 || seats>4 || owner<0 ||
      owner>=seats || turn<1 || turn>12000 || fallen<1 || fallen>6 || hit<1 || hit>20*seats)
    throw new RangeError('kick input');
  const item=kickAt(index),k=turnTickets.kicks;
  const odd=turn%2, next=(owner+1)%seats;
  const amount=[hit+1,turn+1,fallen+2,Math.ceil(hit/2)+3,odd?3:6,turn===1?7:4,hit>=4?7:3,8-turn,
    hit,item.same?8:3,fallen%2?7:2,item.same?4:6,turn*2,hit===1?8:4,8-fallen,5][item.shoe];
  const x=Math.min(8,Math.max(1,amount));
  const office=[[-1,-3*x],[owner,3*x],odd?[-1,-2*x]:[owner,2*x],[next,x,1]][item.dept];
  const rows=[[-1,-x],[owner,-x],[next,x],office,[-1,4*x],[owner,99,1],[owner,-99,-1]]
    .map(([target,amount,meter=0],i)=>({
      name:i===3?item.office:k.names[i],distance:k.distance[i],faces:item.weights[i],target,amount,meter
    }));
  return {item,x,rows};
}

function dodgeAt(index) {
  if (!Number.isInteger(index) || index<0 || index>=64) throw new RangeError('court item');
  const {dodges:d,work}=turnTickets;
  const ball=Math.floor(index/4), coat=index%4, thrower=work.group[ball], same=thrower===coat;
  return {index,ball,coat,thrower,same,name:d.balls[ball],power:d.power[ball],shot:d.shots[coat],
    aim:d.aim[coat], family:familyNames[ball], department:work.dept[coat]};
}

// The displayed value is the first contact's HP change. A completely wasted
// heal and a blocked throw both count as zero. Neither repeats the raw amount.
function dodgePreview(index,seats,pitcher,catcher,turn,change) {
  const item=dodgeAt(index), d=turnTickets.dodges;
  if (![seats,pitcher,catcher,turn,change].every(Number.isInteger) || seats<2 || seats>4 ||
      pitcher<0 || catcher<0 || pitcher>=seats || catcher>=seats || pitcher===catcher ||
      turn<1 || turn>12000 || Math.abs(change)>20*seats) throw new RangeError('court input');
  const x=Math.min(d.limit,Math.abs(change));
  const strength=[x+3,seats+2,Math.max(1,6-x),change>0?7:3,change<0?2*x:2,Math.max(2,2*x),
    x%2?8:2,Math.min(8,turn+1),x===0?9:x,turn%2?3:7,x===1||x===6?10:1,
    2*seats,Math.min(8,turn+x),x+seats,9-x,x>=3?7:4][item.ball];
  const base=[-1,catcher,-1,pitcher][item.coat];
  const copy=change<0?-strength:strength;
  const hit=[-strength,strength,copy,copy][item.coat];
  const outcomes=[[base,hit],[base<0?pitcher:-1,hit],[pitcher,-strength-1],[catcher,strength],[catcher,99],[pitcher,-99]];
  const rows=(item.same?d.paired:d.loose).map((faces,i)=>{
    const [target,amount]=outcomes[i];
    return {target,amount,faces,name:d.faces[i],shield:i===3?2:i>=4?4:0,foeGuard:i===5};
  });
  return {item,x,strength,rows};
}

function charmAt(index) {
  const d = turnTickets.charms;
  if (!Number.isInteger(index) || index < 0 || index >= d.names.length*d.rings.length)
    throw new RangeError('pendant item');
  const zone = Math.floor(index/d.rings.length), ring = index%d.rings.length;
  return {index, zone, ring, name:d.names[zone], effect:d.effects[zone],
    family:familyNames[ring], engraving:d.rings[ring]};
}

// Pre-contact values. Use the paid amount before the X cap for a refund.
// The room handles shields, redirected targets and the final HP clamping.
function charmPreview(index, won, seats, owner, turn, fee) {
  const {zone,ring,engraving} = charmAt(index), d = turnTickets.charms;
  if (typeof won!=='boolean' || !Number.isInteger(seats) || seats<2 || seats>4 ||
      !Number.isInteger(owner) || owner<0 || owner>=seats ||
      !Number.isSafeInteger(turn) || turn<1 || !Number.isInteger(fee) || fee<1 || fee>20*seats)
    throw new RangeError('pendant input');
  const x=Math.min(d.limit,fee), next=(owner+1)%seats, odd=turn%2===1, phase=(turn-1)%3;
  const foe=-1, t=Math.min(7,turn);
  const [to,base]=[
    [owner,x+1], odd?[foe,-6]:[owner,3], [foe,-Math.min(6,t*2)],
    [[foe,owner,next][phase],phase===0?-4:4], [foe,-x-2],
    [next,9-x], [foe,-Math.max(x,3)], [owner,seats+1], [next,2*x], [foe,-2*seats],
    [foe,-Math.min(6,2*x)], odd?[owner,5]:[foe,-5], [owner,x+2],
    phase===2?[foe,-7]:[next,2], [foe,-x-(odd?0:2)],
    [foe,-x], x%2?[owner,4]:[foe,-4], [next,seats+x], [foe,-(2**phase)], [foe,-seats-1],
    turn===1?[owner,6]:[foe,-3], [foe,-Math.min(7,t+x)], [foe,-Math.ceil(x/2)-2],
    [next,Math.min(7,t+2)], [foe,x>=4?-6:-3]
  ][zone];
  return (won ? d.win : d.loss).map((faces,i) => {
    let target=to, amount=i===1?-base:base, info=d.rules[i];
    if (i<2) {
      info=engraving;
      if (ring===3 && amount>0) amount+=3;
      else if (ring===4 && amount<0) amount-=2;
      else if (ring===5) amount+=Math.sign(amount)*Math.min(3,Math.abs(amount));
      else if (ring===8 && i===1) { target=owner; amount=x; }
      else if (ring===10 && odd) amount*=2;
      else if ([3,4,8,10].includes(ring)) info='각인 조건 불충족';
    } else if (i===2) { target=owner; amount=fee; }
    else if (i===3) { target=won?foe:owner; amount=-3*x; info=won?'지난 보스가 적에게 돌진':'지난 보스가 내게 돌진'; }
    else { target=i===4?foe:owner; amount=-99; }
    return {name:d.faces[i], faces, target, amount, info};
  });
}

// Before contact: 1P made the wasted heal and 2P is next in line.
// Keep the effective charge separate from the requested increase.
function drinkAt(index) {
  if (!Number.isInteger(index) || index < 0 || index >= 64) throw new RangeError('drink item');
  const d = turnTickets.drinks, flavor = Math.floor(index/4), cup = index%4;
  return {index, flavor, cup, family:familyNames[flavor], name:d.flavors[flavor],
    effect:d.effects[flavor], meter:d.meter[flavor], container:d.cups[cup], lid:d.lids[cup], rule:d.rules[cup]};
}

function drinkPreview(index, seats, anchor, waste, energy) {
  const item = drinkAt(index), d = turnTickets.drinks;
  if (!Number.isInteger(seats) || seats < 2 || seats > 4 ||
      !Number.isInteger(anchor) || anchor < -1 || anchor >= seats ||
      !Number.isInteger(waste) || waste < 1 || waste > 80 ||
      !Number.isInteger(energy) || energy < 0 || energy > seats+1)
    throw new RangeError('drink input');
  const x = Math.min(d.limit,waste), me = 0, next = 1, foe = -1;
  const opposite = seat => seat < 0 ? next : foe;
  const [target, amount] = [
    [foe,-x-2], [next,x+1], [me,x], [next,x*2],
    [anchor,-x], [opposite(anchor),x+1], [foe,-x*2], [next,3],
    [me,x+3], [foe,-4], [x%2 ? me : foe,-7], [next,seats*2],
    [foe,-3], [me,-x], [next,-1], [me,seats+2]
  ][item.flavor];
  const [sent,power] = [
    [target,amount*2], [me,Math.abs(amount)], [target,-amount], [opposite(target),amount]
  ][item.cup];
  const cap = seats+1;
  return [
    [item.name,target,amount,energy+item.meter],
    [item.lid,sent,power,energy+item.meter],
    [d.names[2],me,-1,energy+2],
    [d.names[3],me,99,cap],
    [d.names[4],me,-99,0]
  ].map(([name,target,amount,after],i) =>
    ({name, target, amount, meter:Math.max(0, Math.min(cap,after)), faces:d.weights[i]}));
}

// The helper is 1P, the player who made the mistake is 2P.
// The displayed accident amount is the change that actually landed.
// These are the next hit's signed amounts before redirection and shields.
function rescueAt(index) {
  if (!Number.isInteger(index) || index < 0 || index >= 64) throw new RangeError('rescue item');
  const data = turnTickets.rescue;
  const suit = Math.floor(index/4), dept = index%4;
  return { index, suit, dept, family:familyNames[suit], name:data.names[suit], rule:data.remedies[suit],
    special:data.specials[dept], alternate:data.weaponRules[dept] };
}

function rescuePreview(index, seats, anchor, change) {
  const item = rescueAt(index);
  if (!Number.isInteger(seats) || seats < 2 || seats > 4 ||
      !Number.isInteger(anchor) || anchor < -1 || anchor >= seats ||
      !Number.isInteger(change) || Math.abs(change) > 80 || (anchor < 0 ? change <= 0 : change >= 0))
    throw new RangeError('rescue input');
  const data = turnTickets.rescue;
  const helper = 0, starter = 1, enemy = -1;
  const hurt = anchor !== enemy, patient = hurt ? anchor : helper;
  const x = Math.min(6,Math.abs(change)), same = hurt ? -x : x;
  const suit = [
    [enemy,-4], [patient,4], [enemy,hurt ? -6 : -3], [patient,x+2],
    [enemy,-2*x], [anchor,-same], [enemy,hurt ? -2 : -7], [starter,anchor === starter ? 7 : 3],
    [anchor,-2*same], [enemy,-2*seats], x%2 ? [enemy,-7] : [starter,7], [helper,2*seats],
    [anchor,hurt ? 5 : -3], hurt ? [enemy,-x-2] : [helper,x+2],
    hurt && anchor !== starter ? [anchor,6] : [enemy,-3], x <= 3 ? [enemy,-6] : [helper,6]
  ][item.suit];
  const weapon = [[enemy,-12], [starter,12], [anchor,-4*same], [hurt ? enemy : helper,4*same]][item.dept];
  return [suit, [anchor,2*same], weapon, [starter,data.cost], [starter,-data.cost]].map(([target,amount],i) => ({
    name:i === 0 ? item.name : i === 2 ? item.special : data.results[i],
    faces:data.weights[i], target, amount
  }));
}

function mixRecipe(head, coat, shoe) {
  const parts = [head, coat, shoe];
  const ids = parts.map(name => turnTickets.work.group[familyNames.indexOf(name)]);
  if (!ids.every(Number.isInteger)) throw new RangeError('unknown family');
  return new Set(parts).size < 3 ? null : mixAt(ids[0] * 16 + ids[1] * 4 + ids[2]);
}

function mixAt(index) {
  if (!Number.isInteger(index) || index < 0 || index >= 64) throw new RangeError('gear index');
  const m = turnTickets.mix;
  const head = index >> 4, coat = (index >> 2) & 3, shoe = index & 3;
  return {
    index, head, coat, shoe, name: m.names[index >> 2], line: m.lines[index >> 2],
    target: m.targets[head], bias: m.coats[coat], sole: m.soles[shoe], power: m.boots[shoe]
  };
}

// Count the actual 4x8 independent faces. These are the initial hits,
// before a guard, status effects, overheal or remaining health intervene.
function gearRoll(index, last = 0, change = -2, low = false) {
  const { head, coat, shoe } = mixAt(index);
  if (![0, 1, 2, 3].includes(last) || !Number.isInteger(change) || !change ||
      Math.abs(change) > 80 || typeof low !== 'boolean') throw new RangeError('gear conditions');
  const hits = [];
  for (let face = 0; face < 32; face++) {
    const boot = face >> 2;
    const power = [boot === 7 ? 6 : 2, low ? 4 : 2, Math.min(5, Math.abs(change)), 3][shoe];
    const damage = [true, false, change < 0, change > 0][coat] === ((face & 3) < 3);
    let to = [0, 1, last, 2][head];
    if (shoe === 3 && boot >= 6) to = to === 0 ? 1 : 0;
    const delta = damage ? -power : power;
    const match = hits.find(h => h.to === to && h.delta === delta);
    if (match) match.faces++;
    else hits.push({ to, delta, faces: 1 });
  }
  return hits.sort((a,b) => b.faces - a.faces);
}

// Only count the clothes the player has actually received, even for
// a preassembled example. All unknown slots use the same 70 tickets.
function clothesOutlook(build, known) {
  if (!Number.isInteger(known) || known < 0 || known > 3) throw new RangeError('gear slots');
  const ready = build.items.slice(7, 7 + known).map(name => findPart.get(name).family);
  const weights = familyNames.map(name => Math.round(tagWeight(build, name) * 0.7));
  const counts = [0, 0, 0];
  function next(weight) {
    if (ready.length === 3) { counts[3 - new Set(ready).size] += weight; return; }
    for (let i = 0; i < weights.length; i++) {
      ready.push(familyNames[i]);
      next(weight * weights[i]);
      ready.pop();
    }
  }
  next(1);
  return { mixed: counts[0], pair: counts[1], triple: counts[2], total: 70 ** (3 - known) };
}

function expectedGear(build) {
  const head = findPart.get(build.items[7]).family;
  const coat = findPart.get(build.items[8]).family;
  const targets = [...new Set([head, coat])];
  const probability = targets.reduce((sum, f) => sum + tagWeight(build, f), 0);
  return { targets, probability, count: targets.length === 1 ? 3 : 2 };
}

function expectedForm(build) {
  const w = findPart.get(build.items[1]).family;
  const firstSkill = findPart.get(build.items[2]).family;
  const matches = combinations.filter(row => row[0] === w);
  const obtained = matches.find(row => row[1] === firstSkill);
  const probability = obtained ? 100 : matches.reduce((sum, row) => sum + tagWeight(build, row[1]), 0);
  return { obtained, probability, matches };
}

function giftOptions(build) {
  if (build.gift) return build.gift.bag;
  // 예시에서는 보조 계열이 친구 기질이다. 원래 예시의 유물을 포함한 세 후보를 구성한다.
  const a = findPart.get(build.items[0]).family;
  const b = build.support;
  const actual = findPart.get(build.items[11]).family;
  const third = actual !== a && actual !== b ? actual : familyNames.find(f => f !== a && f !== b);
  return [a, b, third].map(f => catalog.find(p => p.family === f && p.type === '유물').name);
}

// One tape roll modifies a single contact before shields or redirection.
function tapeFor(weapon, skill) {
  const a = familyNames.indexOf(weapon), b = familyNames.indexOf(skill);
  if (a < 0 || b < 0 || combinations.some(([w,s]) => w === weapon && s === skill)) return -1;
  return 4 * turnTickets.work.group[a] + turnTickets.work.group[b];
}

function tapeForecast(code, raw, ally, low) {
  if (!Number.isInteger(code) || code < 0 || code >= 16 || !Number.isInteger(raw) ||
      raw === 0 || Math.abs(raw) > 512 || typeof ally !== 'boolean' || typeof low !== 'boolean')
    throw new RangeError('잘못된 테이프 개조 조건');
  const t = turnTickets.tape, part = code % 4;
  const normal = t.normal[part], reverse = t.reverse[part];
  const dir = [-1, 1, Math.sign(raw), ally ? 1 : -1][Math.floor(code / 4)];
  return [normal, reverse, 16 - normal - reverse].map((weight, i) => {
    const power = part === 1 && i === 0 && low ? t.emergency : t.strength[3 * part + i];
    const change = dir * (i === 1 ? -1 : 1) * (power === -1 ? Math.abs(raw) : power);
    return { title: t.results[i], weight, chance: 100 * weight / 16, change, net: raw + change };
  }).filter(item => item.weight);
}

// A habit copies the first nonzero personal HP change, not its raw attack.
// Index = 4 * original target/side and sign + department of trait one.
function tandemFace(face) {
  if (!Number.isInteger(face) || face < 0 || face >= 10000) throw new RangeError('tandem face');
  for (const [index, weight] of turnTickets.tandem.weights.entries()) {
    if (face < weight) return index;
    face -= weight;
  }
  throw new Error('incomplete tandem table');
}

// The original target and power are examples. The play can retarget
// the hit later, or cancel it with a shield or an already full bar.
function tandemPreview(id, outcome, target, amount, clinic) {
  const ok = (n, max) => Number.isInteger(n) && n >= 0 && n < max;
  if (!ok(id,16) || !ok(outcome,6) || !ok(target,4) || ![-6,-4,4,6].includes(amount) ||
      typeof clinic !== 'boolean') throw new RangeError('tandem setup');
  const roles = outcome === 3 ? 4*(id%4)+Math.floor(id/4) : id;
  const lead = Math.floor(roles / 4), mate = roles % 4;
  // 0 rival, 1 partner, 2 self, 3 a different coworker.
  const targets = outcome === 4 ? [1] : outcome === 5 ? [2] :
    lead === 3 ? [0,2] : [lead === 2 ? target : lead];
  const power = Math.abs(amount);
  return targets.map(to => {
    const effect = [-(power+2),power+2,amount*2,to === 0 ? -power : power][mate];
    const raw = outcome === 4 ? 77 : outcome === 5 ? -77 : effect * [1,-1,2,1][outcome];
    return { roles, to, raw, value: clinic && raw > 0 ? raw*2 : raw,
      chance: turnTickets.tandem.weights[outcome] / (100 * targets.length) };
  });
}

function habitParts(model) {
  const values = model.parts.slice(4, 7).map(item => turnTickets.work.group[familyNames.indexOf(item.family)]);
  if (values.length !== 3 || !values.every(Number.isInteger)) throw new RangeError('직업병 특성');
  return values;
}
function habitForecast(code, second, third, key, first, low, charge) {
  const ok = (n, min, max) => Number.isInteger(n) && n >= min && n <= max;
  const h = turnTickets.habit;
  if (!ok(code, 0, 23) || !ok(second, 0, 3) || !ok(third, 0, 3) || !ok(key, h.steps[0], 23) ||
      !ok(first, 1, 80) || !ok(charge, 0, 5) || typeof low !== 'boolean') throw new RangeError('직업병 조건');
  const imprint = Math.floor(code / 4), style = code % 4, original = imprint % 3;
  const aim = style < 2 ? ['적', '같은 동료', '나'][original] : original ? '적' : '다음 자리 동료';
  const strength = key < h.steps[1] ? 3 : [Math.floor(key / 4) + 2, low ? 7 : 3, Math.min(8, first + 1), charge + 2][second];
  const sign = (imprint < 3 ? -1 : 1) * (style % 2 ? -1 : 1);
  const flip = key < h.steps[2] ? 0 : h.flip[third], rush = key < h.steps[2] ? 0 : h.burst[third];
  const all = [256 - flip - rush, flip, rush];
  return all.map((faces, i) => {
    const factor = [1, -1, h.factor[third]][i], amount = sign * strength * factor;
    return { faces, factor, amount, target: aim, heading: h.endings[i], chance: faces * 100 / 256,
      good: aim === '적' ? amount < 0 : amount > 0 };
  }).filter(row => row.faces > 0);
}

// The first fifty faces keep the original road. Game and guide use the
// same hundredths of the setup roll, independently on each street.
function detourAt(station, face, booth = false) {
  return streetAt(station,face,booth ? 1 : 2);
}

function streetAt(station, face, street) {
  if (!Number.isInteger(street) || street < 0 || street > 2) throw new RangeError('street');
  if (!Number.isInteger(face) || face<1 || face>100) throw new RangeError('1–100');
  const { percent, shouts } = [turnTickets.parades,turnTickets.booths,turnTickets.detours][street];
  let start = 1;
  for (const [sign, count] of percent.entries()) {
    if (face < start+count) {
      const goal = sign ? streetGoals[[15,10,5][street]+sign] : streetGoals.find(row => row[0]===station.goals[street]);
      return { sign, goal, range: [start, start+count-1], banner: shouts[sign] };
    }
    start += count;
  }
  throw new Error('Missing sign');
}

function paradeScene(sign) {
  switch(sign) {
    case 1: return [
      ['건우 · 1 / 3', '건우가 먼저 한 대! 바통을 받았어.'],
      ['건우 · 1 / 3', '건우가 한 번 더 쳤어. 아직 주자가 같아.'],
      ['해나 · 2 / 3', '해나가 적에게 피해를 줘서 바통을 넘겨받았어.'],
      ['건우 · 3 / 3', '다시 건우 차례. 두 명으로도 충분해.']
    ];
    case 2: return [
      ['한 송이 · 1 / 6', '시후가 적에게 피해 5를 줬어. 한 번에 한 칸이야.'],
      ['네 송이 · 4 / 6', '보리가 그 적을 2만큼 회복시켰어. 꽃이 세 송이 폈어!'],
      ['네 송이 · 4 / 6', '아군 회복! 이미 최대 체력이어서 꽃은 그대로야.'],
      ['활짝 · 6 / 6', '적이 또 회복했어. 마지막 두 칸까지 다 찼어!']
    ];
    case 3: return [
      ['A · B · C · D', '네 대가 순서대로 달려. 남은 체력은 3, 1, 2, 1이야.'],
      ['A · C · D', 'A가 1을 잃고 옆 차 B도 1을 잃어서 멈췄어.'],
      ['A · C', 'C가 1을 잃고 D도 멈췄어. 이제 남은 체력은 A가 2, C가 1.'],
      ['운행 끝', 'A를 2만큼 쳤어. 비어 있는 B를 지나 C도 마지막 1을 잃었어.']
    ];
    case 4: return [
      ['첫 타', '보리의 공격으로 적 체력이 2 줄었어.'],
      ['2연쇄', '적이 반격해서 팀 체력이 3 줄었어.'],
      ['3연쇄', '이어진 효과가 적을 1 회복했어. 세 번째 타격이라 통과!']
    ];
    case 5: return [
      ['첫 소리 · 2', '건우가 적 체력을 2 깎았어.'],
      ['다시 · 3', '해나가 같은 적에게 3을 줘서 기다리는 숫자가 바뀌었어.'],
      ['그대로 · 3', '방어막이 전부 막아 피해 0. 이번 타격은 건너뛰어.'],
      ['3 · 3', '보리가 적 체력을 3 채웠어. 부호가 달라도 짝이 맞아!']
    ];
    case 6: return [
      ['팀 체력 8', '적이 때린 건 우리 실수가 아니야.'],
      ['팀 체력 8', '건우가 적을 맞혔어. 길이 계속 막혀 있어.'],
      ['팀 체력 6', '시후가 자기 발을 찍었어. 다행히 체력이 남아서 통과!']
    ];
    default: throw new RangeError('parade');
  }
}

// Short worked examples, not selectable moves in the game. Compute the
// reflected and signed tracks so both end stops are explicit.
function dartScore(start, damage) {
  if(!Number.isInteger(start) || start<0 || start>6 || !Number.isSafeInteger(damage) || damage<0)
    throw new RangeError('dart score');
  const d=(start+damage%14)%14;
  return Math.min(d,14-d);
}

function boothScene(sign) {
  switch(sign) {
    case 1: return [
      ['집게 A', '인형 넷 중 A 위에 집게가 멈췄어.'],
      ['집게 B', 'C만 맞아서 집게가 다음 칸으로 옮겨 갔어.'],
      ['집게 B', '적을 회복했어. 집게는 제자리야.'],
      ['B 당첨', '다른 적을 쳤는데 B까지 피해가 튀었어!']
    ];
    case 2: return [
      ['해 · 달 · 달', '해 하나와 달 둘로 시작해.'],
      ['해 · 해 · 달', '두 번째 적이 맞아 해로 바뀌었어.'],
      ['달 · 달 · 달', '첫째와 둘째가 같이 맞았어. 두 판이 함께 뒤집혀!']
    ];
    case 3: {
      let score=0;
      const out=[['0 / 7점', '적이 실제로 잃은 체력을 더해.']];
      for(const hit of [6,4,3]) {
        const next=dartScore(score,hit);
        out.push([`${next} / 7점`, `${score} + ${hit} → ${next}점. `+
          (score+hit>7?'7에서 남은 3칸을 되돌아왔어.':next===7?'딱 맞췄어!':'이제 한 칸 남았어.')]);
        score=next;
      }
      return out;
    }
    case 4: return [
      ['2 · 2 · 2', '앞핀 뒤에 체력 2인 뒷핀 세 개가 서 있어.'],
      ['1 · 1 · 1', '앞핀에 직격! 다른 세 핀도 피해를 1씩 받았어.'],
      ['0 · 0 · 0', '다시 앞핀이 맞아 세 개가 동시에 쓰러졌어.']
    ];
    case 5: {
      let score=0;
      const out=[['0 / +2', '매듭이 가운데 있어. 우리 쪽으로 두 칸 당겨야 해.']];
      for(const [move,detail] of [[-1,'친구가 우리 편을 때렸어.'],[1,'적이 우리를 회복했어.'],
          [1,'적 둘이 맞아도 한 번에 한 칸이야.'],[0,'체력이 가득 차서 회복량이 0이야.'],[1,'적이 자기를 때렸어!']]) {
        score=Math.max(-2,score+move);
        out.push([(score>0?'+':'')+score+' / +2',detail]);
      }
      return out;
    }
    default: return [];
  }
}

// An unordered pair of two different skills. The second skill's first use
// in a fight is upgraded, leaving the weapon conversion in slot one.
function dishAt(id) {
  const menu = turnTickets.menu;
  if (!Number.isInteger(id) || id < 0 || id >= menu.pairs.length) throw new RangeError('menu index');
  const pair = menu.pairs[id].map(index => catalog[index]);
  return { id, pair, family: pair[0].family, name: menu.names[id], effect: menu.effects[id] };
}
function secretMenu(a, b) {
  if (!a || !b || a === b || a.family !== b.family || a.type !== '스킬' || b.type !== '스킬') return null;
  const i = catalog.indexOf(a), j = catalog.indexOf(b);
  if (i < 0 || j < 0 || i === j) return null;
  return dishAt(3 * Math.floor(i / 14) + i % 14 + j % 14 - 7);
}
function secretChances(build, first) {
  if (!first || first.type !== '스킬' || !catalog.includes(first)) throw new RangeError('first skill');
  const rate = tagWeight(build, first.family) / 2;
  return catalog.filter(p => p.type === '스킬' && p !== first && p.family === first.family)
    .map(second => ({ second, rate, dish: secretMenu(first, second) }));
}

// The order is revealed one card at a time. A transfer ticket is drawn
// only when a loaded weapon really comes out last. Keep this deck local.
function lastWeaponChance(cards) {
  if (!Array.isArray(cards) || cards.length > 3 || new Set(cards).size !== cards.length ||
      !cards.every(i => [1, 2, 3].includes(i))) throw new RangeError('hand');
  const left = 3 - cards.length;
  return left && !cards.includes(1) ? 1 / left : 0;
}

function transferFace(face) {
  if (!Number.isInteger(face) || face < 0 || face >= 100000) throw new RangeError('transfer face');
  const names = turnTickets.transfers;
  let end = 0;
  for (let i = 0; i < names.rates.length; i++) {
    end += Math.round(parseFloat(names.rates[i]) * 1000);
    if (face < end) return i;
  }
  throw new Error('incomplete transfer table');
}

function transferDraw(cards, rng = Math.random) {
  lastWeaponChance(cards);
  if (cards.length === 3) throw new RangeError('empty bag');
  const card = pick([1, 2, 3].filter(i => !cards.includes(i)), rng);
  const next = cards.concat(card);
  const result = next.length === 3 && card === 1 ? transferFace(Math.floor(rng() * 100000)) : -1;
  return { cards: next, result };
}

// One existing hit is changed, before redirection or shields. No simulated
// gift or preview can advance a run or change the selected example.
function tieRibbon(art, gift, bonus = false, raw = -3, target = -1) {
  if (![art, gift].every(value => Number.isInteger(value) && value >= 0 && value < 16) ||
      !Number.isInteger(raw) || !raw || Math.abs(raw) > 512 ||
      !Number.isInteger(target) || target < -1 || target > 3) throw new RangeError('리본 계산 범위');
  const info = turnTickets.ribbon;
  const color = turnTickets.work.group[gift];
  const id = 4 * art + color;
  const base = 2 + Number(art === gift);
  const power = base + (bonus ? 2 : 0);
  const value = [raw - power, raw + power, raw + Math.sign(raw) * power,
    -raw - Math.sign(raw) * power][color];
  const good = target === -1 ? -32 : 32;
  return {
    id, color, art, gift, base, power, name: info.names[id], wrap: info.labels[color],
    rule: info.rules[color], condition: info.conditions[art],
    hits: [value || 0, -value || 0, good, -good]
  };
}
