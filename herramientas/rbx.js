// Cliente MCP mínimo para Roblox Studio.
//   node rbx.js list                                   -> lista herramientas
//   node rbx.js call <tool> [args.json]                -> llama a una herramienta
//   node rbx.js lua <file.lua> [Edit|Server|Client]    -> ejecuta Luau
//   node rbx.js push <file.lua> <Servicio.Ruta> <Nombre> <Clase> -> crea/reemplaza un script
const { spawn } = require('child_process');
const fs = require('fs');
const [mode, a1, a2, a3, a4] = process.argv.slice(2);

let tool, args = {};
if (mode === 'call') { tool = a1; if (a2) args = JSON.parse(fs.readFileSync(a2, 'utf8')); }
else if (mode === 'lua') { tool = 'execute_luau'; args = { code: fs.readFileSync(a1, 'utf8'), datamodel_type: a2 || 'Edit' }; }
else if (mode === 'push') {
  const [svc, ...rest] = a2.split('.');
  const walk = rest.map((n) => `parent = parent:FindFirstChild("${n}")`).join('\n');
  args = {
    datamodel_type: 'Edit',
    code: `local parent = game:GetService("${svc}")\n${walk}\nlocal s = parent:FindFirstChild("${a3}") if s then s:Destroy() end\ns = Instance.new("${a4}") s.Name = "${a3}"\ns.Source = [==========[\n${fs.readFileSync(a1, 'utf8')}]==========]\ns.Parent = parent\nreturn "ok ${a3} " .. #s.Source`,
  };
  tool = 'execute_luau';
}

const p = spawn('cmd.exe', ['/c', `"${process.env.LOCALAPPDATA}\\Roblox\\mcp.bat"`], { windowsVerbatimArguments: true });
const send = (o) => p.stdin.write(JSON.stringify({ jsonrpc: '2.0', ...o }) + '\n');
const done = (code) => { p.kill(); process.exit(code); };
const askStudios = () => send({ id: 3, method: 'tools/call', params: { name: 'list_roblox_studios', arguments: {} } });
let buf = '', tries = 0;
p.stdout.on('data', (d) => {
  buf += d;
  let i;
  while ((i = buf.indexOf('\n')) >= 0) {
    const line = buf.slice(0, i).trim();
    buf = buf.slice(i + 1);
    if (!line) continue;
    const m = JSON.parse(line);
    if (m.id === 1) {
      send({ method: 'notifications/initialized' });
      if (mode === 'list') send({ id: 2, method: 'tools/list' });
      else askStudios();
    } else if (m.id === 3) {
      // Studio tarda un momento en engancharse al proxy recién arrancado
      const studios = JSON.parse(m.result.content[0].text).studios;
      if (!studios.length) {
        if (++tries > 20) { console.error('Studio no conectado'); done(1); }
        setTimeout(askStudios, 700);
      } else send({ id: 2, method: 'tools/call', params: { name: tool, arguments: { studio_id: studios[0].id, ...args } } });
    } else if (m.id === 2) {
      const r = m.result || m.error;
      if (r.tools) for (const t of r.tools) console.log(t.name);
      else if (r.content) for (const c of r.content) {
        if (c.type === 'image' && process.env.RBX_IMG) { fs.writeFileSync(process.env.RBX_IMG, Buffer.from(c.data, 'base64')); console.log('imagen -> ' + process.env.RBX_IMG); }
        else console.log(c.text ?? `[${c.type}]`);
      }
      else console.log(JSON.stringify(r));
      done(0);
    }
  }
});
send({ id: 1, method: 'initialize', params: { protocolVersion: '2024-11-05', capabilities: {}, clientInfo: { name: 'rbx', version: '1' } } });
setTimeout(() => { console.error('timeout'); done(1); }, 115000);
