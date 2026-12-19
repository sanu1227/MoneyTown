'use strict';

// 입장 직후의 두 빌드를 놓고 보는 도감이다. 실제 원정의 인계 대상은 바뀌지 않는다.
function parcelCard(route, step) {
  const from = Math.min(step, route.length - 2);
  const origin = route[from], next = route[from + 1];
  const zone = mapZones.indexOf(origin), name = turnTickets.carry.names[zone];
  $('case-stop').innerHTML = `<div><b>${name}</b><small>${step === from ? '다음 구역에 발송' : '마지막 인계품'}</small></div>
    <p><b>${origin.name} → ${next.name}</b></p>
    <p>보낸 직원의 기질로 주소를 써. 받는 직원의 보조 계열이 내용물을 정해.</p>
    <button id="try-case">${icon('die')}인계품 열기</button>`;
  $('try-case').onclick = () => parcelTrial(zone, next);
}

function parcelTrial(zone, destination) {
  const choicesHere = choices();
  const sender = choicesHere.includes(previous) ? previous : examples[1];
  const { carry, work } = turnTickets;
  openInfo(carry.names[zone] + ' · 인계 연습', `
    <div class="parcel-route"><strong>${mapZones[zone].name} → ${destination.name}</strong>
      <span>도착 직후 장비 기준</span></div>
    <div class="parcel-pair">
      <label>보내는 직원<select id="case-from">${options(sender)}</select><span id="case-address"></span></label>
      <button id="case-swap" aria-label="직원 맞바꾸기">교대</button>
      <label>받는 직원<select id="case-to">${options(current)}</select><span id="case-fill"></span></label>
    </div>
    <div class="parcel-facts">
      <label>출발지 부업<select id="case-stamps">${[0,1,2,3].map(i => `<option value="${i}"${i === 2 ? ' selected' : ''}>${i}건 성공</option>`).join('')}</select></label>
      <label>출발지 보스<select id="case-boss"><option value="1">승리</option><option value="0">패배</option></select></label>
      <label>첫 타 표적<select id="case-target"><option>적</option><option>받은 직원</option><option>보낸 직원</option><option>다른 동료</option></select></label>
      <label>첫 타 효과<select id="case-sign"><option>피해</option><option>회복</option></select></label>
    </div>
    <div id="case-math"></div>
    <div id="case-acts"></div>
    <div class="parcel-stub"><button id="case-roll">인계품 뜯기</button>
      <div id="case-reply" aria-live="polite" aria-atomic="true"></div></div>
    <p class="parcel-note">실전에서는 직원도 첫 타도 무작위야. 보낸 사람은 자기 짐을 못 열어. 여기서는 누구에게 갈지 가정하고 네 가지 결과를 비교할 수 있어. 방어막, 장비, 남은 체력에 따라 실제 결과는 달라져.</p>`, 'large parcel');

  function preview() {
    const a = choicesHere[Number($('case-from').value)];
    const b = choicesHere[Number($('case-to').value)];
    const data = handoff(zone, a, b, Number($('case-stamps').value), $('case-boss').value === '1',
      $('case-target').selectedIndex, $('case-sign').selectedIndex === 1);
    $('case-address').textContent = data.from.main + ' · ' + work.dept[data.from.lead] + ' → ' + data.address;
    $('case-fill').textContent = data.to.support + ' · ' + work.dept[data.to.assist] + ' → ' + data.effect;
    $('case-math').innerHTML = `<strong>짐 ${data.base} + 합작 ${data.rank} + 출발지 ${data.bonus} = 위력 ${data.power}</strong>
      <span>합작 기본 1 · 변형기 +${Number(data.form)} · 세트 +${Math.max(0, data.pieces - 1)}　/　${data.local}</span>`;
    $('case-acts').innerHTML = data.acts.map((act, i) => `
      <div class="${act.good ? 'good' : 'bad'}">
        <b>${carry.rates[i]}　${act.title}</b>
        <strong>${act.text}</strong>
        <small>${act.why}</small>
      </div>`).join('');
    $('case-reply').textContent = '우리 편에 유리 ' + data.favorable + '%　/　불리 ' + (100 - data.favorable) + '%';
    $('case-roll').onclick = () => {
      const hit = rideDraw(data.acts, Math.floor(Math.random() * 8));
      const act = data.acts[hit];
      Array.from($('case-acts').children).forEach((row,i) => row.classList.toggle('open', i === hit));
      $('case-reply').innerHTML = `<b>${act.title} · ${carry.rates[hit]}　${act.text}</b><br>“${data.reply}”`;
    };
  }
  $('case-swap').onclick = () => {
    const from = $('case-from'), to = $('case-to');
    [from.value, to.value] = [to.value, from.value];
    preview();
  };
  for (const select of $('dialog-content').querySelectorAll('select')) select.onchange = preview;
  preview();
}
