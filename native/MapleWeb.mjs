// Reuse REACH's extraction and search code. This reader has no browser
// session, Discord credentials, model keys or model-controlled headers.
import { lookup } from 'node:dns/promises';
import { request as http } from 'node:http';
import { request as https } from 'node:https';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

export function publicAddress(ip) {
  const [a,b,c] = ip.split('.').map(Number);
  return a > 0 && a < 224 && a !== 10 && a !== 127 &&
    !(a === 100 && b >= 64 && b <= 127) && !(a === 169 && b === 254) &&
    !(a === 172 && b >= 16 && b <= 31) &&
    !(a === 192 && (b === 168 || (b === 0 && (c === 0 || c === 2)) || (b === 88 && c === 99))) &&
    !(a === 198 && (b === 18 || b === 19 || (b === 51 && c === 100))) &&
    !(a === 203 && b === 0 && c === 113);
}

export function checkUrl(value) {
  const url = new URL(value);
  if (value.length > 2048 || !['http:', 'https:'].includes(url.protocol) ||
      url.username || url.password || url.port || !url.hostname.includes('.') ||
      /(^|\.)(localhost|local|internal|lan|corp|home|ts\.net)\.?$/i.test(url.hostname) ||
      /^\d+\.\d+\.\d+\.\d+$/.test(url.hostname) && !publicAddress(url.hostname) ||
      [...url.searchParams.keys()].some(k => /^(?:access_token|token|api[_-]?key|password|signature|secret|x-amz-signature)$/i.test(k)))
    throw new Error('Public URL required');
  return url;
}

// Pin the validated address for each connection, including every redirect.
// No proxy, cookies, automatic redirects, private subnets or tailnet addresses.
async function publicGet(url, { signal, headers }) {
  checkUrl(url.href);
  const addresses = await lookup(url.hostname, { family: 4, all: true });
  if (!addresses.length || addresses.some(r => !publicAddress(r.address))) throw new Error('Nonpublic destination');
  const request = url.protocol === 'https:' ? https : http;
  return new Promise((resolve, reject) => {
    const req = request(url, { signal, agent: false, family: 4, headers,
      lookup: (_, options, done) => options.all ? done(null, addresses) : done(null, addresses[0].address, 4)
    }, res => {
      const status = res.statusCode;
      const meta = new Headers();
      for (const name of ['content-type','location']) if (res.headers[name]) meta.set(name, res.headers[name]);
      const ok = status >= 200 && status < 300;
      if (!ok || !/text\/html|text\/plain|application\/json|application\/xhtml/i.test(meta.get('content-type') || '')) {
        res.destroy();
        return resolve({ status, headers: meta, ok });
      }
      const chunks = [];
      let size = 0;
      function finish() {
        const data = Buffer.concat(chunks).toString('utf8');
        resolve({ status, headers: meta, ok, text: async () => data });
      }
      res.on('data', part => {
        chunks.push(part.subarray(0, 512 * 1024 - size));
        size += part.length;
        if (size >= 512 * 1024) { finish(); res.destroy(); }
      });
      res.on('end', finish);
      res.on('error', reject);
    });
    req.on('error', reject);
    req.end();
  });
}

export async function web(input, execute) {
  const opts = { fetchImpl: publicGet };
  if (input.action === 'web_search') {
    const query = input.query?.trim();
    if (!query || query.length > 350) throw new Error('Invalid search');
    const data = JSON.parse(await execute({ action: 'web_search', query, limit: 5 }, opts));
    const results = [];
    for (const entry of data.results) {
      try {
        const url = checkUrl(entry.url);
        if (url.href.length <= 950) results.push(entry.title.replace(/\s+/g, ' ') + '\n<' + url.href + '>');
      } catch { /* Skip unusable search results. */ }
    }
    return results.join('\n\n') || 'No usable results returned by DuckDuckGo.';
  }
  if (input.action !== 'web_fetch') throw new Error('Unsupported tool');
  const url = checkUrl(input.url);
  const data = JSON.parse(await execute({ action: 'web_fetch', url: url.href }, opts));
  return '<' + data.url + '>\n' + (data.text.slice(0, 6500) || '[No readable text]') + (data.text.length > 6500 ? '…' : '');
}

async function main() {
  const file = join(process.env.LOCALAPPDATA, 'SignalREACH/accounts-service/service/web-tool.mjs');
  const { executeWebTool } = await import(pathToFileURL(file).href);
  let input = '';
  process.stdin.setEncoding('utf8');
  for await (const chunk of process.stdin) input += chunk;
  process.stdout.write(await web(JSON.parse(input), executeWebTool));
}

if (import.meta.main) main().catch(() => {
  process.stderr.write('Web request failed. Use a public HTTP or HTTPS page or a shorter search.');
  process.exitCode = 1;
});
