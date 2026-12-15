import test from 'node:test';
import assert from 'node:assert/strict';
import {simulateJourney,journeyMarkup,JOURNEY_TARGET} from '../dist/journey.js';
import {fresh,MARGIN,WIN,lots} from '../dist/core.js';

test('jornada original cruza os cinco patamares nas operações 67/78/89/95/100',()=>{
 const s=simulateJourney();assert.ok(s.completed);assert.equal(s.total,100);assert.equal(s.target,6200000);
 assert.deepEqual(s.milestones.map(m=>m.hit.operation),[67,78,89,95,100]);
 assert.deepEqual(s.milestones.map(m=>m.operations),[67,11,11,6,5]);
 assert.deepEqual(s.milestones.map(m=>m.hit.balance),[822000,1630000,3235000,4704000,6428000]);
 assert.deepEqual(s.milestones.map(m=>m.hit.contracts),[53,105,208,303,414]);
 assert.equal(s.steps[99].balance,6039000);assert.equal(s.steps[100].used,389);assert.equal(s.steps[100].profit,389000);assert.equal(s.steps[100].balance,6428000);
 for(const m of s.milestones){assert.ok(m.hit.balance>=m.target);assert.ok(s.steps[m.hit.operation-1].balance<m.target);}
});
test('cada operação usa o piso do saldo anterior e não retira o excedente da meta',()=>{
 const s=simulateJourney();for(let i=1;i<s.steps.length;i++){const prev=s.steps[i-1],step=s.steps[i];assert.equal(step.used,Math.min(400,Math.floor(prev.balance/MARGIN)));assert.equal(step.balance,prev.balance+step.used*WIN);assert.equal(step.contracts,lots(step.balance));}
 assert.ok(s.steps.at(-1).balance>JOURNEY_TARGET);
});
test('saldo atual muda acertos restantes, sem confundir entradas reais com vitórias',()=>{
 assert.equal(simulateJourney(30000).total,90);assert.equal(simulateJourney(159000).total,60);
 const state=fresh();state.records=[{id:'d1',type:'day',date:'2026-10-19',entries:100,net:-5000,nextBalance:15000,note:''}];
 const html=journeyMarkup(state,'current',0);assert.ok(html.includes('Saldo insuficiente'));assert.ok(!html.includes('2026-'));
 assert.equal(simulateJourney(6200000).total,0);assert.equal(simulateJourney(6200000).milestones.at(-1).hit.operation,0);
 assert.ok(simulateJourney(15499).stalled);assert.ok(simulateJourney(-10000).stalled);assert.throws(()=>simulateJourney(NaN));
});
