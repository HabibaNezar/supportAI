// Local M2.2 verification only. No HTTP secrets are passed to this process.
const { spawn, execFileSync } = require('node:child_process');
const { isDeepStrictEqual: same } = require('node:util');
const { createInterface } = require('node:readline');
const expected = require('../automation/n8n/workflows/supportai-chat-agent-v1.json');
const action = process.argv[2];
const workflowId = 'ilNdEVgpOybjfA4x';
const model = 'SupportAI Agent', validator = 'Check answer', reply = 'Return JSON';
const names = [model, validator, reply];
const baseline = names.map(name => expected.nodes.find(n => n.name === name).parameters);
// The editor removes defaults when it saves Edit Fields.
delete baseline[1].mode;
delete baseline[1].includeOtherFields;
const diagnostic = structuredClone(baseline);
diagnostic[0].options.returnIntermediateSteps = true;
const answer = diagnostic[1].assignments.assignments[0];
answer.value = answer.value.replace('!$json.error',
  "$('Validate envelope').item.json.requestId !== '7369f884-9803-4816-bc1f-f3c0872f97f2' && !$json.error");
diagnostic[2].options.responseHeaders = { entries: [{
  name: 'X-SupportAI-Test-Calculator',
  value: "={{ $json.status === 200 && ($('SupportAI Agent').item.json.intermediateSteps ?? []).some(s => s.action?.tool === 'calculator' && /(^|[^0-9])391([^0-9]|$)/.test(JSON.stringify(s.observation))) ? 'verified' : 'absent' }}"
}] };

async function main() {
  if (!['apply','restore','check'].includes(action)) throw Error();
  const config = JSON.parse(execFileSync('cmd.exe',['/d','/c','codex mcp list --json'],
    {windowsHide:true,stdio:['ignore','pipe','ignore']}));
  if (!config.some(c => c.name === 'n8n' && c.enabled && c.transport.url === 'http://localhost:5678/mcp-server/http')) throw Error();
  const child = spawn('cmd.exe',['/d','/c','codex app-server --stdio'],
    {stdio:['pipe','pipe','ignore'],windowsHide:true});
  let id = 0;
  const pending = new Map();
  const send = obj => child.stdin.write(JSON.stringify(obj) + '\n');
  const rpc = (method,params) => new Promise((resolve,reject) => {
    const timer = setTimeout(reject,30000);
    pending.set(++id, m => {
      clearTimeout(timer);
      pending.delete(m.id);
      if (m.error) reject(); else resolve(m.result);
    });
    send({id,method,params});
  });
  createInterface({input:child.stdout}).on('line', line => {
    try {
      const m = JSON.parse(line);
      if (m.method && m.id != null) send({id:m.id,error:{code:-32601,message:'Unsupported'}});
      else pending.get(m.id)?.(m);
    } catch { /* Ignore non-protocol lines. */ }
  });
  try {
    await rpc('initialize',{clientInfo:{name:'supportai_local_check',version:'1.0'},capabilities:{experimentalApi:true}});
    send({method:'initialized'});
    const {thread} = await rpc('thread/start',{ephemeral:true,sandbox:'read-only',approvalPolicy:'never'});
    const servers = await rpc('mcpServerStatus/list',{threadId:thread.id,limit:100});
    if (!servers.data.find(n=>n.name==='n8n')?.tools.update_workflow) throw Error();
    async function call(tool,args) {
      const r = await rpc('mcpServer/tool/call',{threadId:thread.id,server:'n8n',tool,arguments:{workflowId,...args}});
      if (r.isError) throw Error();
      return r.structuredContent ?? JSON.parse(r.content[0].text);
    }
    async function current() {
      const d = await call('get_workflow_details',{});
      const w = d.workflow ?? d;
      const h = w.nodes.find(n=>n.name==='Chat POST');
      if (w.name!==expected.name || w.active!==false || w.settings.saveManualExecutions!==false ||
          w.settings.saveDataSuccessExecution!=='none' || w.settings.saveDataErrorExecution!=='none' ||
          Object.keys(w.pinData??{}).length || h.parameters.authentication!=='headerAuth' ||
          !h.credentials?.httpHeaderAuth || h.parameters.path!=='supportai/chat') throw Error();
      return names.map(name=>w.nodes.find(n=>n.name===name).parameters);
    }
    const before = await current();
    const target = action==='apply' ? diagnostic : baseline;
    if (!same(before,target)) {
      if (action==='check' || !same(before,action==='apply'?baseline:diagnostic)) throw Error();
      await call('update_workflow',{operations:names.map((nodeName,i)=>({
        type:'updateNodeParameters',nodeName,parameters:target[i],replace:true
      }))});
      if (!same(await current(),target)) throw Error();
    }
    console.log('Verified unpublished draft: '+(action==='apply'?'temporary diagnostics':'original settings'));
  } finally { child.stdin.end(); }
}
main().catch(()=>{console.error('MCP check failed. Check local OAuth, draft state and node configuration.');process.exitCode=1;});
