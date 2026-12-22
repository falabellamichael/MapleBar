const fs = require('node:fs');
const esbuild = require('esbuild');
const data = JSON.parse(fs.readFileSync('preview-data.json','utf8'));
const layout = fs.readFileSync('layout.css','utf8').trim().replace(/\s+/g,' ');
const js=esbuild.buildSync({
   entryPoints:['panel.js'],bundle:true,format:'iife',minify:true,write:false,
   target:'chrome110',charset:'ascii',legalComments:'none',
   loader:{'.svg':'base64','.css':'text'},
   define:{__FIRST_EDITION__:JSON.stringify(data),__LAYOUT__:JSON.stringify(layout)}
}).outputFiles[0].text.trim();
new Function(js);
fs.writeFileSync('Maple-Daily.js',js);
console.log('Windhawk setting built',js.length,'characters');
