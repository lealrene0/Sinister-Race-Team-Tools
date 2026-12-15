import test from 'node:test';
import assert from 'node:assert/strict';
import {START,INITIAL,MARGIN,WIN,GOALS,PLANS,fresh,validate,ledger,anchor,lots,simulateDay,simulate,allScenarios,isTrading,nextTrading,validDate} from '../dist/core.js';

test('lote muda dentro do pregão exatamente ao atingir a margem seguinte',()=>{
 assert.equal(lots(15499),0);assert.equal(lots(15500),1);assert.equal(lots(30999),1);assert.equal(lots(31000),2);assert.equal(lots(-100),0);
 const r=simulateDay(30000,2);assert.deepEqual(r.operations,[{contracts:1,profit:1000,balance:31000},{contracts:2,profit:2000,balance:33000}]);
 assert.equal(simulateDay(INITIAL,10).balance,30000);
 assert.equal(simulateDay(15499,10).balance,15499);
});
test('calendário B3 não confunde dia útil bancário com pregão',()=>{
 assert.equal(START,'2026-10-19');assert.ok(isTrading(START));
 for(const date of ['2026-11-02','2026-11-20','2026-12-24','2026-12-25','2026-12-31','2026-10-24','2026-10-25','2026-02-16','2026-02-17','2026-04-03','2026-06-04'])assert.ok(!isTrading(date),date);
 for(const date of ['2026-07-09','2026-02-18','2026-11-03'])assert.ok(isTrading(date),date);
 assert.equal(nextTrading('2026-10-30'),'2026-11-03');assert.equal(nextTrading('2026-11-19'),'2026-11-23');
 assert.ok(!isTrading('2027-02-08'));assert.ok(!isTrading('2027-02-09'));assert.ok(isTrading('2027-02-10'));assert.ok(!isTrading('2027-03-26'));assert.ok(!isTrading('2027-05-27'));
 assert.ok(!validDate('2026-02-30'));assert.ok(!validDate('2026-13-01'));
 const calendar={closed:['2026-10-20'],open:['2026-11-02','2026-10-24']};assert.ok(!isTrading('2026-10-20',calendar));assert.ok(isTrading('2026-11-02',calendar));assert.ok(!isTrading('2026-10-24',calendar));
});
test('18 cenários compram na ordem, debitam custos e preservam cada reserva',()=>{
 const all=allScenarios(fresh());assert.equal(all.length,6);
 for(const row of all)for(const s of row.plans){assert.ok(s.completed);assert.deepEqual(s.purchases.map(p=>p.id),['g29','gpu','cpu','ram']);let balance=INITIAL,p=0;for(const day of s.days){assert.ok(isTrading(day.date));assert.equal(day.before,balance);for(const op of day.operations){assert.equal(op.contracts,Math.floor(balance/MARGIN));assert.equal(op.profit,op.contracts*WIN);balance+=op.profit;assert.equal(op.balance,balance);}while(s.purchases[p]?.date===day.date){const buy=s.purchases[p++];assert.equal(buy.beforeLots,Math.floor(balance/MARGIN));const reserve=s.plan==='balanced'?Math.max(5,Math.ceil(buy.beforeLots*.75)):s.plan==='three'?3:5;balance-=GOALS.find(g=>g.id===buy.id).cost;assert.equal(buy.balance,balance);assert.ok(buy.afterLots>=reserve);}assert.equal(day.balance,balance);}assert.equal(p,4);}
});
test('datas e saldos de referência a partir de R$200',()=>{
 const earliest=simulate(fresh(),5,'three');assert.deepEqual(earliest.purchases.map(p=>[p.date,p.balance]),[['2026-10-29',85000],['2026-11-04',55000],['2026-11-11',102000],['2026-11-16',78000]]);
 const balanced=simulate(fresh(),10,'balanced');assert.deepEqual(balanced.purchases.map(p=>[p.date,p.afterLots]),[['2026-10-26',26],['2026-10-27',38],['2026-10-27',30],['2026-10-28',45]]);
});
test('quatro dias reais de 10 entradas deslocam a base sem inventar acertos',()=>{
 let balance=INITIAL;const state=fresh();for(const [i,date] of ['2026-10-19','2026-10-20','2026-10-21','2026-10-22'].entries()){const next=simulateDay(balance,10).balance;state.records.push({id:'d'+i,date,type:'day',entries:10,net:next-balance,nextBalance:next,note:''});balance=next;}
 const l=ledger(validate(state));assert.equal(l.entries,40);assert.equal(l.balance,159000);assert.equal(l.adjustments,0);assert.equal(anchor(state).date,'2026-10-23');
 const forward=simulate(state,10,'three'),initial=simulate(fresh(),10,'three');assert.deepEqual(forward.purchases.map(p=>[p.id,p.date,p.balance]),initial.purchases.map(p=>[p.id,p.date,p.balance]));
 state.records.at(-1).net=-5000;assert.equal(ledger(state).balance,159000);assert.notEqual(ledger(state).adjustments,0);
});
test('aportes, perdas, fechamento declarado e compras não contam duas vezes',()=>{
 const s=fresh();s.records=[{id:'cash',date:START,type:'deposit',amount:10000,note:''},{id:'day',date:START,type:'day',entries:3,net:-5000,nextBalance:14000,note:''},{id:'buy',date:START,type:'purchase',goal:'g29',amount:13000,note:''}];
 const l=ledger(validate(s));assert.equal(l.balance,11000);assert.equal(l.net,-5000);assert.equal(l.adjustments,-1000);assert.equal(l.deposits,10000);assert.equal(l.withdrawals,13000);assert.equal(l.rows[0].type,'day');
 const p=simulate(s,7,'balanced');assert.equal(p.purchases.length,0);assert.ok(p.stalled);assert.equal(p.pending[0].id,'gpu');
 s.records.push({id:'newcash',date:'2026-10-20',type:'deposit',amount:10000,note:''});assert.equal(anchor(s).date,'2026-10-21');assert.ok(simulate(s,7,'balanced').completed);
});
test('importação rejeita corrupção, datas impossíveis e duplicações sem aceitar estado parcial',()=>{
 const s=fresh();s.records=[{id:'a',type:'day',date:START,entries:0,net:0,nextBalance:20000,note:''}];assert.equal(validate(s).records.length,1);
 for(const mutate of [s=>s.schema=99,s=>s.records[0].date='2026-10-24',s=>s.records[0].date='2026-02-30',s=>s.records[0].entries=-1,s=>s.records[0].net=Infinity,s=>s.records.push({...s.records[0]}),s=>s.records.push({...s.records[0],id:'b'}),s=>s.calendar.open=[START],s=>s.records[0].nextBalance=1.1]){const copy=structuredClone(s);if(mutate.toString().includes('calendar.open'))copy.calendar.closed=[START];mutate(copy);assert.throws(()=>validate(copy));}
 const cash={id:'c',date:START,type:'purchase',amount:100,goal:'gpu',note:''};assert.throws(()=>validate({...fresh(),records:[cash,{...cash,id:'d'}]}));
 const normal=validate({...s,ignored:'x'});assert.equal(normal.ignored,undefined);assert.equal(normal.records.length,1);
});
