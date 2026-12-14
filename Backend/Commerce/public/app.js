let games=[],products=[];
const $=s=>document.querySelector(s),main=$('#main'),modal=$('#modal');let game='cold-state',category='All items';const money=n=>'₦'+n.toLocaleString('en-NG');
function art(type){const coin=(x,y,r)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="#c8a35d" stroke="#e2c686" stroke-width="3"/><circle cx="${x}" cy="${y}" r="${r-5}" fill="none" stroke="#96753e"/><text x="${x}" y="${y+7}" text-anchor="middle" font-size="22" font-weight="900" fill="#66502a">C</text>`;const body=(x,c)=>`<g transform="translate(${x} 0)"><path d="M-24 120 L-20 62 L-9 52 H9 L20 62 L24 120Z" fill="${c}" stroke="#9a9d91"/><rect x="-13" y="25" width="26" height="29" rx="8" fill="#9b8870"/><path d="M-17 35 Q-20 12 0 12 Q20 12 17 35Z" fill="#292e28"/><rect x="-14" y="33" width="28" height="9" rx="3" fill="#161917"/><path d="M-20 63 L-35 103 M20 63 L35 103" stroke="${c}" stroke-width="12" stroke-linecap="round"/><path d="M-12 79 H12 M-12 88 H12 M-12 97 H12" stroke="#777e70" stroke-width="4"/></g>`;let s=type==='coin'?coin(80,62,36):type==='coins'?coin(53,75,27)+coin(105,75,27)+coin(80,38,30):type==='stack'?coin(45,80,25)+coin(110,80,25)+coin(55,38,25)+coin(108,34,25)+coin(80,64,31):type.includes('bundle')?body(60,type==='bundle'?'#535d50':'#756b54')+coin(116,83,25):type.includes('character')?body(80,type==='character'?'#535d50':'#756b54'):`<circle cx="48" cy="32" r="11" fill="#90958b"/><path d="M48 46 L72 78 L45 111 M72 78 L104 110 M57 57 L102 39" stroke="#90958b" stroke-width="12" fill="none" stroke-linecap="round"/><circle cx="119" cy="29" r="10" fill="#5e635a"/><path d="M119 43 L110 78 L130 112 M110 78 L94 110" stroke="#5e635a" stroke-width="12" fill="none" stroke-linecap="round"/>`;return `<svg viewBox="0 0 160 125" aria-hidden="true">${s}</svg>`}
function productArt(p) {
 if(p.images?.length)return `<div class="item-portraits ${p.images.length>1?'pair':''}">${p.images.map(src=>`<img src="${src}" alt="${p.name}" loading="lazy">`).join('')}</div>`;
 return art(p.art);
}
function priceLabel(p) {
 if(p.purchaseType==='included')return 'FREE · INCLUDED';
 if(p.purchaseType==='coins')return p.coinPrice.toLocaleString('en-NG')+' COINS';
 if(p.purchaseType==='unavailable'||p.price==null)return 'PRICE NOT SET';
 return money(p.price);
}
function productCard(p) {
 const cash=p.purchaseType==='cash',coins=p.purchaseType==='coins';
 const action=cash?`data-buy="${p.id}" ${p.enabled?'':'disabled'}`:coins?`data-game-item="${p.id}"`:'disabled';
 const label=cash?(p.enabled?'BUY NOW':'CHECKOUT UNAVAILABLE'):coins?'BUY IN GAME':p.purchaseType==='included'?'INCLUDED':'UNAVAILABLE';
 return `<article class="product" data-sku="${p.id}"><div class="art">${p.cat==='Bundles'?'<span class="tag">BUNDLE</span>':''}${productArt(p)}</div><div class="info"><h3>${p.name}</h3><div class="desc">${p.desc}</div><div class="price">${priceLabel(p)}</div>${cash&&p.testOnly?'<div class="payment-badge">TEST PRICE</div>':''}<button class="buy" ${action}>${label}</button></div></article>`;
}
function render(){
 document.querySelectorAll('[data-game]').forEach(b=>b.classList.toggle('active',b.dataset.game===game));
 if(game==='all'){
  main.innerHTML=`<section class="hero"><div class="eyebrow">SLEEPY SAILOR INTERACTIVE</div><h1>OUR GAMES</h1><p>Explore our official game stores.</p></section><section class="content grid">${games.map(g=>`<article class="product"><div class="art" style="color:white;font-size:32px;font-weight:900">CS</div><div class="info"><h3>${g.name}</h3><p class="desc">Coins, characters, takedowns and bundles.</p><button class="buy" data-visit="${g.id}">VISIT STORE</button></div></article>`).join('')}<article class="product"><div class="art" style="color:white;font-size:32px">+</div><div class="info"><h3>More games</h3><p class="desc">Future Sleepy Sailor releases.</p>COMING SOON</div></article></section>`;return;
 }
 const g=games.find(g=>g.id===game),items=products.filter(p=>p.gameId===game&&(category==='All items'||p.cat===category));
 const testMode=products.some(p=>p.paymentMode==='test'&&p.testOnly);
 main.innerHTML=`<section class="hero"><div class="eyebrow">OFFICIAL IN-GAME STORE</div><h1>${g.name.toUpperCase()}</h1><p>${g.description}</p><span class="eyebrow">DIRECT TO YOUR GAME ACCOUNT</span></section><section class="content">${testMode?'<div class="test-notice" role="status"><b>PAYSTACK TEST MODE</b> · Use test payment details. No real money is charged.</div>':''}<div class="sectionhead"><h2>Browse items</h2><span class="muted">NGN ₦ · IN-GAME COINS</span></div><div class="tabs">${['All items','Bundles','Characters','Takedowns','Coins'].map(c=>`<button data-cat="${c}" class="${category===c?'active':''}">${c.toUpperCase()}</button>`).join('')}</div><div class="grid">${items.map(productCard).join('')}</div><div class="banner"><b>No store account required.</b><br>For Paystack purchases, enter your Player ID and email. Coin-priced items are purchased inside Cold State.</div><p class="muted">LT. AHMED is included with your account. Coin prices match the game shop. ${testMode?'Cash prices shown here are for testing only.':''}</p></section>`;
}
function open(html){modal.innerHTML=html;if(!modal.open)modal.showModal();modal.querySelector('.close').onclick=()=>modal.close()}
async function api(path,options={}) {
 const response=await fetch(path,{...options,headers:{'Content-Type':'application/json',...options.headers}});
 const value=await response.json();if(!response.ok)throw Error(message(value.error));return value;
}
function message(code) {
 return ({product_unavailable:'This item is not available yet.',test_product_requires_test_mode:'This item is available in test mode only.',checkout_disabled:'Checkout is not available yet.',player_not_found:'Player ID was not found. Open the game to sync your profile, then try again.',migration_required:'This player is not ready for store purchases yet.',already_owned:'This player already owns an item in this purchase.',item_reserved:'A purchase for this item is already pending. Keep your payment reference for support.'})[code]||'Unable to complete this request. Please retry or contact purchase support.';
}
function checkout(p,previous={}) {
 if(!p.enabled||p.purchaseType!=='cash')return;
 open(`<div class="modalhead"><span class="eyebrow">GUEST CHECKOUT</span><button class="close" aria-label="Close">×</button></div><h2>Complete purchase</h2><div class="summary">${games.find(g=>g.id===p.gameId).name.toUpperCase()}<br><strong>${p.name}</strong><br>${p.desc}</div><form><label for="pid">PLAYER ID</label><input id="pid" required maxlength="20" placeholder="Enter your Player ID"><p class="muted">Copy your Player ID from your in-game profile.</p><label for="email">EMAIL ADDRESS</label><input id="email" type="email" required placeholder="For payment and purchase support">${p.cat==='Coins'?'<label for="qty">QUANTITY</label><input id="qty" type="number" min="1" max="10" step="1" value="1" required>':''}<div class="total">Total amount<strong id="total">${money(p.price)}</strong></div><button class="pay">REVIEW PURCHASE</button><div id="form-status" role="status"></div></form>`);
 const qty=$('#qty');$('#pid').value=previous.pid||'';$('#email').value=previous.email||'';
 if(qty){qty.value=previous.quantity||1;qty.oninput=()=>$('#total').textContent=money(p.price*Math.max(1,Math.min(10,Number(qty.value)||1)));qty.oninput()}
 modal.querySelector('form').onsubmit=async e=>{
  e.preventDefault();const form=e.currentTarget,button=form.querySelector('.pay');button.disabled=true;
  const pid=$('#pid').value.trim(),email=$('#email').value.trim(),quantity=qty?Number(qty.value):1;
  try { const recipient=await api('/api/player/validate',{method:'POST',body:JSON.stringify({gameId:p.gameId,playerId:pid})});
   review(p,{pid:recipient.playerId,email,quantity});
  }catch(error){if($('#form-status'))$('#form-status').textContent=error.message;button.disabled=false;}
 };
}
function review(p,details) {
 open(`<div class="modalhead"><span class="eyebrow">ORDER REVIEW</span><button class="close" aria-label="Close">×</button></div><h2>Confirm recipient</h2><div class="summary">${p.name} × ${details.quantity}</div><div class="muted">DELIVERY PLAYER ID</div><p class="recipient" id="recipient"></p><p class="muted" id="receipt"></p><div class="notice">Check the recipient before paying. This purchase will be delivered to the player shown above.</div><div class="total">Total<strong>${money(p.price*details.quantity)}</strong></div><button class="pay" id="proceed">CONTINUE TO PAYSTACK</button><button class="edit" id="edit">Edit details</button><div id="result" role="status"></div>`);
 $('#recipient').textContent=details.pid;$('#receipt').textContent='Receipt: '+details.email;$('#edit').onclick=()=>checkout(p,details);
 let pending=null;
 $('#proceed').onclick=async()=>{
  const button=$('#proceed');button.disabled=true;
  try {
   if(!pending) {const bytes=crypto.getRandomValues(new Uint8Array(32));pending={checkoutKey:crypto.randomUUID(),receiptToken:btoa(String.fromCharCode(...bytes)).replaceAll('+','-').replaceAll('/','_').replaceAll('=',''),gameId:p.gameId,sku:p.id,quantity:details.quantity,playerId:details.pid,email:details.email};}
   sessionStorage.setItem('sleepy-pending-checkout',JSON.stringify(pending));
   const order=await api('/api/checkout',{method:'POST',body:JSON.stringify(pending)});
   sessionStorage.setItem('sleepy-order:'+order.reference,pending.receiptToken);sessionStorage.removeItem('sleepy-pending-checkout');
   watchOrder(order.reference,pending.receiptToken,true);
  } catch(error) {if($('#result'))$('#result').textContent=error.message;button.disabled=false;}
 };
}
function watchOrder(reference,token,redirect=false) {
 open('<div class="modalhead"><span class="eyebrow">PURCHASE STATUS</span><button class="close" aria-label="Close">×</button></div><h2 id="order-heading">Checking your purchase</h2><p id="order-reference"></p><p id="order-status" role="status"></p>');
 $('#order-reference').textContent='Reference: '+reference;let attempts=0;
 async function poll() {
  if(!modal.open||!$('#order-status'))return;
  try {
   const order=await api('/api/orders/'+encodeURIComponent(reference),{headers:{Authorization:'Bearer '+token}});
   if(order.delivery_state==='delivered') {$('#order-heading').textContent='Purchase delivered';$('#order-status').textContent='Your purchase is in your game account. Return to the game to refresh your balance and items.';return;}
   if(order.delivery_state==='review'||order.initialization_state==='uncertain'||order.initialization_state==='failed') {$('#order-status').textContent='This purchase needs support review. Keep the reference above. Do not pay again for this order.';return;}
   if(redirect&&order.authorization_url) {
    const url=new URL(order.authorization_url);if(!['checkout.paystack.com','standard.paystack.co'].includes(url.hostname)||url.protocol!=='https:')throw Error('Invalid payment URL');
    location.assign(url.href);return;
   }
   $('#order-status').textContent=redirect?'Preparing secure Paystack checkout…':'Your payment or delivery is still being confirmed. Keep this reference.';
   if(++attempts<120)setTimeout(poll,2500);
  }catch(error){if($('#order-status'))$('#order-status').textContent=error.message;}
 }
 poll();
}
async function boot() {
 try {games=await api('/api/games');products=await api('/api/products/cold-state');
  const escape=value=>String(value).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  games=games.map(g=>({...g,name:escape(g.name),description:escape(g.description)}));
  products=products.map(p=>({...p,id:escape(p.id),name:escape(p.name),desc:escape(p.desc),cat:escape(p.cat),images:(p.images||[]).filter(src=>/^\/portraits\/[a-z0-9_]+\.png$/.test(src))}));render();
  const reference=new URL(location.href).searchParams.get('reference');
  const saved=sessionStorage.getItem('sleepy-pending-checkout');
  if(!reference&&saved) {const pending=JSON.parse(saved);const order=await api('/api/checkout',{method:'POST',body:JSON.stringify(pending)});sessionStorage.setItem('sleepy-order:'+order.reference,pending.receiptToken);sessionStorage.removeItem('sleepy-pending-checkout');watchOrder(order.reference,pending.receiptToken,true);return;}
  if(reference&&/^cs_[a-f0-9]{40}$/.test(reference)) {
   const token=sessionStorage.getItem('sleepy-order:'+reference);
   if(token)watchOrder(reference,token);else {open('<div class="modalhead"><h2>Purchase support</h2><button class="close">×</button></div><p id="missing-receipt"></p>');$('#missing-receipt').textContent='Open the purchase in the browser used for checkout, or contact support with reference '+reference;}
  }
 }catch(error){main.textContent=error.message;}
}
document.addEventListener('click',e=>{const b=e.target.closest('button');if(!b)return;if(b.dataset.game||b.dataset.visit){game=b.dataset.game||b.dataset.visit;category='All items';render()}if(b.dataset.cat){category=b.dataset.cat;render()}if(b.dataset.buy)checkout(products.find(p=>p.id===b.dataset.buy));if(b.dataset.gameItem){const p=products.find(p=>p.id===b.dataset.gameItem);open(`<div class="modalhead"><h2>${p.name}</h2><button class="close" aria-label="Close">×</button></div><p>Open Cold State and visit the shop to buy this item for ${p.coinPrice.toLocaleString('en-NG')} coins.</p><p>Your coin balance and unlocked items sync with your game account.</p>`);}if(b.dataset.help){const m={support:['Purchase support','Keep your payment reference and Player ID for support.'],id:['Find Player ID','Copy your Player ID from your in-game profile.'],terms:['Purchase information','Available purchases are delivered after verified payment. Keep your payment reference for support.']}[b.dataset.help];open(`<div class="modalhead"><h2>${m[0]}</h2><button class="close">×</button></div><p>${m[1]}</p>`)}});boot();
