import {build} from 'esbuild';
import {readFile,writeFile,mkdir,copyFile} from 'node:fs/promises';
import path from 'node:path';
const root=path.resolve(import.meta.dirname,'..'),out=path.join(root,'android-native/build/assets/web');await mkdir(out,{recursive:true});
await build({entryPoints:[path.join(root,'dist/app.js')],outfile:path.join(out,'app-native.js'),bundle:true,format:'iife',target:'chrome55',banner:{js:`if(typeof globalThis==='undefined'){window.globalThis=window;}
if(!Array.prototype.at){Object.defineProperty(Array.prototype,'at',{value:function(n){n=Math.trunc(n)||0;if(n<0)n+=this.length;return this[n];}});}
if(!String.prototype.padStart){Object.defineProperty(String.prototype,'padStart',{value:function(n,s){s=String(s===undefined?' ':s);var v=String(this);if(!s)return v;while(v.length<n)v=s+v;return v.slice(-Math.max(n,this.length));}});}
window.addEventListener('error',function(e){var app=document.getElementById('app');if(app&&!app.textContent.trim()){app.textContent='Não foi possível carregar a interface: '+e.message+'. Atualize o Android System WebView e tente novamente.';}});`}});
let html=await readFile(path.join(root,'dist/index.html'),'utf8');html=html.replace('<script type="module" src="app.js"></script>','<script src="app-native.js"></script>');await writeFile(path.join(out,'index.html'),html);
for(const name of ['styles.css','icon.svg','manifest.webmanifest'])await copyFile(path.join(root,'dist',name),path.join(out,name));
console.log('Interface Android preparada.');
