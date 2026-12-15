import test from 'node:test';
import assert from 'node:assert/strict';
import {fresh,validate,ledger,anchor,dayOpening,MARGIN,GOALS,simulate} from '../dist/core.js';
import {forecast,journeyForecast,wallet,billsOf,missingMonths} from '../dist/forecast.js';

test('migra backup antigo sem perder pregões, dinheiro ou compras',()=>{
 const old={schema:1,calendar:{closed:[],open:[]},records:[{id:'d',date:'2026-10-19',type:'day',entries:4,net:4000,nextBalance:24000,note:'real'},{id:'c',date:'2026-10-19',type:'deposit',amount:10000,note:''}]};
 const migrated=validate(old);assert.equal(migrated.schema,2);assert.equal(migrated.records.length,2);assert.equal(migrated.settings.initialCapital,20000);assert.equal(ledger(migrated).balance,34000);assert.equal(ledger(migrated).reserve,0);assert.deepEqual(validate(JSON.parse(JSON.stringify(migrated))),migrated);
});
test('data inicial editável, aporte antes de operar e fechamento declarado são coerentes',()=>{
 const s=fresh();s.settings.startDate='2026-10-15';s.settings.initialCapital=50000;
 assert.equal(anchor(validate(s)).date,'2026-10-15');
 s.records=[{id:'a',date:'2026-10-16',type:'deposit',timing:'before',amount:10000,note:''}];assert.equal(anchor(validate(s)).date,'2026-10-16');assert.equal(dayOpening(s,'2026-10-16'),60000);
 s.records.push({id:'d',date:'2026-10-16',type:'day',entries:2,net:-5000,nextBalance:55000,note:''});assert.equal(ledger(validate(s)).adjustments,0);assert.equal(anchor(s).date,'2026-10-19');
 s.settings.startDate='2026-10-19';assert.throws(()=>validate(s));
});
test('aporte programado muda lote na data certa e não entra no saldo real antes de confirmado',()=>{
 const s=fresh();s.settings.startDate='2026-10-16';s.settings.initialCapital=100000;s.settings.plannedDeposits=[{id:'p',date:'2026-10-19',amount:100000,note:''}];
 const plan=forecast(validate(s),{mode:'journey',wins:5});const monday=plan.days.find(d=>d.date==='2026-10-19'),friday=plan.days.find(d=>d.date==='2026-10-16');assert.equal(monday.deposited,100000);assert.equal(monday.operations[0].contracts,Math.floor((friday.balance+100000)/MARGIN));assert.equal(ledger(s).balance,100000);
 const actual=structuredClone(s);actual.settings.plannedDeposits=[];actual.records.push({id:'a',type:'deposit',date:'2026-10-19',timing:'before',amount:100000,note:''});assert.equal(ledger(validate(actual)).balance,200000);assert.equal(forecast(actual,{mode:'journey',wins:5}).calendarDays.reduce((n,d)=>n+d.deposited,0),0);
});
test('transferir para contas não cria despesa e pagar não desconta duas vezes do capital',()=>{
 const s=fresh();s.settings.initialCapital=100000;s.records=[{id:'r',type:'reserve',date:'2026-10-19',amount:20000,note:''},{id:'e',type:'expense',date:'2026-10-19',amount:15000,month:'2026-11',note:''},{id:'b',type:'release',date:'2026-10-19',amount:5000,note:''},{id:'w',type:'withdrawal',date:'2026-10-19',amount:5000,note:''}];
 const l=ledger(validate(s));assert.equal(l.balance,80000);assert.equal(l.reserve,0);assert.equal(l.expenses,15000);assert.equal(l.withdrawals,5000);assert.equal(l.net,0);assert.equal(l.total,80000);
 const bad=fresh();bad.records=[{id:'r',type:'release',date:'2026-10-19',amount:1,note:''}];assert.throws(()=>validate(bad));bad.records[0]={id:'r',type:'reserve',date:'2026-10-19',amount:20001,note:''};assert.throws(()=>validate(bad));
});
test('meses são independentes: vazio é pendência, zero é isenção e pagamento abate só seu mês',()=>{
 const s=fresh();s.settings.monthlyExpenses=[{month:'2026-11',amount:10000},{month:'2026-12',amount:0},{month:'2027-01',amount:20000}];s.records=[{id:'e',type:'expense',date:'2026-10-19',amount:4000,month:'2026-11',note:''}];
 const b=billsOf(validate(s));assert.deepEqual(b.map(b=>b.remaining),[6000,0,20000]);assert.deepEqual(missingMonths(s,'2027-01'),[]);assert.ok(missingMonths(s,'2027-02').includes('2027-02'));assert.ok(!b.some(b=>b.month==='2026-10'));
});
test('reserva antecipa dezembro e janeiro; pausa bloqueia operações mas mantém pagamentos',()=>{
 const s=fresh();s.settings.startDate='2026-11-23';s.settings.initialCapital=1000000;s.settings.monthlyExpenses=[{month:'2026-11',amount:0},{month:'2026-12',amount:100000},{month:'2027-01',amount:150000}];
 const p=forecast(validate(s),{wins:5,mode:'budget'});assert.ok(p.deadlineSnapshot.covered);assert.equal(p.deadlineSnapshot.target,250000);assert.ok(p.deadlineSnapshot.reserve>=250000);assert.equal(p.deadlineSnapshot.date,'2026-12-01');
 assert.ok(!p.days.some(d=>d.date>='2026-12-15'&&d.date<='2027-01-15'));const january=p.calendarDays.find(d=>d.date==='2027-01-05');assert.equal(january.active,false);assert.equal(january.paid,150000);assert.equal(january.fromOperating,0);assert.equal(p.bills.find(b=>b.month==='2027-01').paidForecast,150000);
});
test('compras respeitam provisões; plano sem despesas reproduz as datas anteriores',()=>{
 const baseline=fresh();assert.equal(simulate(baseline,5,'three').purchases[0].date,'2026-10-29');
 const s=fresh();s.settings.monthlyExpenses=[{month:'2026-11',amount:100000}];const p=simulate(validate(s),5,'three');assert.ok(p.purchases[0].date>'2026-10-29');assert.ok(p.days.some(d=>d.saved>0));assert.ok(p.calendarDays.some(d=>d.paid===100000));for(const buy of p.purchases)assert.ok(buy.afterLots>=3);
});
test('livre para gastos protege operação, contas e compras sem contar reserva duas vezes',()=>{
 const s=fresh();s.settings.initialCapital=1000000;s.settings.openingReserve=200000;s.settings.monthlyExpenses=[{month:'2026-11',amount:100000},{month:'2026-12',amount:100000},{month:'2027-01',amount:100000}];s.records=GOALS.map((g,i)=>({id:'g'+i,type:'purchase',goal:g.id,date:'2026-10-19',amount:g.cost,note:''}));
 const w=wallet(validate(s));assert.equal(w.balance,420000);assert.equal(w.reserve,200000);assert.equal(w.billTarget,300000);assert.equal(w.billGap,100000);assert.equal(w.purchaseTarget,0);assert.equal(w.free,242500);assert.equal(w.free+w.protectedCapital+w.billGap+w.reserve,w.total);
});
test('Jornada respeita capital e data próprios e mantém 100 acertos na referência sem contas',()=>{
 const s=fresh();const reference=journeyForecast(s,7,'current');assert.equal(reference.total,100);assert.equal(reference.final.balance,6428000);assert.deepEqual(reference.milestones.map(m=>m.operation),[67,78,89,95,100]);
 s.settings.journey={followDiary:false,startDate:'2026-11-03',capital:100000};const custom=journeyForecast(validate(s),5);assert.equal(custom.base.date,'2026-11-03');assert.equal(custom.base.balance,100000);assert.equal(ledger(s).balance,20000);assert.ok(custom.total<100);
});
test('aporte no fim de semana e conta na pausa são processados antes do próximo pregão',()=>{
 const s=fresh();s.settings.startDate='2026-10-17';s.settings.initialCapital=0;s.settings.plannedDeposits=[{id:'sun',date:'2026-10-18',amount:100000,note:''}];const p=journeyForecast(validate(s),5,'current');assert.equal(p.calendarDays.find(d=>d.date==='2026-10-18').deposited,100000);assert.equal(p.days[0].date,'2026-10-19');assert.equal(p.operations[0].contracts,6);assert.ok(p.operations.every(o=>o.contracts>0));
 const winter=fresh();winter.settings.startDate='2026-12-16';winter.settings.initialCapital=200000;winter.settings.openingReserve=50000;winter.settings.monthlyExpenses=[{month:'2027-01',amount:50000}];const w=journeyForecast(validate(winter),5);assert.equal(anchor(winter).date,'2027-01-18');assert.equal(w.calendarDays.find(d=>d.date==='2027-01-05').paid,50000);assert.equal(w.days[0].date,'2027-01-18');assert.equal(w.days[0].operations[0].contracts,12);
});
