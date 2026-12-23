module.exports=async(call,w)=>{
 const cred=w.nodes.find(n=>n.name==='Gemini Flash Lite').credentials.googlePalmApi.name;
 const settings={saveManualExecutions:false,saveDataErrorExecution:'none',saveDataSuccessExecution:'none',saveExecutionProgress:false,executionTimeout:55,executionOrder:'v1'};
 const socket=(path)=>"const start=trigger({type:'n8n-nodes-base.webhook',version:2.3,config:{name:'Receive',parameters:{httpMethod:'POST',path:'supportai/"+path+"',authentication:'headerAuth',responseMode:'lastNode',options:{}},credentials:{httpHeaderAuth:newCredential('SupportAI - Local API')}}});";
 const http=(url,body,google=false)=>"const step=node({type:'n8n-nodes-base.httpRequest',version:4.5,config:{name:'"+(google?'Embed text':'Record event')+"',parameters:{method:'POST',url:'"+url+"',authentication:'"+(google?"predefinedCredentialType',nodeCredentialType:'googlePalmApi":"genericCredentialType',genericAuthType:'httpHeaderAuth")+"',sendBody:true,contentType:'json',specifyBody:'json',jsonBody:expr("+JSON.stringify(body)+"),options:{timeout:25000,redirect:{redirect:{followRedirects:false}}}},credentials:{"+(google?'googlePalmApi':'httpHeaderAuth')+":newCredential("+JSON.stringify(google?cred:'SupportAI - Internal')+")}}});";
 const root='http://host.docker.internal:5080/internal/';
 const flows={
  ingest:['Knowledge Ingestion',"const step=node({type:'n8n-nodes-base.extractFromFile',version:1.2,config:{name:'Extract PDF',parameters:{operation:'pdf',binaryPropertyName:'data',options:{joinPages:false,maxPages:51}}}});"],
  embed:['Policy Embedding',http('https://generativelanguage.googleapis.com/v1beta/models/gemini-embedding-2:embedContent',"{{ ({model:'models/gemini-embedding-2',content:{parts:[{text:$json.body.text}]},outputDimensionality:768}) }}",true)],
  notify:['Notification Automation',http(root+'notifications',"{{ ({eventId:$json.body.eventId}) }}")],
  error:['Error Handling',http(root+'errors',"{{ ({executionId:String($json.execution?.id ?? 'unknown'),workflow:String($json.workflow?.name ?? '')}) }}")]
 };
 for(const [key,[suffix,step]] of Object.entries(flows)){
  const name='SupportAI - '+suffix;
  const code=(key==='error'?"const start=trigger({type:'n8n-nodes-base.errorTrigger',version:1,config:{name:'Failure',parameters:{}}});":socket(key))+'\n'+step+"\nexport default workflow('supportai-"+key+"','"+name+"',{settings:"+JSON.stringify(settings)+"}).add(start).to(step);";
  const result=await call('validate_workflow',{code});
  console.log(key,JSON.stringify(result).slice(0,380));
  if(!result.valid)continue;
  const found=await call('search_workflows',{query:name});
  const existing=(found.data??found.workflows??[]).find(x=>x.name===name);
  if(!existing&&!Array.isArray(found.data??found.workflows)){console.log(Object.keys(found));return}
  const item=existing??await call('create_workflow_from_code',{code,name,versionName:'Local setup'});
  const workflowId=item.workflowId??item.id??item.workflow?.id;
  if(!workflowId){console.log(Object.keys(item));return}
  const res=await call('get_workflow_details',{workflowId});
  let d=res.workflow??res;
  if(d.name!==name||d.nodes.length!==2)throw Error();
  const list=await call('list_credentials',{});
  const internal=(list.credentials??list.data).find(x=>x.name==='SupportAI - Internal'&&x.type==='httpHeaderAuth');
  const operations=[];
  for(const n of d.nodes){
    if(n.name==='Extract PDF'||n.name==='Failure')continue;
    const credentialKey=n.name==='Embed text'?'googlePalmApi':'httpHeaderAuth';
    const c=n.name==='Receive'?w.nodes.find(n=>n.name==='Chat POST').credentials.httpHeaderAuth:n.name==='Embed text'?w.nodes.find(n=>n.name==='Gemini Flash Lite').credentials.googlePalmApi:internal;
    if(n.credentials?.[credentialKey]?.id!==c.id)operations.push({type:'setNodeCredential',nodeName:n.name,credentialKey,credentialId:c.id,credentialName:c.name});
  }
  if(operations.length&&!d.active){
    await call('update_workflow',{workflowId,operations});
    const updated=await call('get_workflow_details',{workflowId});
    d=updated.workflow??updated;
  }
  console.log(d.settings.saveManualExecutions,d.settings.saveDataSuccessExecution,d.settings.saveDataErrorExecution);
  console.log(d.name,d.active,d.nodes.map(n=>[n.name,Object.keys(n.credentials??{})]));
  if(d.name!==name||d.nodes.length!==2||d.settings.saveDataSuccessExecution!=='none'||d.settings.saveDataErrorExecution!=='none'||d.settings.saveManualExecutions!==false)continue;
  if(key!=='error'&&d.nodes.find(n=>n.name==='Receive')?.credentials?.httpHeaderAuth?.name!=='SupportAI - Local API')continue;
  if(key==='embed'&&!d.nodes.some(n=>n.credentials?.googlePalmApi?.name===cred))continue;
  if(['notify','error'].includes(key)&&!d.nodes.some(n=>n.credentials?.httpHeaderAuth?.name==='SupportAI - Internal'))continue;
  if(!d.active&&key!=='error')await call('publish_workflow',{workflowId,versionId:d.versionId});
  const nodes=d.nodes.map(({name,parameters,type,typeVersion,position})=>({name,parameters,type,typeVersion,position}));
  require('fs').writeFileSync('automation/n8n/workflows/supportai-'+key+'.json',JSON.stringify({name,active:false,nodes,connections:d.connections,settings},null,2)+'\n');
  console.log('exported',key);
 }
}

